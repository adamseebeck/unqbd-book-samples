public class StockItemConfiguration : IEntityTypeConfiguration<StockItem>
{
    public void Configure(EntityTypeBuilder<StockItem> builder)
    {
        builder.HasKey(si => si.Id);
        builder.HasOne(si => si.Product).WithMany().HasForeignKey(si => si.ProductSku);
        builder.HasOne(si => si.Warehouse).WithMany().HasForeignKey(si => si.WarehouseCode);
        builder.Property(si => si.OnHand).IsRequired();
        builder.Property(si => si.Reserved).IsRequired();
        builder.Property(si => si.ReorderThreshold).IsRequired();
        builder.Property(si => si.RowVersion).IsRowVersion();
        builder.HasIndex(si => new { si.ProductSku, si.WarehouseCode }).IsUnique();
    }
}
