using System.Security.Claims;
using AdventureWorks.Core;
using AdventureWorks.Infrastructure.Data;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace AdventureWorks.Web.Controllers;

// The controller version of the PUT /orders/{id} endpoint in Program.cs
[ApiController]
[Route("api/orders")]
public class OrdersController : ControllerBase
{
    private readonly ApplicationDbContext _context;

    public OrdersController(ApplicationDbContext context)
    {
        _context = context;
    }

    [Authorize]
    [HttpPut("{id}")]
    public async Task<IActionResult> UpdateOrderAsync(
        Guid id,
        UpdateOrderRequest request)
    {
        var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
        var order = await _context.Orders
            .FirstOrDefaultAsync(o => o.Id == id && o.Customer.UserId == userId);

        if (order == null)
        {
            return NotFound();
        }

        // Compare with the version the user was looking at, not the one just loaded
        _context.Entry(order).Property(o => o.RowVersion).OriginalValue = request.RowVersion;

        order.UpdateDetails(request.OrderNumber, request.Notes);

        try
        {
            await _context.SaveChangesAsync();
            return Ok(order);
        }
        catch (DbUpdateConcurrencyException ex)
        {
            var entry = ex.Entries.Single();
            var databaseValues = await entry.GetDatabaseValuesAsync();

            if (databaseValues == null)
            {
                return Conflict(new { error = "Order was deleted by another user" });
            }

            return Conflict(new
            {
                error = "Order was modified by another user",
                currentValues = databaseValues.ToObject()
            });
        }
    }
}
