using Asp.Versioning;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using WarehouseApi.Configuration;
using WarehouseApi.Contracts.Responses.V1;
using WarehouseApi.Contracts.Responses.V2;
using WarehouseApi.Services;

namespace WarehouseApi.Controllers;

[ApiController]
[Route("api/v{version:apiVersion}/[controller]")]
[Authorize]
[ApiVersion(ApiVersionConstants.V1, Deprecated = true)]
[ApiVersion(ApiVersionConstants.V2)]
public class ProductsController : ControllerBase
{
    private readonly IProductService _productService;

    public ProductsController(IProductService productService)
    {
        _productService = productService;
    }

    [HttpGet("{sku}")]
    [MapToApiVersion(ApiVersionConstants.V1)]
    [ProducesResponseType(typeof(ProductResponseV1), StatusCodes.Status200OK)]
    public async Task<ActionResult<ProductResponseV1>> GetV1(string sku)
    {
        var product = await _productService.GetBySkuAsync(sku);
        if (product is null) return NotFound();

        return Ok(new ProductResponseV1(
            product.Sku,
            product.Name,
            product.Description,
            product.UnitPrice,
            product.IsActive
        ));
    }

    [HttpGet("{sku}")]
    [MapToApiVersion(ApiVersionConstants.V2)]
    [ProducesResponseType(typeof(ProductResponseV2), StatusCodes.Status200OK)]
    public async Task<ActionResult<ProductResponseV2>> GetV2(string sku)
    {
        var product = await _productService.GetBySkuAsync(sku);
        if (product is null) return NotFound();

        return Ok(new ProductResponseV2(
            product.Sku,
            product.Name,
            product.Description,
            product.UnitPrice,
            product.IsActive,
            product.Category,
            product.LastRestockedDate
        ));
    }
}
