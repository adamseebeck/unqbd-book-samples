namespace WarehouseApi.Exceptions;

public abstract class DomainException : Exception
{
    protected DomainException(string message) : base(message) { }

    public abstract string ErrorType { get; }
    public abstract int StatusCode { get; }
}

public class NotFoundException : DomainException
{
    public string ResourceType { get; }
    public string ResourceId { get; }

    public NotFoundException(string resourceType, string resourceId)
        : base($"{resourceType} with identifier '{resourceId}' was not found.")
    {
        ResourceType = resourceType;
        ResourceId = resourceId;
    }

    public override string ErrorType => "https://api.warehouse.com/errors/not-found";
    public override int StatusCode => StatusCodes.Status404NotFound;
}

public class ConflictException : DomainException
{
    public string ConflictReason { get; }

    public ConflictException(string message, string conflictReason)
        : base(message)
    {
        ConflictReason = conflictReason;
    }

    public override string ErrorType => "https://api.warehouse.com/errors/conflict";
    public override int StatusCode => StatusCodes.Status409Conflict;
}

public class ValidationException : DomainException
{
    public IReadOnlyDictionary<string, string[]> Errors { get; }

    public ValidationException(string message, Dictionary<string, string[]> errors)
        : base(message)
    {
        Errors = errors;
    }

    public override string ErrorType => "https://api.warehouse.com/errors/validation";
    public override int StatusCode => StatusCodes.Status422UnprocessableEntity;
}

public class InsufficientStockException : ConflictException
{
    public string Sku { get; }
    public string WarehouseCode { get; }
    public int RequestedQuantity { get; }
    public int AvailableQuantity { get; }

    public InsufficientStockException(
        string sku,
        string warehouseCode,
        int requested,
        int available)
        : base(
            $"Insufficient stock for SKU '{sku}' in warehouse '{warehouseCode}'. " +
            $"Requested: {requested}, Available: {available}",
            "INSUFFICIENT_STOCK")
    {
        Sku = sku;
        WarehouseCode = warehouseCode;
        RequestedQuantity = requested;
        AvailableQuantity = available;
    }
}

public class OrderNotFoundException : NotFoundException
{
    public OrderNotFoundException(string orderId)
        : base("Order", orderId) { }
}
