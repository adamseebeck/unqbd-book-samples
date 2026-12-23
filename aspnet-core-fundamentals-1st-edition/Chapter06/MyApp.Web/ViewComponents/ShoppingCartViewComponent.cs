using Microsoft.AspNetCore.Mvc;
using MyApp.Web.Services;

namespace MyApp.Web.ViewComponents;

public class ShoppingCartViewComponent : ViewComponent
{
    private readonly ICartService _cartService;

    public ShoppingCartViewComponent(ICartService cartService)
    {
        _cartService = cartService;
    }

    public async Task<IViewComponentResult> InvokeAsync(string? userId)
    {
        var itemCount = await _cartService.GetItemCountAsync(userId);
        return View(itemCount);
    }
}
