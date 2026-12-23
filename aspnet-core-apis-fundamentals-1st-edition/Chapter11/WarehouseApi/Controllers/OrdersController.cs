using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.ModelBinding;
using WarehouseApi.Contracts;
using WarehouseApi.Mappings;

namespace WarehouseApi.Controllers;

[ApiController]
[Route("api/[controller]")]
public class OrdersController : ControllerBase
{
    private readonly IOrderService _orderService;

    public OrdersController(IOrderService orderService)
    {
        _orderService = orderService ?? throw new ArgumentNullException(nameof(orderService));
    }

    [HttpGet("{orderId:guid}")]
    public async Task<ActionResult<OrderDto>> GetById(Guid orderId, CancellationToken cancellationToken)
    {
        var order = await _orderService.GetByIdAsync(orderId, cancellationToken);
        return order == null ? NotFound() : Ok(order.ToDto());
    }

    [HttpPost]
    public async Task<ActionResult<OrderDto>> Create(
        CreateOrderRequest request,
        [FromQuery] string? warehouseCode,
        CancellationToken cancellationToken)
    {
        try
        {
            var order = await _orderService.CreateAsync(new Order
            {
                CustomerReference = request.CustomerReference,
                FulfillmentWarehouseCode = warehouseCode,
                Lines = request.Lines.Select(l => new OrderLine
                {
                    ProductSku = l.Sku,
                    RequestedQuantity = l.Quantity
                }).ToList()
            }, cancellationToken);

            return CreatedAtAction(nameof(GetById), new { orderId = order.Id }, order.ToDto());
        }
        catch (InvalidOperationException ex)
        {
            return Conflict(new { error = ex.Message });
        }
    }

    [HttpPut("{orderId:guid}/status")]
    public async Task<IActionResult> UpdateStatus(
        Guid orderId,
        [FromQuery, BindRequired] OrderStatus newStatus,
        CancellationToken cancellationToken)
    {
        if (await _orderService.GetByIdAsync(orderId, cancellationToken) == null)
        {
            return NotFound();
        }

        try
        {
            await _orderService.UpdateStatusAsync(orderId, newStatus, cancellationToken);
            return NoContent();
        }
        catch (InvalidOperationException ex)
        {
            return Conflict(new { error = ex.Message });
        }
    }
}
