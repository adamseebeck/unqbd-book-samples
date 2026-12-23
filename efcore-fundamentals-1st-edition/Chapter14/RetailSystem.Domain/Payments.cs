namespace RetailSystem.Domain;

public abstract class PaymentMethod
{
    public int Id { get; set; }
    public decimal Amount { get; set; }
    public DateTime ProcessedDate { get; set; }
    public int OrderId { get; set; }
    public Order Order { get; set; } = null!;
}

public class CreditCardPayment : PaymentMethod
{
    // Never store the full card number or the security code (CVV)
    public string PaymentToken { get; set; } = string.Empty;
    public string CardLastFour { get; set; } = string.Empty;
    public string CardHolderName { get; set; } = string.Empty;
    public DateTime ExpiryDate { get; set; }
}

public class BankTransferPayment : PaymentMethod
{
    public string AccountLastFour { get; set; } = string.Empty;
    public string BankName { get; set; } = string.Empty;
    public string SwiftCode { get; set; } = string.Empty;
}

public class CashPayment : PaymentMethod
{
    public string ReceivedBy { get; set; } = string.Empty;
    public string ReceiptNumber { get; set; } = string.Empty;
}
