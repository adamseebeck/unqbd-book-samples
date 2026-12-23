using Microsoft.Data.SqlClient;

public class ReservationService : IReservationService
{
    private readonly WarehouseDbContext _context;
    private readonly ICorrelationContext _correlationContext;
    private readonly ILogger<ReservationService> _logger;
    private const int MaxRetries = 3;
    private static readonly TimeSpan InitialDelay = TimeSpan.FromMilliseconds(50);

    public ReservationService(
        WarehouseDbContext context,
        ICorrelationContext correlationContext,
        ILogger<ReservationService> logger)
    {
        _context = context;
        _correlationContext = correlationContext;
        _logger = logger;
    }

    private async Task<ReservationResponse> AttemptReservationAsync(
        ReservationRequest request,
        CancellationToken cancellationToken)
    {
        // Validation outside transaction
        // The row version of this tracked entity protects the stock check below
        var stockItem = await _context.StockItems
            .Include(s => s.Product)
            .Include(s => s.Warehouse)
            .FirstOrDefaultAsync(
                s => s.Product.Sku == request.Sku &&
                     s.Warehouse.Code == request.WarehouseCode,
                cancellationToken);

        if (stockItem == null)
        {
            return new ReservationResponse(
                false, request.Sku, 0, 0, "SKU_NOT_FOUND");
        }

        var available = stockItem.OnHand - stockItem.Reserved;

        if (available < request.Quantity)
        {
            _logger.LogWarning(
                "Insufficient stock for {Sku}. Requested: {Requested}, Available: {Available}",
                request.Sku, request.Quantity, available);

            return new ReservationResponse(
                false, request.Sku, 0, available, "INSUFFICIENT_STOCK");
        }

        var order = await _context.Orders
            .Include(o => o.Lines)
            .ThenInclude(ol => ol.Product)
            .FirstOrDefaultAsync(o => o.Id == request.OrderId, cancellationToken);

        if (order == null)
        {
            return new ReservationResponse(
                false, request.Sku, 0, available, "ORDER_NOT_FOUND");
        }

        var orderLine = order.Lines
            .OrderBy(ol => ol.ReservedQuantity >= ol.RequestedQuantity)
            .FirstOrDefault(ol => ol.Product.Sku == request.Sku);

        if (orderLine == null)
        {
            return new ReservationResponse(
                false, request.Sku, 0, available, "ORDER_LINE_NOT_FOUND");
        }

        if (order.Status != OrderStatus.Pending)
        {
            return new ReservationResponse(
                false, request.Sku, 0, available, "ORDER_NOT_PENDING");
        }

        if (request.Quantity <= 0 ||
            orderLine.ReservedQuantity + request.Quantity > orderLine.RequestedQuantity)
        {
            return new ReservationResponse(
                false, request.Sku, 0, available, "INVALID_QUANTITY");
        }

        // Transaction begins after validation
        await using var transaction = await _context.Database
            .BeginTransactionAsync(System.Data.IsolationLevel.ReadCommitted,
                cancellationToken);

        try
        {
            stockItem.Reserved += request.Quantity;

            orderLine.ReservedQuantity += request.Quantity;
            if (order.Lines.All(ol => ol.ReservedQuantity >= ol.RequestedQuantity))
            {
                order.Status = OrderStatus.Allocated;
            }

            _context.StockAdjustments.Add(new StockAdjustment
            {
                StockItemId = stockItem.Id,
                QuantityChange = 0,
                ReservedChange = request.Quantity,
                ReasonCode = "ORDER_RESERVATION",
                ReferenceNumber = request.OrderId.ToString(),
                AdjustedAt = DateTime.UtcNow,
                CorrelationId = _correlationContext.CorrelationId
            });

            // Fail the save if another request changed the status or a line of this order
            _context.Entry(order).Property(o => o.Status).IsModified = true;
            foreach (var line in order.Lines)
            {
                _context.Entry(line)
                    .Property(l => l.ReservedQuantity).IsModified = true;
            }

            await _context.SaveChangesAsync(cancellationToken);
            await transaction.CommitAsync(cancellationToken);

            _logger.LogInformation(
                "Successfully reserved {Quantity} units of {Sku}",
                request.Quantity, request.Sku);

            return new ReservationResponse(
                true,
                request.Sku,
                request.Quantity,
                available - request.Quantity);
        }
        catch
        {
            await transaction.RollbackAsync(cancellationToken);
            throw;
        }
    }

    public async Task<ReservationResponse> ReserveAsync(
        ReservationRequest request,
        CancellationToken cancellationToken = default)
    {
        using var activity = WarehouseTelemetry.Source.StartActivity(
            WarehouseTelemetry.ActivityNames.ReserveStock);

        activity?.SetTag(WarehouseTelemetry.Tags.Sku, request.Sku);
        activity?.SetTag(WarehouseTelemetry.Tags.Warehouse, request.WarehouseCode);

        using var logScope = _logger.BeginScope(new Dictionary<string, object>
        {
            ["CorrelationId"] = _correlationContext.CorrelationId,
            ["OrderId"] = request.OrderId,
            ["Sku"] = request.Sku
        });

        int attempt = 0;
        TimeSpan delay = InitialDelay;

        while (true)
        {
            try
            {
                return await AttemptReservationAsync(request, cancellationToken);
            }
            catch (DbUpdateConcurrencyException ex)
            {
                attempt++;
                activity?.SetTag(WarehouseTelemetry.Tags.RetryCount, attempt);

                if (attempt >= MaxRetries)
                {
                    _logger.LogError(ex, "Max retries exceeded for concurrency conflict");
                    return new ReservationResponse(
                        false, request.Sku, 0, 0, "CONCURRENCY_CONFLICT");
                }

                _logger.LogWarning("Concurrency conflict, retrying...");
                _context.ChangeTracker.Clear();
                await Task.Delay(delay * (0.5 + Random.Shared.NextDouble()), cancellationToken);
                delay = TimeSpan.FromMilliseconds(delay.TotalMilliseconds * 2);
            }
            catch (Exception ex) when (ex.GetBaseException() is SqlException { Number: 1205 })
            {
                attempt++;
                activity?.SetTag(WarehouseTelemetry.Tags.RetryCount, attempt);

                if (attempt >= MaxRetries)
                {
                    _logger.LogError(ex, "Max retries exceeded for deadlock");
                    throw;
                }

                _logger.LogWarning("Deadlock detected, retrying...");
                _context.ChangeTracker.Clear();
                await Task.Delay(delay * (0.5 + Random.Shared.NextDouble()), cancellationToken);
                delay = TimeSpan.FromMilliseconds(delay.TotalMilliseconds * 2);
            }
        }
    }
}
