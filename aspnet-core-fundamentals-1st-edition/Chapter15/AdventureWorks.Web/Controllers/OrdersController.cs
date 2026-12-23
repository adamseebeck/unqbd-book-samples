using AdventureWorks.Core.Interfaces;
using AdventureWorks.Core.Models;
using AdventureWorks.Core.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace AdventureWorks.Web.Controllers;

// Any signed-in user can create and read any order here, to keep the example small.
// In a real application, check that the order belongs to the user (Chapter 9).
[ApiController]
[Authorize]
[Route("api/orders")]
public class OrdersController(OrderService orders, IPaymentService payments) : ControllerBase
{
    // The example stores no product prices, so every unit costs the same
    private const decimal UnitPrice = 10m;

    [HttpPost]
    public async Task<ActionResult<OrderDetailsDto>> Create(CreateOrderRequest request)
    {
        Order order;
        try
        {
            order = await orders.CreateOrderAsync(request);
        }
        catch (InsufficientInventoryException ex)
        {
            return Problem(statusCode: StatusCodes.Status409Conflict, title: ex.Message);
        }

        // The order is saved first, so nobody pays for an order that could not be stored
        var amount = request.Items.Sum(i => i.Quantity) * UnitPrice;
        if (await payments.ProcessAsync(amount) != PaymentResult.Accepted)
        {
            await orders.DeleteOrderAsync(order.Id);
            return Problem(statusCode: StatusCodes.Status402PaymentRequired, title: "Payment declined");
        }

        return CreatedAtAction(nameof(Get), new { id = order.Id }, ToDto(order));
    }

    [HttpGet("{id:int}")]
    public async Task<ActionResult<OrderDetailsDto>> Get(int id)
    {
        var order = await orders.GetOrderAsync(id);
        return order is null ? NotFound() : ToDto(order);
    }

    [HttpDelete("{id:int}")]
    [Authorize(Roles = "Administrator")]
    public async Task<IActionResult> Delete(int id) =>
        await orders.DeleteOrderAsync(id) ? NoContent() : NotFound();

    private static OrderDetailsDto ToDto(Order order) => new(
        order.Id, order.CustomerId, order.Status,
        order.Items.Select(i => new OrderItemDto { ProductId = i.ProductId, Quantity = i.Quantity }).ToList());
}
