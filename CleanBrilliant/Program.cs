using CleanBrilliant.Data.Gateways;
using CleanBrilliant.Stub;
using CleanBrilliant.Data.Mappers;
using CleanBrilliant.DataSource.Gateways;
using CleanBrilliant.Domain.BoundaryInterface;
using CleanBrilliant.Domain.Control;
using CleanBrilliant.Domain.DomainInterface;
using CleanBrilliant.Domain.Entity;
using CleanBrilliant.Domain.Enum;
using CleanBrilliant.Domain.Factory;
using CleanBrilliantProject.Data.Ef;
using Microsoft.EntityFrameworkCore;
using Npgsql;
using CleanBrilliant.Data;

var builder = WebApplication.CreateBuilder(args);

// Add enum mapping for RiskLevel to Npgsql (only in UseNpgsql, not global)
AppContext.SetSwitch("Npgsql.EnableLegacyTimestampBehavior", true);

var envSearchPaths = new[]
{
    Path.Combine(builder.Environment.ContentRootPath, ".env"),
    Path.Combine(Directory.GetParent(builder.Environment.ContentRootPath)?.FullName ?? builder.Environment.ContentRootPath, ".env")
};

var envFilePath = envSearchPaths.FirstOrDefault(File.Exists);
if (envFilePath is not null)
{
    foreach (var line in File.ReadLines(envFilePath))
    {
        if (string.IsNullOrWhiteSpace(line) || line.StartsWith("#"))
        {
            continue;
        }

        var pair = line.Split('=', 2);
        if (pair.Length != 2)
        {
            continue;
        }

        Environment.SetEnvironmentVariable(pair[0].Trim(), pair[1].Trim());
    }
}

//var dbUser = Environment.GetEnvironmentVariable("DB_USER") ?? throw new InvalidOperationException("Missing required environment variable: DB_USER");
//var dbPassword = Environment.GetEnvironmentVariable("DB_PASSWORD") ?? throw new InvalidOperationException("Missing required environment variable: DB_PASSWORD");
//var dbHost = Environment.GetEnvironmentVariable("DB_HOST") ?? throw new InvalidOperationException("Missing required environment variable: DB_HOST");
//var dbPort = Environment.GetEnvironmentVariable("DB_PORT") ?? throw new InvalidOperationException("Missing required environment variable: DB_PORT");
//var dbName = Environment.GetEnvironmentVariable("DB_NAME") ?? throw new InvalidOperationException("Missing required environment variable: DB_NAME");

//if (!int.TryParse(dbPort, out _))
//{
//    throw new InvalidOperationException("DB_PORT must be a valid integer.");
//}

var defaultConnectionString = builder.Configuration.GetConnectionString("DefaultConnection")
    ?? throw new InvalidOperationException("Missing ConnectionStrings:DefaultConnection in configuration.");

//var resolvedConnectionString = defaultConnectionString
//    .Replace("${DB_USER}", dbUser)
//    .Replace("${DB_PASSWORD}", dbPassword)
//    .Replace("${DB_HOST}", dbHost)
//    .Replace("${DB_PORT}", dbPort)
//    .Replace("${DB_NAME}", dbName);

builder.Configuration["ConnectionStrings:DefaultConnection"] = defaultConnectionString;

var connectionString = defaultConnectionString;

var dataSourceBuilder = new NpgsqlDataSourceBuilder(connectionString);
dataSourceBuilder.EnableUnmappedTypes();
dataSourceBuilder.MapEnum<SupplierCategory>("clean_brilliant_company.supplier_category");
dataSourceBuilder.MapEnum<MovementCategory>("clean_brilliant_company.movement_category");
dataSourceBuilder.MapEnum<RiskLevel>("clean_brilliant_company.risk_level");
var dataSource = dataSourceBuilder.Build();

builder.Services.AddSingleton(dataSource);
builder.Services.AddDbContext<AppDbContext>(options =>
    options.UseNpgsql(dataSource, npgsqlOptions =>
    {
        npgsqlOptions.MapEnum<RiskLevel>("clean_brilliant_company.risk_level");
    }));


builder.Services.AddScoped<CategoryManager>();
builder.Services.AddScoped<ProductManager>();
builder.Services.AddScoped<RestockManager>();
builder.Services.AddScoped<StockManager>();
builder.Services.AddScoped<SupplierManager>();
builder.Services.AddScoped<SupplierScoringManager>();
builder.Services.AddScoped<IRestockObserver>(sp => sp.GetRequiredService<SupplierScoringManager>());
builder.Services.AddScoped<TodayTransactionManager>();


builder.Services.AddScoped<ICategoryQuery, CategoryManager>();
builder.Services.AddScoped<ICategoryGateway, CategoryGateway>();
builder.Services.AddScoped<IProductGateway, ProductGateway>();
builder.Services.AddScoped<IProductQuery, ProductManager>();
builder.Services.AddScoped<IRestockGateway, RestockGateway>();
builder.Services.AddScoped<ISupplierAPIClient, SupplierAPIClientStub>();
builder.Services.AddScoped<IInboundStockGateway, InboundStockGateway>();
builder.Services.AddScoped<IStockMapper, StockMapper>();
builder.Services.AddScoped<IStockQuery, StockManager>();
builder.Services.AddScoped<IStockCommand, StockManager>();
builder.Services.AddScoped<ISupplierGateway, SupplierGateway>();
builder.Services.AddScoped<ISupplierQuery, SupplierManager>();
builder.Services.AddScoped<ISupplierProductGateway, SupplierProductGateway>();
builder.Services.AddScoped<ISupplierProductQuery, SupplierProductManager>();
builder.Services.AddScoped<SupplierProductManager>();

builder.Services.AddScoped<IKpiConfigurationMapper, KpiConfigurationMapper>();
builder.Services.AddScoped<IExecutiveDashboardService, ExecutiveDashboardService>();

builder.Services.AddScoped<LeadTimeAnalyticsManager>();
builder.Services.AddScoped<ILeadTimeAnalyticsService>(sp => sp.GetRequiredService<LeadTimeAnalyticsManager>());
builder.Services.AddScoped<IRestockObserver>(sp => sp.GetRequiredService<LeadTimeAnalyticsManager>());
builder.Services.AddScoped<ReplenishmentForecastManager>();
builder.Services.AddScoped<IForecastFactory, ForecastFactory>();
builder.Services.AddScoped<IForecastMapper, ForecastMapper>();
builder.Services.AddScoped<ILeadTimeSnapshotMapper, LeadTimeSnapshotMapper>();
builder.Services.AddScoped<IInventoryMovementSnapshotMapper, InventoryMovementSnapshotMapper>();
builder.Services.AddScoped<IInventoryMovementDataQuery, InventoryMovementDataGateway>();
builder.Services.AddScoped<IInventoryMovementMetrics, MovementMetricsCalculator>();
builder.Services.AddScoped<IMovementSnapshotService, MovementSnapshotService>();
builder.Services.AddScoped<IMovementRankingService, MovementRankingManager>();
builder.Services.AddScoped<IInventoryMovementAnalysisService, InventoryMovementAnalysisService>();

builder.Services.AddScoped<TransactionManager>();
builder.Services.AddScoped<ITransaction, TransactionManager>();
builder.Services.AddScoped<ITransactionDataGateway, TransactionDataGateway>();
builder.Services.AddScoped<ITodayTransactionGateway, TodayTransactionGateway>();

builder.Services.AddScoped<IRestockObserver>(sp => sp.GetRequiredService<SupplierScoringManager>());
// Register the new PerformanceRecord mapper for the dashboard
builder.Services.AddScoped<IPerformanceRecordMapper, PerformanceRecordMapper>();

//Carbon stub
builder.Services.AddScoped<ITotalCarbonService, TotalCarbonServiceStub>();

// Notification Stub
builder.Services.AddScoped<INotification, NotificationStub>();

// Product Detail Writer Stub (Module 3 Team 5)
builder.Services.AddScoped<IProductDetailWriter, ProductDetailWriterStub>();

// Add services to the container.
builder.Services.AddControllersWithViews()
    .AddRazorOptions(options =>
    {
        // Allow Stub area views to live under /Stub/Views/ instead of /Areas/Stub/Views/
        options.AreaViewLocationFormats.Clear();
        options.AreaViewLocationFormats.Add("/Stub/Views/{1}/{0}.cshtml");
        options.AreaViewLocationFormats.Add("/Stub/Views/Shared/{0}.cshtml");
        options.AreaViewLocationFormats.Add("/Views/Shared/{0}.cshtml");
    });

var app = builder.Build();

// Configure the HTTP request pipeline.
if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Home/Error");
    // The default HSTS value is 30 days. You may want to change this for production scenarios, see https://aka.ms/aspnetcore-hsts.
    app.UseHsts();
}

app.UseHttpsRedirection();
app.UseRouting();

app.UseAuthorization();

app.MapStaticAssets();

app.MapControllerRoute(
    name: "stub",
    pattern: "Stub/{controller=ReturnItemPage}/{action=Index}/{id?}",
    defaults: new { area = "Stub" });

app.MapControllerRoute(
    name: "default",
    pattern: "{controller=Home}/{action=Index}/{id?}")
    .WithStaticAssets();

app.Run();