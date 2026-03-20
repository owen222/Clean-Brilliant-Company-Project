using CleanBrilliant.Data.Gateways;
using CleanBrilliant.Data.Mappers;
using CleanBrilliant.DataSource.Gateways;
using CleanBrilliant.Domain.BoundaryInterface;
using CleanBrilliant.Domain.Control;
using CleanBrilliant.Domain.DomainInterface;
using CleanBrilliant.Domain.Entity;
using CleanBrilliant.Infrastructure;
using CleanBrilliantProject.Data.Ef;
using Microsoft.EntityFrameworkCore;
using Npgsql;

var builder = WebApplication.CreateBuilder(args);
var connectionString = DbConnectionStringFactory.Create(builder.Configuration);

var dataSourceBuilder = new NpgsqlDataSourceBuilder(connectionString);
dataSourceBuilder.MapEnum<MovementCategory>("clean_brilliant_company.movement_category");
var dataSource = dataSourceBuilder.Build();

builder.Services.AddSingleton(dataSource);
builder.Services.AddDbContext<AppDbContext>(options => options.UseNpgsql(dataSource));


builder.Services.AddScoped<CategoryManager>();
builder.Services.AddScoped<ProductManager>();
builder.Services.AddScoped<RestockManager>();
builder.Services.AddScoped<StockManager>();
builder.Services.AddScoped<SupplierManager>();

builder.Services.AddScoped<ICategoryGateway, CategoryGateway>();
builder.Services.AddScoped<IProductGateway, ProductGateway>();
builder.Services.AddScoped<IRestockGateway, RestockGateway>();
builder.Services.AddScoped<IInboundStockGateway, InboundStockGateway>();
builder.Services.AddScoped<IStockMapper, StockMapper>();
builder.Services.AddScoped<ISupplierGateway, SupplierGateway>();
builder.Services.AddScoped<ISupplierQuery, SupplierManager>();
builder.Services.AddScoped<ISupplierProductGateway, SupplierProductGateway>();
builder.Services.AddScoped<ISupplierProductQuery, SupplierProductManager>();
builder.Services.AddScoped<SupplierProductManager>();

builder.Services.AddScoped<LeadTimeAnalyticsManager>();
builder.Services.AddScoped<ILeadTimeAnalyticsService>(sp => sp.GetRequiredService<LeadTimeAnalyticsManager>());
builder.Services.AddScoped<ReplenishmentForecastManager>();
builder.Services.AddScoped<IForecastMapper, ForecastMapper>();
builder.Services.AddScoped<ILeadTimeSnapshotMapper, LeadTimeSnapshotMapper>();
builder.Services.AddScoped<IInventoryMovementSnapshotMapper, InventoryMovementSnapshotMapper>();
builder.Services.AddScoped<IInventoryMovementMetrics, MovementMetricsCalculator>();
builder.Services.AddScoped<IMovementSnapshotService, MovementSnapshotService>();
builder.Services.AddScoped<IMovementRankingService, MovementRankingManager>();
builder.Services.AddScoped<IInventoryMovementAnalysisService, InventoryMovementAnalysisService>();

// Add services to the container.
builder.Services.AddControllersWithViews();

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
    name: "default",
    pattern: "{controller=Home}/{action=Index}/{id?}")
    .WithStaticAssets();


app.Run();
