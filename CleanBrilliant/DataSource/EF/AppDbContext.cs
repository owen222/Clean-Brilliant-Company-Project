using CleanBrilliant.Domain.Entity;
using Microsoft.EntityFrameworkCore;
using Npgsql.EntityFrameworkCore.PostgreSQL;

namespace CleanBrilliantProject.Data.Ef
{
    public class AppDbContext : DbContext
    {
        public AppDbContext(DbContextOptions<AppDbContext> options) : base(options) { }

        public DbSet<InventoryMovementSnapshot> InventoryMovementSnapshots => Set<InventoryMovementSnapshot>();

        protected override void OnModelCreating(ModelBuilder modelBuilder)
        {
            modelBuilder.HasPostgresEnum<MovementCategory>("clean_brilliant_company", "movement_category");

            modelBuilder.Entity<InventoryMovementSnapshot>(entity =>
            {
                entity.ToTable("inventory_movement_snapshot", "clean_brilliant_company");

                entity.HasKey(item => item.InventorySnapshotId);

                entity.Property(item => item.InventorySnapshotId)
                    .HasColumnName("snapshot_id")
                    .ValueGeneratedOnAdd();

                entity.Property(item => item.ProductId)
                    .HasColumnName("product_id")
                    .IsRequired();

                entity.Property(item => item.PeriodStart)
                    .HasColumnName("period_start")
                    .HasColumnType("date")
                    .IsRequired();

                entity.Property(item => item.PeriodEnd)
                    .HasColumnName("period_end")
                    .HasColumnType("date")
                    .IsRequired();

                entity.Property(item => item.TotalOutboundQty)
                    .HasColumnName("total_outbound_qty")
                    .IsRequired();

                entity.Property(item => item.SalesVelocity)
                    .HasColumnName("sales_velocity")
                    .HasColumnType("numeric")
                    .IsRequired();

                entity.Property(item => item.DaysInStock)
                    .HasColumnName("days_in_stock")
                    .IsRequired();

                entity.Property(item => item.MovementCategory)
                    .HasColumnName("movement_category")
                    .HasColumnType("clean_brilliant_company.movement_category")
                    .IsRequired();

                entity.Property(item => item.GeneratedAt)
                    .HasColumnName("generated_at")
                    .HasColumnType("timestamp without time zone")
                    .IsRequired();

                entity.HasIndex(item => new { item.ProductId, item.PeriodStart, item.PeriodEnd })
                    .IsUnique();
            });
        }
    }
}
