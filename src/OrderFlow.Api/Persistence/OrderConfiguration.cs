using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using OrderFlow.Api.Domain;

namespace OrderFlow.Api.Persistence;

internal sealed class OrderConfiguration : IEntityTypeConfiguration<Order>
{
    public void Configure(EntityTypeBuilder<Order> order)
    {
        order.ToTable("orders");
        order.HasKey(o => o.Id);
        order.Property(o => o.Id).ValueGeneratedNever(); // the domain creates ids, not the database

        order.Property(o => o.CustomerEmail).HasMaxLength(320).IsRequired();
        order.Property(o => o.Status).HasConversion<string>().HasMaxLength(20); // readable in the DB
        order.Property(o => o.PlacedAt).IsRequired();

        // Lines are part of the aggregate: saved, loaded and deleted together with their order.
        order.OwnsMany(o => o.Lines, line =>
        {
            line.ToTable("order_lines");
            line.WithOwner().HasForeignKey("OrderId");
            line.Property<int>("Id");
            line.HasKey("Id");
            line.Property(l => l.Sku).HasMaxLength(64).IsRequired();
            line.Property(l => l.Quantity).IsRequired();
        });
        // Read and write the private _lines list; the public property is read-only.
        order.Navigation(o => o.Lines).UsePropertyAccessMode(PropertyAccessMode.Field);
    }
}
