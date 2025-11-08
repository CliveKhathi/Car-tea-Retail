
using Microsoft.AspNetCore.Mvc;
using Car_tea_Retail.Services;
using Newtonsoft.Json;


namespace Car_tea_Retail.Controllers
{
    /// <summary>
    /// Controller demonstrating the 4 real Azure Functions called via HTTP
    /// </summary>
    public class FunctionsController : Controller
    {
        private readonly AzureFunctionsClient _functionsClient;
        private readonly CartService _cartService;
        private readonly ILogger<FunctionsController> _logger;

        public FunctionsController(
            AzureFunctionsClient functionsClient,
            CartService cartService,
            ILogger<FunctionsController> logger)
        {
            _functionsClient = functionsClient;
            _cartService = cartService;
            _logger = logger;
        }

        /// <summary>
        /// Demo page showing all 4 functions
        /// </summary>
        public IActionResult Index()
        {
            return View();
        }

        /// <summary>
        /// Enhanced order processing using all 4 Azure Functions
        /// </summary>
        [HttpPost]
        public async Task<IActionResult> ProcessEnhancedOrder(string customerId, string deliveryAddress)
        {
            try
            {
                _logger.LogInformation("Processing enhanced order for customer {customerId} using 4 Azure Functions", customerId);

                // Get cart items
                var cartItems = await _cartService.GetCartAsync(customerId);
                if (!cartItems.Any())
                {
                    return Json(new { success = false, message = "Cart is empty" });
                }

                var orderId = Guid.NewGuid().ToString();
                var total = cartItems.Sum(item => item.Price * item.Quantity);

                // Function 1: Store order information in Azure Tables
                var tableResult = await _functionsClient.StoreOrderAsync(orderId, customerId, total, cartItems);
                if (!tableResult)
                {
                    return Json(new { success = false, message = "Failed to store order in tables" });
                }

                // Function 2: Backup order data to Blob Storage
                var orderData = JsonConvert.SerializeObject(new
                {
                    OrderId = orderId,
                    CustomerId = customerId,
                    Total = total,
                    Items = cartItems,
                    DeliveryAddress = deliveryAddress,
                    OrderDate = DateTime.UtcNow
                });
                var blobResult = await _functionsClient.BackupDataAsync($"order-{orderId}", orderData);

                // Function 3: Send transaction to Queue for processing
                var queueResult = await _functionsClient.SendOrderTransactionAsync(
                    orderId, customerId, total, cartItems.Cast<object>().ToList());

                // Function 4: Generate order report and store in Azure Files
                var reportContent = $@"ORDER REPORT
Order ID: {orderId}
Customer: {customerId}
Total: R{total:F2}
Items: {cartItems.Count}
Date: {DateTime.UtcNow:yyyy-MM-dd HH:mm:ss}

ITEMS:
{string.Join("\n", cartItems.Select(item => $"- {item.ProductName} x{item.Quantity} @ R{item.Price:F2}"))}

Delivery Address: {deliveryAddress}
";
                var filesResult = await _functionsClient.GenerateReportAsync($"order-{orderId}", reportContent, "txt");

                // Store customer activity
                await _functionsClient.StoreCustomerActivityAsync(customerId, "OrderPlaced",
                    $"Order {orderId} placed with enhanced processing using 4 Azure Functions");

                // Send notification
                await _functionsClient.SendNotificationAsync(customerId,
                    $"Your order {orderId} has been placed successfully!", "OrderConfirmation");

                // Clear cart after successful order
                await _cartService.ClearCartAsync(customerId);

                return Json(new
                {
                    success = true,
                    message = "Enhanced order processed successfully using all 4 Azure Functions!",
                    orderId = orderId,
                    results = new
                    {
                        tableStorage = tableResult,
                        blobStorage = blobResult,
                        queueStorage = queueResult,
                        azureFiles = filesResult
                    }
                });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error processing enhanced order for customer {customerId}", customerId);
                return Json(new { success = false, message = "An error occurred while processing the order" });
            }
        }

        /// <summary>
        /// Test Function 1: Table Storage operations
        /// </summary>
        [HttpPost]
        public async Task<IActionResult> TestTableStorage()
        {
            try
            {
                var testOrderId = Guid.NewGuid().ToString();
                var result = await _functionsClient.StoreCustomerActivityAsync("test-customer", "TestActivity", "Testing table storage function");

                return Json(new { success = result, message = result ? "Table storage test successful" : "Table storage test failed" });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error testing table storage function");
                return Json(new { success = false, message = ex.Message });
            }
        }

        /// <summary>
        /// Test Function 2: Blob Storage operations
        /// </summary>
        [HttpPost]
        public async Task<IActionResult> TestBlobStorage()
        {
            try
            {
                var testData = JsonConvert.SerializeObject(new { test = "data", timestamp = DateTime.UtcNow });
                var result = await _functionsClient.BackupDataAsync("test-backup", testData);

                return Json(new { success = result, message = result ? "Blob storage test successful" : "Blob storage test failed" });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error testing blob storage function");
                return Json(new { success = false, message = ex.Message });
            }
        }

        /// <summary>
        /// Test Function 3: Queue Storage operations
        /// </summary>
        [HttpPost]
        public async Task<IActionResult> TestQueueStorage()
        {
            try
            {
                var result = await _functionsClient.SendNotificationAsync("test-customer", "Test notification message", "Test");

                return Json(new { success = result, message = result ? "Queue storage test successful" : "Queue storage test failed" });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error testing queue storage function");
                return Json(new { success = false, message = ex.Message });
            }
        }

        /// <summary>
        /// Test Function 4: Azure Files operations
        /// </summary>
        [HttpPost]
        public async Task<IActionResult> TestAzureFiles()
        {
            try
            {
                var testReport = $"Test Report\nGenerated at: {DateTime.UtcNow}\nThis is a test of the Azure Files function.";
                var result = await _functionsClient.GenerateReportAsync("test-report", testReport, "txt");

                return Json(new { success = result, message = result ? "Azure Files test successful" : "Azure Files test failed" });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error testing Azure Files function");
                return Json(new { success = false, message = ex.Message });
            }
        }

        /// <summary>
        /// Get queue statistics
        /// </summary>
        [HttpGet]
        public async Task<IActionResult> GetQueueStats()
        {
            try
            {
                var stats = new
                {
                    orderTransactions = await _functionsClient.GetQueueStatsAsync("order-transactions"),
                    inventoryUpdates = await _functionsClient.GetQueueStatsAsync("inventory-updates"),
                    notifications = await _functionsClient.GetQueueStatsAsync("order-notifications")
                };

                return Json(new { success = true, data = stats });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error getting queue statistics");
                return Json(new { success = false, message = ex.Message });
            }
        }
    }
}
