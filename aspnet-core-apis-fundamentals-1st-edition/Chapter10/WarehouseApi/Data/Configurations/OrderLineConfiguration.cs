public class OrderLineConfiguration : IEntityTypeConfiguration<OrderLine>
{
    public void Configure(EntityTypeBuilder<OrderLine> builder)
    {
        builder.HasKey(ol => ol.Id);
        builder.HasOne(ol => ol.Product).WithMany().HasForeignKey(ol => ol.ProductSku);
        builder.Property(ol => ol.ProductSku).HasMaxLength(50).IsRequired();
        builder.Property(ol => ol.RequestedQuantity).IsRequired();
        builder.Property(ol => ol.ReservedQuantity).IsRequired()
            .IsConcurrencyToken();
        builder.Property(ol => ol.ShippedQuantity).IsRequired();
    }
}
