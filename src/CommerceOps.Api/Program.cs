using CommerceOps.Application.Abstractions;
using CommerceOps.Application.Common;
using CommerceOps.Application.Imports;
using CommerceOps.Application.Procurement;
using CommerceOps.Application.Products;
using CommerceOps.Contracts.Requests;
using CommerceOps.Infrastructure.Dapper;
using CommerceOps.Infrastructure.Messaging;
using CommerceOps.Infrastructure.Redis;
using CommerceOps.Infrastructure.Sql;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddSingleton<IDateTimeProvider, SystemDateTimeProvider>();
builder.Services.AddScoped<ProductCatalogService>();
builder.Services.AddScoped<ProductImportService>();
builder.Services.AddScoped<ProcurementService>();

builder.Services.AddSingleton<ISqlConnectionFactory>(_ =>
    new SqlConnectionFactory(
        builder.Configuration.GetConnectionString("CommerceOpsSql") ?? string.Empty));
builder.Services.AddScoped<IProductRepository, ProductRepository>();
builder.Services.AddScoped<IImportRunRepository, ImportRunRepository>();
builder.Services.AddScoped<IProcurementRepository, ProcurementRepository>();
builder.Services.AddSingleton<IProductSearchIndex, InMemoryProductSearchIndex>();
builder.Services.AddSingleton<IProgressNotifier, NoopProgressNotifier>();

var app = builder.Build();

app.MapGet("/", () => Results.Redirect("/healthz"));

app.MapGet("/healthz", () => Results.Ok(new
{
    service = "commerceops-api",
    status = "ok",
    utcNow = DateTimeOffset.UtcNow
}));

var products = app.MapGroup("/api/products");

products.MapGet("/", async (
    ProductCatalogService productCatalog,
    int pageSize,
    string? continuationToken,
    CancellationToken cancellationToken) =>
{
    var result = await productCatalog.ListAsync(pageSize == 0 ? 50 : pageSize, continuationToken, cancellationToken);
    return Results.Ok(result);
});

products.MapGet("/{id:long}", async (
    long id,
    ProductCatalogService productCatalog,
    CancellationToken cancellationToken) =>
{
    var result = await productCatalog.GetByIdAsync(id, cancellationToken);
    return result is null ? Results.NotFound() : Results.Ok(result);
});

var imports = app.MapGroup("/api/imports");

imports.MapPost("/supplier-products", async (
    SupplierProductImportRequest request,
    ProductImportService importService,
    CancellationToken cancellationToken) =>
{
    try
    {
        var response = await importService.AcceptSupplierImportAsync(request, cancellationToken);
        return Results.Accepted($"/api/imports/{response.ImportId}/status", response);
    }
    catch (ArgumentException ex)
    {
        return Results.BadRequest(new { error = ex.Message });
    }
});

imports.MapGet("/{importId:guid}/status", async (
    Guid importId,
    IImportRunRepository importRuns,
    CancellationToken cancellationToken) =>
{
    var result = await importRuns.GetStatusAsync(importId, cancellationToken);
    return result is null ? Results.NotFound() : Results.Ok(result);
});

var procurement = app.MapGroup("/api/procurement");

procurement.MapPost("/run-forecast", async (
    RunProcurementForecastRequest request,
    ProcurementService procurementService,
    CancellationToken cancellationToken) =>
{
    var response = await procurementService.RequestForecastAsync(request, cancellationToken);
    return Results.Accepted($"/api/procurement/recommendations?forecastRunId={response.ForecastRunId}", response);
});

procurement.MapGet("/recommendations", async (
    ProcurementService procurementService,
    int pageSize,
    CancellationToken cancellationToken) =>
{
    var result = await procurementService.ListRecommendationsAsync(pageSize == 0 ? 50 : pageSize, cancellationToken);
    return Results.Ok(result);
});

app.Run();
