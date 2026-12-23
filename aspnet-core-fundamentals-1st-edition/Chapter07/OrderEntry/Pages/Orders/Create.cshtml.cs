public class CreateModel : PageModel
{
    private readonly IOrderRepository _repository;
    private readonly IWebHostEnvironment _environment;

    public CreateModel(IOrderRepository repository, IWebHostEnvironment environment)
    {
        _repository = repository;
        _environment = environment;
    }

    [BindProperty]
    public OrderFormModel OrderForm { get; set; } = new();

    [BindProperty]
    [Display(Name = "Purchase Order Document")]
    public IFormFile? PurchaseOrderFile { get; set; }

    public void OnGet()
    {
        // Initialize with empty line item
        OrderForm.LineItems.Add(new LineItemFormModel());
    }

    public async Task<IActionResult> OnPostAsync()
    {
        // Show the form again with the validation messages
        if (!ModelState.IsValid)
        {
            return Page();
        }

        // Handle file upload if present
        string? filePath = null;
        if (PurchaseOrderFile != null && PurchaseOrderFile.Length > 0)
        {
            if (PurchaseOrderFile.Length > 10 * 1024 * 1024) // 10MB limit
            {
                ModelState.AddModelError("PurchaseOrderFile", "File size exceeds 10MB limit");
                return Page();
            }

            // Never trust the browser's file name: check the type, then choose our own name
            var extension = Path.GetExtension(PurchaseOrderFile.FileName).ToLowerInvariant();
            if (extension is not (".pdf" or ".docx"))
            {
                ModelState.AddModelError("PurchaseOrderFile", "Only PDF and DOCX files are accepted");
                return Page();
            }

            // Keep uploads outside wwwroot so they are not served to anyone who has the URL
            var uploadsFolder = Path.Combine(_environment.ContentRootPath, "uploads");
            Directory.CreateDirectory(uploadsFolder);

            filePath = Path.Combine(uploadsFolder, $"{Guid.NewGuid()}{extension}");
            await using var stream = System.IO.File.Create(filePath);
            await PurchaseOrderFile.CopyToAsync(stream);
        }

        // Map to domain model
        var order = new Order
        {
            Id = Guid.NewGuid(),
            CustomerEmail = OrderForm.CustomerEmail,
            DeliveryDate = OrderForm.DeliveryDate,
            LineItems = OrderForm.LineItems.Select(li => new LineItem
            {
                ProductId = li.ProductId,
                Quantity = li.Quantity,
                // Staff type the price here. In a shop, look it up by ProductId
                // and never take it from the browser.
                UnitPrice = li.UnitPrice,
                ProductName = "Product " + li.ProductId // Simplified lookup
            }).ToList(),
            PurchaseOrderFilePath = filePath,
            TotalAmount = new Money(
                OrderForm.LineItems.Sum(li => li.Quantity * li.UnitPrice.Amount),
                OrderForm.LineItems.FirstOrDefault()?.UnitPrice.Currency ?? "USD")
        };

        await _repository.SaveAsync(order);

        TempData["SuccessMessage"] = $"Order {order.Id} created successfully";
        return RedirectToPage("Details", new { id = order.Id });
    }
}

public class OrderFormModel : IValidatableObject
{
    [Required]
    [EmailAddress]
    public string CustomerEmail { get; set; } = string.Empty;

    [Required]
    [FutureDate]
    public DateTime DeliveryDate { get; set; }

    [Required]
    [MinLength(1, ErrorMessage = "At least one line item is required")]
    public List<LineItemFormModel> LineItems { get; set; } = new();

    public IEnumerable<ValidationResult> Validate(ValidationContext validationContext)
    {
        if (LineItems.Sum(li => li.Quantity * li.UnitPrice.Amount) <= 0)
        {
            yield return new ValidationResult("Order total must be greater than zero",
                new[] { nameof(LineItems) });
        }

        if (LineItems.Select(li => li.UnitPrice.Currency).Distinct().Count() > 1)
        {
            yield return new ValidationResult("All line items must use the same currency",
                new[] { nameof(LineItems) });
        }
    }
}

public class LineItemFormModel
{
    [Range(1, int.MaxValue)]
    public int ProductId { get; set; }

    [Range(1, 1000)]
    public int Quantity { get; set; }

    [Required]
    public Money UnitPrice { get; set; } = new(0, "USD");
}
