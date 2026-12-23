using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using MyApp.Web.Services;

namespace MyApp.Web.Pages.Products;

public class EditModel : PageModel
{
    private readonly IProductService _productService;
    private readonly ILogger<EditModel> _logger;

    public EditModel(IProductService productService, ILogger<EditModel> logger)
    {
        _productService = productService;
        _logger = logger;
    }

    [BindProperty]
    public ProductInput Input { get; set; } = new();

    [TempData]
    public string? SuccessMessage { get; set; }

    public async Task<IActionResult> OnGetAsync(int id)
    {
        var product = await _productService.GetByIdAsync(id);

        if (product is null)
        {
            return NotFound();
        }

        Input = new ProductInput
        {
            Id = product.Id,
            Name = product.Name,
            Price = product.Price
        };

        return Page();
    }

    public async Task<IActionResult> OnPostAsync(int id)
    {
        if (!ModelState.IsValid)
        {
            return Page();
        }

        try
        {
            await _productService.UpdateAsync(id, Input);
            SuccessMessage = "Product updated successfully.";
            return RedirectToPage("./Index");
        }
        catch (ConcurrencyException ex)
        {
            _logger.LogWarning(ex, "Concurrency conflict updating product {ProductId}", id);
            ModelState.AddModelError(string.Empty, "The product was modified by another user.");
            return Page();
        }
    }

    public async Task<IActionResult> OnPostDeleteAsync(int id)
    {
        await _productService.DeleteAsync(id);
        SuccessMessage = "Product deleted.";
        return RedirectToPage("./Index");
    }
}
