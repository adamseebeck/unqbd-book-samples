// OrderController.cs
using InventoryManagement.API.Models;
using InventoryManagement.Data;
using InventoryManagement.Domain.Entities;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace InventoryManagement.API.Controllers;

// There is no sign-in check here. Protect this endpoint before you deploy it.
[ApiController]
[Route("api/[controller]")]
public class OrderController : ControllerBase
{
    private readonly InventoryDbContext _context;

    public OrderController(InventoryDbContext context)
    {
        _context = context;
    }

    [HttpGet("{id}")]
    public async Task<ActionResult<OrderDto>> GetOrder(int id)
    {
        var order = await _context.Orders
            .TagWith("API: GetOrder")
            .TagWithCallSite()
            .AsNoTracking()
            .Include(o => o.OrderItems)
            .ThenInclude(oi => oi.Product)
            .FirstOrDefaultAsync(o => o.Id == id);

        if (order == null) return NotFound();

        return Ok(MapToDto(order));
    }

    private static OrderDto MapToDto(Order order) => new()
    {
        Id = order.Id,
        OrderDate = order.OrderDate,
        Status = order.Status.ToString(),
        TotalAmount = order.TotalAmount,
        Items = order.OrderItems.Select(i => new OrderItemDto
        {
            ProductName = i.Product.Name,
            Quantity = i.Quantity,
            UnitPrice = i.UnitPrice,
            LineTotal = i.Quantity * i.UnitPrice
        }).ToList()
    };
}

public class OrderDto
{
    public int Id { get; set; }
    public DateTime OrderDate { get; set; }
    public string Status { get; set; } = string.Empty;
    public decimal TotalAmount { get; set; }
    public List<OrderItemDto> Items { get; set; } = new();
}
