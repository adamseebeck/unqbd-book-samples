public class StockAdjustmentConfiguration : IEntityTypeConfiguration<StockAdjustment>
{
    public void Configure(EntityTypeBuilder<StockAdjustment> builder)
    {
        builder.HasKey(sa => sa.Id);
        builder.HasOne(sa => sa.StockItem).WithMany().HasForeignKey(sa => sa.StockItemId);
        builder.Property(sa => sa.ReasonCode).HasMaxLength(50).IsRequired();
        builder.Property(sa => sa.QuantityChange).IsRequired();
        builder.Property(sa => sa.AdjustedAt).IsRequired();
    }
}
