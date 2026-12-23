using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

[ApiController]
[Route("api/[controller]")]
public class WarehousesController : ControllerBase
{
    [HttpPost]
    [Authorize(Roles = UserRoles.Supervisor)]
    public ActionResult<WarehouseDto> CreateWarehouse(CreateWarehouseRequest request)
    {
        var warehouse = new WarehouseDto(1, request.Code, request.Name, request.Location);
        return Created($"/api/warehouses/{warehouse.Id}", warehouse);
    }

    [HttpGet("{warehouseId}/stock")]
    [Authorize(Policy = AuthorizationPolicies.RequireWarehouseAccess)]
    public ActionResult<IEnumerable<StockItemDto>> GetWarehouseStock(int warehouseId)
    {
        return Ok(new[] { new StockItemDto("ELEC-0001", "Wireless Mouse", 100, 5) });
    }

    [HttpPost("{warehouseId}/adjustments")]
    [Authorize(Policy = AuthorizationPolicies.CanAdjustStock)]
    public ActionResult<StockAdjustmentDto> CreateAdjustment(
        int warehouseId,
        CreateAdjustmentRequest request)
    {
        return Ok(new StockAdjustmentDto(1, warehouseId, "ELEC-0001", request.Quantity));
    }
}
