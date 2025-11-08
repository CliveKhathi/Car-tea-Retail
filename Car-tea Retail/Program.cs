using Azure.Data.Tables;
using Azure.Storage.Blobs;
using Azure.Storage.Files.Shares;
using Azure.Storage.Queues;
using Car_tea_Retail.Services;
using Car_tea_Retail.Services.Logging.AzureFileShare_Logging;
using Car_tea_Retail.Services.Logging.Core;
using Car_tea_Retail.Services.Logging.Domains.Orders;
using Car_tea_Retail.Services.Logging.Domains.Products;
using Car_tea_Retail.Services.Queues;
using DotNetEnv;
using Microsoft.AspNetCore.Cors.Infrastructure;
using System.Globalization;
using System.Reflection.Metadata;

var builder = WebApplication.CreateBuilder(args);

// Add services to the container.
builder.Services.AddControllersWithViews();
builder.Services.AddHttpContextAccessor();


builder.Services.AddSession(options =>
{
    options.IdleTimeout = TimeSpan.FromMinutes(30);
    options.Cookie.HttpOnly = true;
    options.Cookie.IsEssential = true;
});

Env.Load();

// Get Azure Storage connection string securely
string? connectionString = Environment.GetEnvironmentVariable("AzureStorageConnection");
if (string.IsNullOrWhiteSpace(connectionString))
    throw new Exception("AzureStorageConnection environment variable not found.");

Environment.SetEnvironmentVariable("LogBasePath", @"\\cartea.file.core.windows.net\cartealogs");

// Register Azure Storage clients
var blobServiceClient = new BlobServiceClient(connectionString);
var queueServiceClient = new QueueServiceClient(connectionString);
var shareServiceClient = new ShareServiceClient(connectionString);
var tableServiceClient = new TableServiceClient(connectionString);

builder.Services.AddSingleton(blobServiceClient);
builder.Services.AddSingleton(queueServiceClient);
builder.Services.AddSingleton(shareServiceClient);
builder.Services.AddSingleton(tableServiceClient);

// Register your app services
builder.Services.AddSingleton(new ProductService(tableServiceClient));
builder.Services.AddSingleton(new CustomerService(tableServiceClient));
builder.Services.AddSingleton(new CartService(tableServiceClient));
builder.Services.AddSingleton(new AdminService(tableServiceClient));
builder.Services.AddSingleton(new AzureFileService(connectionString));
builder.Services.AddScoped<BlobImageService>();

// Register queue-based services
builder.Services.AddSingleton(new ImageUploadQueueService(connectionString, "image-upload-queue"));
builder.Services.AddSingleton(new OrderProcessingQueueService(connectionString));
builder.Services.AddSingleton(new AdminActivityQueueService(connectionString));

builder.Services.AddSingleton<OrderPlacedQueueService>(provider =>
    new OrderPlacedQueueService(connectionString, "order-placed-queue"));

builder.Services.AddSingleton<StockReminderQueueService>(provider =>
    new StockReminderQueueService(connectionString, "stock-reminder-queue"));

// Register logging services and dependencies

// 1. ILogPathResolver (needs ShareServiceClient and env var)
// Read and validate environment variables
var connStr = Environment.GetEnvironmentVariable("AzureStorageConnection")
    ?? throw new Exception("AzureStorageConnection environment variable is not set.");
var shareName = Environment.GetEnvironmentVariable("AzureFileShareName")
    ?? throw new Exception("AzureFileShareName environment variable is not set.");

// Create a single ShareServiceClient

// Register the path resolver
builder.Services.AddSingleton<ILogPathResolver>(sp =>
    new AzureFileSharePathResolver(shareServiceClient, shareName));

// Register the log writer
builder.Services.AddSingleton<ILogWriter>(sp =>
{
    var resolver = sp.GetRequiredService<ILogPathResolver>();
    return new AzureFileShareLogWriter(shareServiceClient, shareName, resolver);
});

// Register the log reader
builder.Services.AddSingleton<ILogReader>(sp =>
{
    var resolver = sp.GetRequiredService<ILogPathResolver>();
    return new AzureFileShareLogReader(shareServiceClient, shareName, resolver);
});

// 3. Domain-specific log services (now they can get ILogWriter injected)
builder.Services.AddSingleton<OrderLogService>();
builder.Services.AddSingleton<ProductLogService>();

// 4. Other services that depend on logs or Azure clients
builder.Services.AddSingleton<OrderService>();

// Register Azure Functions HTTP client
builder.Services.AddHttpClient<AzureFunctionsClient>();
builder.Services.AddScoped<AzureFunctionsClient>();

// Configure supported cultures
var supportedCultures = new[] { new CultureInfo("en-ZA") };

var app = builder.Build();


// Configure request pipeline
if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Home/Error");
    app.UseHsts();
}

app.UseHttpsRedirection();
app.UseRequestLocalization(new RequestLocalizationOptions
{
    DefaultRequestCulture = new Microsoft.AspNetCore.Localization.RequestCulture("en-ZA"),
    SupportedCultures = supportedCultures,
    SupportedUICultures = supportedCultures
});

app.UseHttpsRedirection();
app.UseStaticFiles();

app.UseRouting();

app.UseSession();

app.UseAuthorization();

app.MapControllerRoute(
    name: "default",
    pattern: "{controller=Home}/{action=Index}/{id?}");

app.Run();
