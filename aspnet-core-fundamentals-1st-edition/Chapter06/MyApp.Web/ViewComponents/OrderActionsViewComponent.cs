using Microsoft.AspNetCore.Mvc;

namespace MyApp.Web.ViewComponents;

public class OrderActionsViewComponent : ViewComponent
{
    public IViewComponentResult Invoke(int orderId, string status)
    {
        var model = new OrderActionsViewModel
        {
            OrderId = orderId,
            CanRefund = status == "Completed" && User.IsInRole("Admin"),
            CanCancel = status == "Pending"
        };

        return View(model);
    }
}

public class OrderActionsViewModel
{
    public int OrderId { get; set; }
    public bool CanRefund { get; set; }
    public bool CanCancel { get; set; }
}
