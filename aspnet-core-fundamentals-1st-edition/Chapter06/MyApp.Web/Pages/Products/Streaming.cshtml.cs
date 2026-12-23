using Microsoft.AspNetCore.Mvc.RazorPages;
using MyApp.Web.Models;
using MyApp.Web.Services;

namespace MyApp.Web.Pages.Products;

public class StreamingModel : PageModel
{
    private readonly IProductService _productService;

    public StreamingModel(IProductService productService)
    {
        _productService = productService;
    }

    public IAsyncEnumerable<Product> Products { get; set; } = AsyncEnumerable.Empty<Product>();

    public void OnGet()
    {
        Products = _productService.GetAllAsync();
    }
}
