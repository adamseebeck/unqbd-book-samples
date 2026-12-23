using InventoryManagement.Application;
using Microsoft.AspNetCore.Mvc;

namespace InventoryManagement.API.Controllers;

// This controller leaves out sign-in to stay short. Add [Authorize] before you deploy it.
[ApiController]
[Route("api/[controller]")]
public class DashboardController : ControllerBase
{
    private readonly InventoryOptimizationService _service;

    public DashboardController(InventoryOptimizationService service)
    {
        _service = service;
    }

    [HttpGet]
    public async Task<ActionResult<InventoryDashboardDto>> GetDashboard()
    {
        return Ok(await _service.GetDashboardDataAsync());
    }
}
