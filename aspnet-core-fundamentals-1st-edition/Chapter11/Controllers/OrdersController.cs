using Microsoft.AspNetCore.Mvc;

[ApiController]
[Route("api/[controller]")]
public class OrdersController : ControllerBase
{
    private readonly IOrderService _orderService;

    public OrdersController(IOrderService orderService)
    {
        _orderService = orderService ?? throw new ArgumentNullException(nameof(orderService));
    }

    [HttpPost]
    public async Task<ActionResult<OrderResult>> CreateOrder(
        CreateOrderRequest request,
        CancellationToken cancellationToken)
    {
        try
        {
            var result = await _orderService.CreateOrderAsync(
                request.CustomerId,
                request.Items,
                cancellationToken);

            return CreatedAtAction(
                nameof(GetOrder),
                new { orderId = result.OrderId },
                result);
        }
        catch (ArgumentException ex)
        {
            return BadRequest(new { error = ex.Message });
        }
    }

    [HttpGet("{orderId:guid}")]
    public async Task<ActionResult<Order>> GetOrder(Guid orderId, CancellationToken cancellationToken)
    {
        var order = await _orderService.GetOrderByIdAsync(orderId, cancellationToken);

        if (order is null)
            return NotFound();

        return Ok(order);
    }
}
