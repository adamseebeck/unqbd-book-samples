public class PaymentModel : PageModel
{
    [BindProperty]
    public PaymentInfo? Payment { get; set; }

    public string Message { get; private set; } = string.Empty;

    public IActionResult OnPost()
    {
        if (!ModelState.IsValid) return Page();

        Message = Payment switch
        {
            CreditCardInfo card => $"Credit card expiring {card.Expiry}",
            BankTransferInfo bank => $"Bank transfer to routing number {bank.RoutingNumber}",
            _ => "No payment was bound"
        };
        return Page();
    }
}
