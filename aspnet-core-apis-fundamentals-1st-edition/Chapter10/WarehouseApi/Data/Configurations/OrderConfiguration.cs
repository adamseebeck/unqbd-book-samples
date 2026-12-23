public class OrderConfiguration : IEntityTypeConfiguration<Order>
{
    public void Configure(EntityTypeBuilder<Order> builder)
    {
        builder.HasKey(o => o.Id);
        builder.Property(o => o.CustomerReference).HasMaxLength(100);
        builder.Property(o => o.Status).HasConversion<string>().HasMaxLength(50).IsRequired().IsConcurrencyToken();
        builder.Property(o => o.CreatedDate).IsRequired();
        builder.HasOne(o => o.FulfillmentWarehouse).WithMany().HasForeignKey(o => o.FulfillmentWarehouseCode).IsRequired(false);
        builder.HasMany(o => o.Lines).WithOne().HasForeignKey(ol => ol.OrderId);
    }
}
