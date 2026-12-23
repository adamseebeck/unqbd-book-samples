public class WarehouseConfiguration : IEntityTypeConfiguration<Warehouse>
{
    public void Configure(EntityTypeBuilder<Warehouse> builder)
    {
        builder.HasKey(w => w.Code);
        builder.Property(w => w.Code).HasMaxLength(20);
        builder.Property(w => w.Name).HasMaxLength(100).IsRequired();
        builder.Property(w => w.Location).HasMaxLength(200);
        builder.Property(w => w.Status).HasConversion<string>().HasMaxLength(50);
        builder.Property(w => w.IsActive).IsRequired();
    }
}
