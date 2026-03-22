using CleanBrilliant.Domain.Entity;
using CleanBrilliant.Domain.Enums;
using Microsoft.EntityFrameworkCore.Storage.ValueConversion;
using Microsoft.EntityFrameworkCore;
using Npgsql.EntityFrameworkCore.PostgreSQL;

using CleanBrilliant.Domain.Entity;

namespace CleanBrilliantProject.Data.Ef
{
    public class AppDbContext : DbContext
    {
        public AppDbContext(DbContextOptions<AppDbContext> options) : base(options)
        {
        }

        public DbSet<KpiConfiguration> KpiConfigurations => Set<KpiConfiguration>();
        public DbSet<Transaction> Transactions => Set<Transaction>();
        public DbSet<InventoryMovementSnapshot> InventoryMovementSnapshots => Set<InventoryMovementSnapshot>();
        public DbSet<Forecast> Forecasts => Set<Forecast>();
        // public DbSet<PerformanceRecord> PerformanceRecords => Set<PerformanceRecord>();
        public DbSet<PerformanceRecord> PerformanceRecords { get; set; }
        public DbSet<Supplier> Suppliers { get; set; }

        protected override void OnModelCreating(ModelBuilder modelBuilder)
        {
            base.OnModelCreating(modelBuilder);
            modelBuilder.HasPostgresEnum<CleanBrilliant.Domain.Entity.RiskLevel>();
            modelBuilder.ApplyConfigurationsFromAssembly(typeof(AppDbContext).Assembly);

            modelBuilder.HasPostgresEnum<CleanBrilliant.Domain.Entity.MovementCategory>("clean_brilliant_company", "movement_category");

            modelBuilder.Entity<KpiConfiguration>(entity =>
            {
                entity.ToTable("kpi_configuration", "clean_brilliant_company");
                entity.HasKey(x => x.ConfigId);

                entity.Property(x => x.ConfigId)
                    .HasColumnName("config_id")
                    .ValueGeneratedOnAdd();

                entity.Property(x => x.KpiName).HasColumnName("kpi_name");
                entity.Property(x => x.DataSource).HasColumnName("data_source");
                entity.Property(x => x.CalculationFormula).HasColumnName("calculation_formula");
                entity.Property(x => x.RefreshFrequency).HasColumnName("refresh_frequency");
                entity.Property(x => x.ThresholdWarning).HasColumnName("threshold_warning");
                entity.Property(x => x.IsActive).HasColumnName("is_active");
                entity.Property(x => x.DashboardPosition).HasColumnName("dashboard_position");
            });

            modelBuilder.Entity<Transaction>(entity =>
            {
                entity.ToTable("transactions", "clean_brilliant_company");
                entity.HasKey(x => x.TransactionId);

                entity.Property(x => x.TransactionId)
                    .HasColumnName("txn_id")
                    .ValueGeneratedOnAdd();

                entity.Property(x => x.ProductId).HasColumnName("product_id");
                entity.Property(x => x.ProductItemId).HasColumnName("product_batch_id");
                entity.Property(x => x.Timestamp).HasColumnName("txn_datetime");
                entity.Property(x => x.QuantityChange).HasColumnName("qty_change");
                entity.Property(x => x.TotalQtyAfterChange).HasColumnName("total_qty_after_change");

                entity.Property(x => x.TransactionType)
                    .HasColumnName("txn_type")
                    .HasConversion(
                        v => v.ToString().ToUpperInvariant(),
                        v => TransactionTypeExtensions.ParseTransactionType(v)
                    );
            });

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
                    .HasConversion(
                        v => v.ToString(),
                        v => Enum.Parse<CleanBrilliant.Domain.Entity.MovementCategory>(v, true)
                    )
                    .IsRequired();

                entity.Property(item => item.GeneratedAt)
                    .HasColumnName("generated_at")
                    .HasColumnType("timestamp without time zone")
                    .IsRequired();

                entity.HasIndex(item => new { item.ProductId, item.PeriodStart, item.PeriodEnd })
                    .IsUnique();
            });

            modelBuilder.Entity<PerformanceRecord>(entity =>
            {
                entity.ToTable("performance_record", "clean_brilliant_company");
                entity.HasKey(x => x.PerformanceRecordId);

                entity.Property(x => x.PerformanceRecordId)
                    .HasColumnName("performance_record_id")
                    .ValueGeneratedOnAdd();

                entity.Property(x => x.SupplierId).HasColumnName("supplier_id");
                entity.Property(x => x.TransactionDate).HasColumnName("transaction_date");
                entity.Property(x => x.OnTimeScore).HasColumnName("on_time_score");
                entity.Property(x => x.AccuracyScore).HasColumnName("accuracy_score");
                entity.Property(x => x.FinalScore).HasColumnName("final_score");
                entity.Property(x => x.RiskLevel)
                    .HasColumnName("risk_level")
                    .HasConversion(
                        v => v.ToString(),
                        v => Enum.Parse<RiskLevel>(v, true)
                    );
            });
            modelBuilder.Entity<PerformanceRecord>(entity =>
            {
                entity.ToTable("supplier_scoring");
                entity.HasKey(e => e.PerformanceRecordId);
                entity.Property(e => e.PerformanceRecordId).HasColumnName("performancerecord_id");
                entity.Property(e => e.SupplierId).HasColumnName("supplier_id");
                entity.Property(e => e.TransactionDate).HasColumnName("txn_datetime");
                entity.Property(e => e.OnTimeScore).HasColumnName("on_time_score");
                entity.Property(e => e.AccuracyScore).HasColumnName("accuracy_score");
                entity.Property(e => e.FinalScore).HasColumnName("final_score");
                entity.Property(e => e.RiskLevel).HasColumnName("risk_level");
            });

            // Map Supplier entity to 'supplier' table (singular, lowercase, as in PostgreSQL)
            var supplierCategoryConverter = new ValueConverter<SupplierCategory, string>(
                v => v.ToPostgresString(),
                v => SupplierCategoryExtensions.ParseSupplierCategory(v)
            );
            modelBuilder.Entity<Supplier>(entity =>
            {
                entity.ToTable("supplier");
                entity.HasKey(e => e.SupplierID);
                entity.Property(e => e.SupplierID).HasColumnName("supplier_id");
                entity.Property(e => e.Name).HasColumnName("name");
                entity.Property(e => e.ContactInfo).HasColumnName("contact_info");
                entity.Property(e => e.CountryCode).HasColumnName("country_code");
                entity.Property(e => e.PostalCode).HasColumnName("postal_code");
                entity.Property(e => e.Category)
                      .HasColumnName("category")
                      .HasConversion(supplierCategoryConverter);
            });
        }
    }
}