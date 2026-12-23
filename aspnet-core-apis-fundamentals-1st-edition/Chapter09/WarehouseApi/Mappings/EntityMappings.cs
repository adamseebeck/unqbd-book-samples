using WarehouseApi.Contracts;
using WarehouseApi.Models;

namespace WarehouseApi.Mappings;

public static class EntityMappings
{
    public static ProductDto ToDto(this Product product) =>
        new(product.Sku, product.Name, product.Description, product.UnitPrice, product.IsActive);

    public static StockItemDto ToDto(this StockItem item) =>
        new(item.WarehouseCode,
            item.Sku,
            item.OnHand,
            item.Reserved,
            item.OnHand - item.Reserved,
            item.ReorderThreshold);

    public static StockAdjustmentDto ToDto(this StockAdjustment adj) =>
        new(adj.Id, adj.WarehouseCode, adj.Sku, adj.QuantityChange,
            adj.PreviousOnHand, adj.NewOnHand, adj.ReasonCode, adj.Timestamp);

    public static OrderDto ToDto(this Order order) =>
        new(order.Id,
            order.CustomerReference,
            order.Status,
            order.CreatedDate,
            order.FulfillmentWarehouse,
            order.Lines.Select(l => new OrderLineDto(
                l.Id, l.Sku, l.RequestedQuantity, l.ReservedQuantity, l.ShippedQuantity)).ToList());
}
