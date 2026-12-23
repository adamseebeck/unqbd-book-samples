public class CreateOrderModel : PageModel
{
    [BindProperty]
    public OrderFormModel Order { get; set; } = new();

    public void OnGet()
    {
        // Initialize with one empty line item for the UI
        Order.LineItems.Add(new LineItemModel());
    }

    public IActionResult OnPost()
    {
        if (!ModelState.IsValid)
        {
            return Page();
        }

        // Process the order with bound LineItems collection
        var orderId = Guid.NewGuid(); // Save the order here and use its real ID
        return RedirectToPage("OrderConfirmation", new { id = orderId });
    }
}
