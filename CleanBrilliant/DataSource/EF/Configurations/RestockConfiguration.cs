using CleanBrilliant.Domain.Entity;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace CleanBrilliantProject.Data.Ef.Configurations
{
    public sealed class RestockOrderConfiguration : IEntityTypeConfiguration<RestockOrder>
    {
        public void Configure(EntityTypeBuilder<RestockOrder> builder)
        {
            builder.ToTable("restock_order", "clean_brilliant_company");

            builder.HasKey(x => x.RestockOrderId);
            builder.Property(x => x.RestockOrderId)
                .HasColumnName("restock_order_id")
                .ValueGeneratedOnAdd();

            builder.Property(x => x.OrderDate)
                .HasColumnName("order_date")
                .HasColumnType("date");

            builder.Property(x => x.ExpectedDeliveryDate)
                .HasColumnName("expected_delivery_date")
                .HasColumnType("date");

            builder.Property(x => x.Status)
                .HasColumnName("status")
                .HasConversion(
                    v => v.ToString(), // enum -> "PENDING"
                    v => Enum.Parse<RestockOrderStatus>(v) // "PENDING" -> enum
                )
                .HasMaxLength(15); 

            builder.Property(x => x.Quantity)
                .HasColumnName("quantity")
                .IsRequired();

            builder.Property(x => x.SupplierId)
                .HasColumnName("supplier_id")
                .IsRequired();

            builder.Property(x => x.ProductId)
                .HasColumnName("product_id")
                .IsRequired();

            builder.HasMany<InboundStock>()
                .WithOne()
                .HasForeignKey(x => x.RestockOrderId)
                .OnDelete(DeleteBehavior.Restrict);

            builder.HasIndex(x => x.SupplierId);
            builder.HasIndex(x => x.ProductId);
        }
    }

    public sealed class InboundStockConfiguration : IEntityTypeConfiguration<InboundStock>
    {
        public void Configure(EntityTypeBuilder<InboundStock> builder)
        {
            builder.ToTable("inbound_stock");

            builder.HasKey(x => x.InboundStockId);
            builder.Property(x => x.InboundStockId)
                .HasColumnName("inbound_stock_id")
                .ValueGeneratedOnAdd();

            builder.Property(x => x.RestockOrderId)
                .HasColumnName("restock_order_id")
                .IsRequired();

            builder.Property(x => x.ArrivalDate)
                .HasColumnName("arrival_date")
                .HasColumnType("date"); 

            builder.Property(x => x.ProductId)
                .HasColumnName("product_id")
                .IsRequired();

            builder.Property(x => x.SupplierId)
                .HasColumnName("supplier_id")
                .IsRequired();

            builder.Property(x => x.SourcePostalCode)
                .HasColumnName("source_postal_code")
                .HasMaxLength(20)
                .IsRequired();

            builder.Property(x => x.Quantity)
                .HasColumnName("quantity")
                .IsRequired();

           
            builder.Property(x => x.ExpiryDate)
                .HasColumnName("expiry_date")
                .HasColumnType("date"); 

            builder.HasIndex(x => x.SupplierId);
            builder.HasIndex(x => x.RestockOrderId);
        }
    }
}