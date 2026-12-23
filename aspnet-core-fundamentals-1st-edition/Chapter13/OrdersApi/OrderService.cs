public interface IOrderService
{
    Task<PagedResponse<OrderDto>> GetPagedAsync(
        int pageNumber, int pageSize, string? sortBy, string? sortDirection, CancellationToken ct);
    Task<IReadOnlyList<OrderDto>> GetAllAsync(CancellationToken ct);
    Task<OrderDto?> GetByIdAsync(Guid id, CancellationToken ct);
    Task<OrderDto> CreateAsync(CreateOrderRequest request, CancellationToken ct);
    Task UpdateAsync(OrderDto order, CancellationToken ct);
    Task DeleteAsync(Guid id, CancellationToken ct);
}

public class OrderService : IOrderService
{
    private readonly IOrderRepository _repository;

    public OrderService(IOrderRepository repository)
    {
        _repository = repository;
    }

    public async Task<PagedResponse<OrderDto>> GetPagedAsync(
        int pageNumber, int pageSize, string? sortBy, string? sortDirection, CancellationToken ct)
    {
        // Enforce maximum page size
        if (pageSize > 100) pageSize = 100;

        var (items, totalCount) = await _repository.GetPagedAsync(
            pageNumber, pageSize, sortBy, sortDirection, ct);
        return new PagedResponse<OrderDto>(items, pageNumber, pageSize, totalCount);
    }

    public async Task<IReadOnlyList<OrderDto>> GetAllAsync(CancellationToken ct)
    {
        return await _repository.GetAllAsync(ct);
    }

    public async Task<OrderDto?> GetByIdAsync(Guid id, CancellationToken ct)
    {
        return await _repository.GetByIdAsync(id, ct);
    }

    public async Task<OrderDto> CreateAsync(CreateOrderRequest request, CancellationToken ct)
    {
        // A real service reads the product name and the prices
        // from its product data
        var order = new OrderDto(
            Guid.NewGuid(),
            request.CustomerName,
            DateTime.UtcNow,
            request.Items.Select(i => new OrderLineItemDto(
                i.ProductId,
                string.Empty,
                i.Quantity,
                0m)).ToList(),
            0m);

        await _repository.AddAsync(order, ct);
        return order;
    }

    public async Task UpdateAsync(OrderDto order, CancellationToken ct)
    {
        await _repository.UpdateAsync(order, ct);
    }

    public async Task DeleteAsync(Guid id, CancellationToken ct)
    {
        await _repository.DeleteAsync(id, ct);
    }
}
