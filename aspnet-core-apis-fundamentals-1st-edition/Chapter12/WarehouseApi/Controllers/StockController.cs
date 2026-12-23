using Microsoft.AspNetCore.Mvc;
using WarehouseApi.Exceptions;
using WarehouseApi.Models;
using WarehouseApi.Services;

namespace WarehouseApi.Controllers;

[ApiController]
[Route("api/[controller]")]
public class StockController : ControllerBase
{
    private readonly IStockService _stockService;

    public StockController(IStockService stockService)
    {
        _stockService = stockService;
    }

    [HttpPost("adjust")]
    public async Task<IActionResult> AdjustStock(
        [FromBody] StockAdjustmentRequest request)
    {
        await _stockService.AdjustStockAsync(
            request.Sku,
            request.WarehouseCode,
            request.Quantity,
            request.ReasonCode);

        return NoContent();
    }

    [HttpGet("items/{sku}")]
    public async Task<IActionResult> GetStockItem(string sku)
    {
        var item = await _stockService.GetStockItemAsync(sku);

        if (item == null)
        {
            throw new NotFoundException("StockItem", sku);
        }

        return Ok(item);
    }
}
