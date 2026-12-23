public class InventoryService
{
    private readonly IStockRepository _repository;

    public InventoryService(IStockRepository repository)
    {
        _repository = repository;
    }

    public async Task<ReservationResult> ReserveStockAsync(
        string sku, string warehouseCode, int quantity, CancellationToken ct)
    {
        var item = await _repository.GetByProductAndWarehouseAsync(
            sku, warehouseCode, ct);

        if (item == null)
            return ReservationResult.Failure("Stock item not found");

        var available = item.OnHandQuantity - item.ReservedQuantity;
        if (available < quantity)
            return ReservationResult.Failure("Insufficient stock");

        item.ReservedQuantity += quantity;
        await _repository.UpdateAsync(item, ct);

        return ReservationResult.Success();
    }
}
