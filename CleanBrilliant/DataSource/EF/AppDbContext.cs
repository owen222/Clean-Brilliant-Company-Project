using CleanBrilliant.Domain.Entity;
using CleanBrilliant.Domain.Enums;
using Microsoft.EntityFrameworkCore;

namespace CleanBrilliantProject.Data.Ef
{
    public class AppDbContext : DbContext
    {
        public AppDbContext(DbContextOptions<AppDbContext> options) : base(options) { }

        protected override void OnModelCreating(ModelBuilder modelBuilder)
        {
            base.OnModelCreating(modelBuilder);

            modelBuilder.ApplyConfigurationsFromAssembly(typeof(AppDbContext).Assembly);

            modelBuilder.Entity<Transaction>(entity =>
            {
                entity.ToTable("transactions", "clean_brilliant_company");
                entity.HasKey(x => x.TransactionId);

                entity.Property(x => x.TransactionId)
                    .HasColumnName("txn_id")
                    .ValueGeneratedOnAdd();

                entity.Property(x => x.ProductId)
                    .HasColumnName("product_id");

                entity.Property(x => x.ProductItemId)
                    .HasColumnName("product_batch_id");

                entity.Property(x => x.Timestamp)
                    .HasColumnName("txn_datetime");

                entity.Property(x => x.QuantityChange)
                    .HasColumnName("qty_change");

                entity.Property(x => x.TotalQtyAfterChange)
                    .HasColumnName("total_qty_after_change");

                entity.Property(x => x.TransactionType)
                    .HasColumnName("txn_type")
                    .HasConversion(
                        v => v.ToString(),
                        v => Enum.Parse<TransactionType>(v, true)
                    );
            });

            modelBuilder.Entity<KpiConfiguration>(entity =>
            {
                entity.ToTable("kpi_configuration", "clean_brilliant_company");
                entity.HasKey(x => x.ConfigId);

                entity.Property(x => x.ConfigId)
                    .HasColumnName("config_id")
                    .ValueGeneratedOnAdd();

                entity.Property(x => x.KpiName)
                    .HasColumnName("kpi_name");

                entity.Property(x => x.DataSource)
                    .HasColumnName("data_source");

                entity.Property(x => x.CalculationFormula)
                    .HasColumnName("calculation_formula");

                entity.Property(x => x.RefreshFrequency)
                    .HasColumnName("refresh_frequency");

                entity.Property(x => x.ThresholdWarning)
                    .HasColumnName("threshold_warning");

                entity.Property(x => x.IsActive)
                    .HasColumnName("is_active");

                entity.Property(x => x.DashboardPosition)
                    .HasColumnName("dashboard_position");
            });

            modelBuilder.Entity<InventoryMovementSnapshot>(entity =>
            {
                entity.ToTable("inventory_movement_snapshot", "clean_brilliant_company");
                entity.HasKey(x => x.SnapshotId);

                entity.Property(x => x.SnapshotId)
                    .HasColumnName("snapshot_id")
                    .ValueGeneratedOnAdd();

                entity.Property(x => x.ProductId)
                    .HasColumnName("product_id");

                entity.Property(x => x.PeriodStart)
                    .HasColumnName("period_start");

                entity.Property(x => x.PeriodEnd)
                    .HasColumnName("period_end");

                entity.Property(x => x.TotalOutboundQty)
                    .HasColumnName("total_outbound_qty");

                entity.Property(x => x.SalesVelocity)
                    .HasColumnName("sales_velocity");

                entity.Property(x => x.DaysInStock)
                    .HasColumnName("days_in_stock");

                entity.Property(x => x.GeneratedAt)
                    .HasColumnName("generated_at");

                entity.Property(x => x.MovementCategory)
                    .HasColumnName("movement_category")
                    .HasConversion(
                        v => v.ToString(),
                        v => Enum.Parse<MovementCategory>(v, true)
                    );
            });

            modelBuilder.Entity<PerformanceRecord>(entity =>
            {
                entity.ToTable("performance_record", "clean_brilliant_company");
                entity.HasKey(x => x.PerformanceRecordId);

                entity.Property(x => x.PerformanceRecordId)
                    .HasColumnName("performance_record_id")
                    .ValueGeneratedOnAdd();

                entity.Property(x => x.SupplierId)
                    .HasColumnName("supplier_id");

                entity.Property(x => x.TransactionDate)
                    .HasColumnName("transaction_date");

                entity.Property(x => x.OnTimeScore)
                    .HasColumnName("on_time_score");

                entity.Property(x => x.AccuracyScore)
                    .HasColumnName("accuracy_score");

                entity.Property(x => x.FinalScore)
                    .HasColumnName("final_score");

                entity.Property(x => x.RiskLevel)
                    .HasColumnName("risk_level")
                    .HasConversion(
                        v => v.ToString(),
                        v => Enum.Parse<RiskLevel>(v, true)
                    );
            });
        }

        public DbSet<KpiConfiguration> KpiConfigurations { get; set; }
        public DbSet<Transaction> Transactions { get; set; }
        public DbSet<InventoryMovementSnapshot> InventoryMovementSnapshots { get; set; }
        public DbSet<Forecast> Forecasts { get; set; }
        public DbSet<PerformanceRecord> PerformanceRecords { get; set; }
    }
}