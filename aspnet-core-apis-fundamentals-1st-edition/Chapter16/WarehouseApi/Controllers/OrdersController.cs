using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
using Microsoft.EntityFrameworkCore;

namespace WarehouseApi.Controllers;

[ApiController]
[Route("api/v1/[controller]")]
[Authorize]
public class OrdersController : ControllerBase
{
    private readonly InventoryService _inventoryService;
    private readonly WarehouseDbContext _db;

    public OrdersController(InventoryService inventoryService, WarehouseDbContext db)
    {
        _inventoryService = inventoryService;
        _db = db;
    }

    [HttpPost]
    [EnableRateLimiting("OrderCreation")]
    public async Task<ActionResult<OrderDto>> CreateOrder(
        [FromBody] CreateOrderRequest request, CancellationToken ct)
    {
        foreach (var line in request.Lines)
        {
            var result = await _inventoryService.ReserveStockAsync(
                line.ProductSku, request.WarehouseCode, line.Quantity, ct);

            if (!result.IsSuccess)
                return Problem(result.ErrorMessage, statusCode: StatusCodes.Status409Conflict);
        }

        try
        {
            await _db.SaveChangesAsync(ct);
        }
        catch (DbUpdateConcurrencyException)
        {
            return Problem("Stock changed while the order was processed. Try again.",
                statusCode: StatusCodes.Status409Conflict);
        }

        return StatusCode(StatusCodes.Status201Created, new OrderDto
        {
            Id = Guid.NewGuid(),
            CustomerReference = request.CustomerReference,
            Status = "Pending",
            CreatedDate = DateTime.UtcNow
        });
    }
}
