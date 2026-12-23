public class FulfillmentJobConfiguration : IEntityTypeConfiguration<FulfillmentJob>
{
    public void Configure(EntityTypeBuilder<FulfillmentJob> builder)
    {
        builder.HasKey(fj => fj.Id);
        builder.Property(fj => fj.JobType).HasMaxLength(50).IsRequired();
        builder.Property(fj => fj.Status).HasMaxLength(50).IsRequired();
        builder.Property(fj => fj.CreatedAt).IsRequired();
        builder.Property(fj => fj.CorrelationId).HasMaxLength(100);
    }
}
