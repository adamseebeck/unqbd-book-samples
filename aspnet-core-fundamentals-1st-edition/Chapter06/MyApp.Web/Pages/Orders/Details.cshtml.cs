using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using MyApp.Web.Models;
using MyApp.Web.Services;

namespace MyApp.Web.Pages.Orders;

// Order data belongs to one customer, so no browser or proxy may keep it
[ResponseCache(NoStore = true)]
public class DetailsModel : PageModel
{
    private readonly IOrderRepository _orderRepository;
    private readonly IPaymentGateway _paymentGateway;

    public DetailsModel(
        IOrderRepository orderRepository,
        IPaymentGateway paymentGateway)
    {
        _orderRepository = orderRepository;
        _paymentGateway = paymentGateway;
    }

    [BindProperty(SupportsGet = true)]
    public int Id { get; set; }

    public OrderViewModel Order { get; set; } = null!;

    [TempData]
    public string? StatusMessage { get; set; }

    public async Task<IActionResult> OnGetAsync()
    {
        var order = await _orderRepository.GetByIdAsync(Id);

        if (order is null)
        {
            return NotFound();
        }

        Order = MapToViewModel(order);
        return Page();
    }

    public async Task<IActionResult> OnPostRefundAsync()
    {
        if (!User.IsInRole("Admin"))
        {
            return Forbid();
        }

        // Only one request can move the order out of Completed, so it is refunded once
        if (!await _orderRepository.TryChangeStatusAsync(Id, "Completed", "Refunding"))
        {
            return RedirectToPage(new { id = Id });
        }

        var result = await _paymentGateway.ProcessRefundAsync(Id);

        if (result.Success)
        {
            await _orderRepository.TryChangeStatusAsync(Id, "Refunding", "Refunded");
            StatusMessage = "Refund processed successfully.";
            return RedirectToPage(new { id = Id });
        }

        await _orderRepository.TryChangeStatusAsync(Id, "Refunding", "Completed");
        ModelState.AddModelError(string.Empty, result.ErrorMessage);
        return await OnGetAsync();
    }

    public async Task<IActionResult> OnPostCancelAsync()
    {
        if (await _orderRepository.TryChangeStatusAsync(Id, "Pending", "Cancelled"))
        {
            StatusMessage = "Order cancelled.";
        }

        return RedirectToPage(new { id = Id });
    }

    private static OrderViewModel MapToViewModel(Order order)
    {
        return new OrderViewModel
        {
            Id = order.Id,
            CustomerName = order.Customer.Name,
            Total = order.Total,
            Status = order.Status,
            Items = order.Items.Select(i => new OrderItemViewModel
            {
                ProductName = i.ProductName,
                Quantity = i.Quantity,
                UnitPrice = i.UnitPrice
            }).ToList()
        };
    }
}

public class OrderViewModel
{
    public int Id { get; set; }
    public string CustomerName { get; set; } = string.Empty;
    public decimal Total { get; set; }
    public string Status { get; set; } = string.Empty;
    public List<OrderItemViewModel> Items { get; set; } = new();
}

public class OrderItemViewModel
{
    public string ProductName { get; set; } = string.Empty;
    public int Quantity { get; set; }
    public decimal UnitPrice { get; set; }
}
