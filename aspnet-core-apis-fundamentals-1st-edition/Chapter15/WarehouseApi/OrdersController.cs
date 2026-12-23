using Asp.Versioning;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

public record AllocateOrderRequest(string WarehouseCode);

[ApiController]
[Route("api/v{version:apiVersion}/[controller]")]
[ApiVersion("1.0")]
[Authorize(Roles = "Supervisor,WarehouseStaff")]
public class OrdersController : ControllerBase
{
    private readonly IOrderService _orderService;
    private readonly IFulfillmentJobQueue _jobQueue;
    private readonly ICorrelationContext _correlationContext;
    private readonly ILogger<OrdersController> _logger;

    public OrdersController(
        IOrderService orderService,
        IFulfillmentJobQueue jobQueue,
        ICorrelationContext correlationContext,
        ILogger<OrdersController> logger)
    {
        _orderService = orderService;
        _jobQueue = jobQueue;
        _correlationContext = correlationContext;
        _logger = logger;
    }

    [HttpPost("{orderId:guid}/allocate")]
    public async Task<ActionResult> AllocateOrder(
        Guid orderId,
        [FromBody] AllocateOrderRequest request,
        CancellationToken cancellationToken)
    {
        var result = await _orderService.AllocateOrderAsync(
            orderId,
            request.WarehouseCode,
            cancellationToken);

        if (result.IsFailure)
        {
            var status = await _orderService.GetOrderStatusAsync(orderId);
            return status is null ? NotFound() : Conflict(result.Error);
        }

        var job = new FulfillmentJob(
            OrderId: orderId,
            CorrelationId: _correlationContext.CorrelationId,
            EnqueuedAt: DateTimeOffset.UtcNow,
            TargetWarehouseCode: request.WarehouseCode);

        // The order is already allocated, so queue the job even if the client disconnects
        await _jobQueue.EnqueueAsync(job, CancellationToken.None);

        _logger.LogInformation(
            "Enqueued fulfillment job for order {OrderId}",
            orderId);

        return AcceptedAtRoute(
            routeName: "GetOrder",
            routeValues: new { orderId },
            value: new { OrderId = orderId, Status = "AllocationQueued" });
    }

    [HttpGet("{orderId:guid}", Name = "GetOrder")]
    public async Task<ActionResult> GetOrder(Guid orderId)
    {
        var status = await _orderService.GetOrderStatusAsync(orderId);
        if (status is null) return NotFound();

        return Ok(new { OrderId = orderId, Status = status.ToString() });
    }
}
