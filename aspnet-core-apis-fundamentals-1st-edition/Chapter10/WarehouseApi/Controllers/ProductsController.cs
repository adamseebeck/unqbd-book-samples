using Microsoft.AspNetCore.Mvc;
using WarehouseApi.Contracts;
using WarehouseApi.Mappings;

namespace WarehouseApi.Controllers;

[ApiController]
[Route("api/[controller]")]
public class ProductsController : ControllerBase
{
    private readonly IProductService _productService;

    public ProductsController(IProductService productService)
    {
        _productService = productService ?? throw new ArgumentNullException(nameof(productService));
    }

    [HttpGet("{sku}")]
    public async Task<ActionResult<ProductDto>> GetBySku(string sku, CancellationToken cancellationToken)
    {
        var product = await _productService.GetBySkuAsync(sku, cancellationToken);
        return product == null ? NotFound() : Ok(product.ToDto());
    }

    [HttpGet]
    public async Task<ActionResult<PagedResult<ProductDto>>> Search(
        [FromQuery] ProductSearchRequest request,
        CancellationToken cancellationToken)
    {
        var result = await _productService.SearchAsync(
            request.SearchTerm, request.Page, request.PageSize, cancellationToken);

        return Ok(new PagedResult<ProductDto>(
            result.Items.Select(p => p.ToDto()).ToList(),
            result.TotalCount, result.Page, result.PageSize));
    }

    [HttpPost]
    public async Task<ActionResult<ProductDto>> Create(
        CreateProductRequest request,
        CancellationToken cancellationToken)
    {
        try
        {
            var product = await _productService.CreateAsync(new Product
            {
                Sku = request.Sku,
                Name = request.Name,
                Description = request.Description,
                UnitPrice = decimal.Round(request.UnitPrice, 2, MidpointRounding.AwayFromZero),
                IsActive = true
            }, cancellationToken);

            return CreatedAtAction(nameof(GetBySku), new { sku = product.Sku }, product.ToDto());
        }
        catch (InvalidOperationException ex)
        {
            return Conflict(new { error = ex.Message });
        }
    }

    [HttpPut("{sku}")]
    public async Task<ActionResult<ProductDto>> Update(
        string sku,
        UpdateProductRequest request,
        CancellationToken cancellationToken)
    {
        var product = await _productService.GetBySkuAsync(sku, cancellationToken);
        if (product == null)
        {
            return NotFound();
        }

        product.Name = request.Name;
        product.Description = request.Description;
        product.UnitPrice = decimal.Round(request.UnitPrice, 2, MidpointRounding.AwayFromZero);
        await _productService.UpdateAsync(product, cancellationToken);

        return Ok(product.ToDto());
    }

    [HttpDelete("{sku}")]
    public async Task<IActionResult> Deactivate(string sku, CancellationToken cancellationToken)
    {
        var product = await _productService.GetBySkuAsync(sku, cancellationToken);
        if (product == null)
        {
            return NotFound();
        }

        product.IsActive = false;
        await _productService.UpdateAsync(product, cancellationToken);

        return NoContent();
    }
}
