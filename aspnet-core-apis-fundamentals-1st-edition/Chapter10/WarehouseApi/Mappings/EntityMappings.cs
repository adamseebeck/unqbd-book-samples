using WarehouseApi.Contracts;

namespace WarehouseApi.Mappings;

public static class EntityMappings
{
    public static ProductDto ToDto(this Product product) =>
        new(product.Sku, product.Name, product.Description, product.UnitPrice, product.IsActive);

    public static StockItemDto ToDto(this StockItem item) =>
        new(item.WarehouseCode,
            item.ProductSku,
            item.OnHand,
            item.Reserved,
            item.OnHand - item.Reserved,
            item.ReorderThreshold);

    public static OrderDto ToDto(this Order order) =>
        new(order.Id,
            order.CustomerReference,
            order.Status,
            order.CreatedDate,
            order.FulfillmentWarehouseCode,
            order.Lines.Select(l => new OrderLineDto(
                l.Id, l.ProductSku, l.RequestedQuantity, l.ReservedQuantity, l.ShippedQuantity)).ToList());
}
