using CleanBrilliant.Data.Gateways;
using CleanBrilliant.DataSource.Gateways;
using CleanBrilliant.Domain.BoundaryInterface;
using CleanBrilliant.Domain.Control;
using CleanBrilliant.Domain.DomainInterface;
using CleanBrilliant.Domain.Entity;
using CleanBrilliantProject.Data.Ef;
using Microsoft.EntityFrameworkCore;
using Npgsql;
// Enable unmapped enum/composite types globally for Npgsql 8+
NpgsqlConnection.GlobalTypeMapper.EnableUnmappedTypes();
// Register the supplier_category enum with Npgsql's global type mapper as early as possible
NpgsqlConnection.GlobalTypeMapper.MapEnum<SupplierCategory>("clean_brilliant_company.supplier_category");

var builder = WebApplication.CreateBuilder(args);

// Register the supplier_category enum with Npgsql's global type mapper
NpgsqlConnection.GlobalTypeMapper.MapEnum<SupplierCategory>("clean_brilliant_company.supplier_category");

// Add enum mapping for RiskLevel to Npgsql (only in UseNpgsql, not global)
AppContext.SetSwitch("Npgsql.EnableLegacyTimestampBehavior", true); // Optional: for timestamp compatibility
builder.Services.AddDbContext<AppDbContext>(options =>
    options.UseNpgsql(
        builder.Configuration.GetConnectionString("DefaultConnection"),
        npgsqlOptions => npgsqlOptions.MapEnum<RiskLevel>("risk_level")
    ));


builder.Services.AddScoped<CategoryManager>();
builder.Services.AddScoped<ProductManager>();
builder.Services.AddScoped<RestockManager>();
builder.Services.AddScoped<StockManager>();
builder.Services.AddScoped<SupplierManager>();
builder.Services.AddScoped<SupplierScoringManager>();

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

// Register the new PerformanceRecord mapper for the dashboard
builder.Services.AddScoped<IPerformanceRecordMapper, PerformanceRecordMapper>();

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
