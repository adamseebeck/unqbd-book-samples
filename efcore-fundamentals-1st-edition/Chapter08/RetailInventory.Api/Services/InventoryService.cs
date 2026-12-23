using Microsoft.EntityFrameworkCore;
using RetailInventory.Data.Context;
using RetailInventory.Domain.Entities;

namespace RetailInventory.Api.Services;

public class InventoryService
{
    private readonly RetailDbContext _context;

    public InventoryService(RetailDbContext context)
    {
        _context = context;
    }

    public async Task<Product> CreateProductAsync(
        string name,
        string sku,
        decimal price,
        int categoryId)
    {
        // Retrieve the existing category (connected scenario)
        var category = await _context.Categories
            .FirstOrDefaultAsync(c => c.Id == categoryId);

        if (category == null)
            throw new ArgumentException("Category not found");

        var product = new Product
        {
            Name = name,
            Sku = sku,
            Price = price,
            StockQuantity = 0,
            CategoryId = categoryId,
            Category = category
        };

        _context.Products.Add(product);
        await _context.SaveChangesAsync();

        return product;
    }

    public async Task UpdateStockQuantityAsync(int productId, int newQuantity)
    {
        var product = await _context.Products
            .FirstOrDefaultAsync(p => p.Id == productId);

        if (product == null)
            throw new ArgumentException("Product not found");

        product.StockQuantity = newQuantity;
        product.LastRestocked = DateTime.UtcNow;

        await _context.SaveChangesAsync();
    }

    public void UpdateProductDisconnected(Product updatedProduct)
    {
        _context.Products.Update(updatedProduct);
        _context.SaveChanges();
    }

    public async Task DeleteProductAsync(int productId)
    {
        var product = await _context.Products
            .FirstOrDefaultAsync(p => p.Id == productId);

        if (product == null)
            return;

        _context.Products.Remove(product);
        await _context.SaveChangesAsync();
    }

    public async Task<Order> CreateOrderAsync(int customerId, List<OrderItemDto> items)
    {
        var order = new Order
        {
            CustomerId = customerId,
            OrderDate = DateTime.UtcNow,
            Status = OrderStatus.Pending
        };

        foreach (var item in items)
        {
            var product = await _context.Products
                .FirstOrDefaultAsync(p => p.Id == item.ProductId);

            if (product == null || item.Quantity < 1 || product.StockQuantity < item.Quantity)
            {
                _context.ChangeTracker.Clear(); // Drop the stock changes made so far
                throw new InvalidOperationException(
                    $"Cannot order {item.Quantity} of product {item.ProductId}");
            }

            product.StockQuantity -= item.Quantity;

            order.OrderItems.Add(new OrderItem
            {
                ProductId = item.ProductId,
                Quantity = item.Quantity,
                UnitPrice = product.Price
            });
        }

        order.TotalAmount = order.OrderItems.Sum(i => i.Quantity * i.UnitPrice);
        _context.Orders.Add(order);
        await _context.SaveChangesAsync();

        return order;
    }

    public async Task UpdateOrderStatusAsync(OrderStatusUpdateDto dto)
    {
        var order = new Order { Id = dto.OrderId };

        _context.Orders.Attach(order);
        order.Status = dto.NewStatus;
        // Pending is the default value, so EF Core would not see it as a change
        _context.Entry(order).Property(o => o.Status).IsModified = true;
        order.ModifiedDate = DateTime.UtcNow;

        await _context.SaveChangesAsync();
    }

    public void ProcessDisconnectedOrder(Order order)
    {
        _context.Orders.Attach(order);

        _context.Entry(order).State = EntityState.Modified;

        foreach (var item in order.OrderItems)
        {
            if (item.Id == 0)
                _context.Entry(item).State = EntityState.Added;
            else
                _context.Entry(item).State = EntityState.Modified;
        }

        _context.SaveChanges();
    }

    public Task BulkImportProductsAsync(IReadOnlyList<ProductImportDto> products)
    {
        var strategy = _context.Database.CreateExecutionStrategy();
        return strategy.ExecuteAsync(() =>
        {
            _context.ChangeTracker.Clear(); // A retry starts again from the first product
            return ImportProductsAsync(products);
        });
    }

    private async Task ImportProductsAsync(IReadOnlyList<ProductImportDto> products)
    {
        using var transaction = await _context.Database.BeginTransactionAsync();

        try
        {
            int count = 0;

            foreach (var dto in products)
            {
                var product = new Product
                {
                    Name = dto.Name,
                    Sku = dto.Sku,
                    Price = dto.Price,
                    CategoryId = dto.CategoryId
                };

                _context.Products.Add(product);

                // Process in batches to manage ChangeTracker memory consumption
                if (++count % 1000 == 0)
                {
                    await _context.SaveChangesAsync();
                    _context.ChangeTracker.Clear(); // Detach entities to free memory
                }
            }

            // Persist final batch and commit
            await _context.SaveChangesAsync();
            await transaction.CommitAsync();
        }
        catch
        {
            // The using statement rolls back. An explicit rollback here would
            // hide the real error when the connection is lost.
            _context.ChangeTracker.Clear();
            throw;
        }
    }

    public async Task UpdateStockAsync(int productId, int quantityAdjustment)
    {
        var product = await _context.Products.FindAsync(productId);
        if (product == null) throw new InvalidOperationException("Product not found");

        if (product.StockQuantity + quantityAdjustment < 0)
            throw new InvalidOperationException("Insufficient stock available.");

        product.StockQuantity += quantityAdjustment;

        try
        {
            await _context.SaveChangesAsync();
        }
        catch (DbUpdateConcurrencyException ex)
        {
            // Conflict detected; implement resolution strategy
            await HandleConcurrencyConflictAsync(ex, quantityAdjustment);
        }
    }

    private async Task HandleConcurrencyConflictAsync(
        DbUpdateConcurrencyException ex, int quantityAdjustment)
    {
        var entry = ex.Entries.Single();
        var databaseValues = await entry.GetDatabaseValuesAsync();

        if (databaseValues == null)
        {
            throw new InvalidOperationException("The product was deleted by another user.");
        }

        // Take over the database values, so the other user's changes are kept
        entry.OriginalValues.SetValues(databaseValues);
        entry.CurrentValues.SetValues(databaseValues);

        // Reapply business logic: apply the adjustment to the current stock
        var product = (Product)entry.Entity;
        var currentStock = (int)databaseValues["StockQuantity"]!;

        if (currentStock + quantityAdjustment < 0)
        {
            entry.State = EntityState.Detached; // A later save must not write the old value
            throw new InvalidOperationException("Insufficient stock available.");
        }

        product.StockQuantity = currentStock + quantityAdjustment;

        // Retry with refreshed values
        await _context.SaveChangesAsync();
    }

    private async Task HandleClientWinsAsync(DbUpdateConcurrencyException ex)
    {
        var entry = ex.Entries.Single();
        var databaseValues = await entry.GetDatabaseValuesAsync();

        if (databaseValues == null)
        {
            throw new InvalidOperationException("The product was deleted by another user.");
        }

        // Update original values to match database, but keep current entity values
        entry.OriginalValues.SetValues(databaseValues);

        // Force save with client values
        await _context.SaveChangesAsync();
    }

    private async Task HandleStoreWinsAsync(DbUpdateConcurrencyException ex)
    {
        var entry = ex.Entries.Single();
        var databaseValues = await entry.GetDatabaseValuesAsync();

        if (databaseValues == null)
        {
            throw new InvalidOperationException("The product was deleted by another user.");
        }

        // Overwrite current values with database state
        entry.CurrentValues.SetValues(databaseValues);

        // Refresh original values to prevent further concurrency exceptions
        entry.OriginalValues.SetValues(databaseValues);

        // Or detach the entity if no further processing is needed
        // entry.State = EntityState.Detached;
    }
}
