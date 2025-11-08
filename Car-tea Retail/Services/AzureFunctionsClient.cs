using Newtonsoft.Json;
using System.Text;
using Car_tea_Retail.Models;

namespace Car_tea_Retail.Services
{
    /// <summary>
    /// HTTP client service to call the real Azure Functions
    /// Replaces the old service classes with HTTP calls to deployed Azure Functions
    /// </summary>
    public class AzureFunctionsClient
    {
        private readonly HttpClient _httpClient;
        private readonly ILogger<AzureFunctionsClient> _logger;
        private readonly string _baseUrl;

        public AzureFunctionsClient(HttpClient httpClient, IConfiguration configuration, ILogger<AzureFunctionsClient> logger)
        {
            _httpClient = httpClient;
            _logger = logger;
            _baseUrl = configuration["AzureFunctions:BaseUrl"] ?? "http://localhost:7071/api";

            // Set default timeout
            _httpClient.Timeout = TimeSpan.FromMinutes(5);
        }

        #region Table Storage Functions

        /// <summary>
        /// Store order information using Azure Function
        /// </summary>
        public async Task<bool> StoreOrderAsync(string orderId, string customerId, decimal total, List<CartItem> items)
        {
            try
            {
                var request = new
                {
                    OrderId = orderId,
                    CustomerId = customerId,
                    Total = total,
                    Items = items.Select(item => new
                    {
                        RowKey = item.RowKey,
                        ProductName = item.ProductName,
                        Quantity = item.Quantity,
                        Price = item.Price
                    }).ToList()
                };

                var response = await PostAsync<bool>("/table/store-order", request);
                return response.Success && response.Data;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error calling StoreOrder Azure Function");
                return false;
            }
        }

        /// <summary>
        /// Store customer activity using Azure Function
        /// </summary>
        public async Task<bool> StoreCustomerActivityAsync(string customerId, string activity, string details)
        {
            try
            {
                var request = new
                {
                    CustomerId = customerId,
                    Activity = activity,
                    Details = details
                };

                var response = await PostAsync<bool>("/table/store-activity", request);
                return response.Success && response.Data;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error calling StoreCustomerActivity Azure Function");
                return false;
            }
        }

        /// <summary>
        /// Get order information using Azure Function
        /// </summary>
        public async Task<object?> GetOrderAsync(string orderId)
        {
            try
            {
                var request = new { OrderId = orderId };
                var response = await PostAsync<object>("/table/get-order", request);
                return response.Success ? response.Data : null;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error calling GetOrder Azure Function");
                return null;
            }
        }

        /// <summary>
        /// Update order status using Azure Function
        /// </summary>
        public async Task<bool> UpdateOrderStatusAsync(string orderId, string status)
        {
            try
            {
                var request = new
                {
                    OrderId = orderId,
                    Status = status
                };

                var response = await PostAsync<bool>("/table/update-status", request);
                return response.Success && response.Data;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error calling UpdateOrderStatus Azure Function");
                return false;
            }
        }

        #endregion

        #region Blob Storage Functions

        /// <summary>
        /// Backup data using Azure Function
        /// </summary>
        public async Task<bool> BackupDataAsync(string backupName, string jsonData)
        {
            try
            {
                var request = new
                {
                    BackupName = backupName,
                    JsonData = jsonData
                };

                var response = await PostAsync<string>("/blob/backup-data", request);
                return response.Success;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error calling BackupData Azure Function");
                return false;
            }
        }

        /// <summary>
        /// Generate SAS URL using Azure Function
        /// </summary>
        public async Task<string?> GenerateSasUrlAsync(string containerName, string blobName, int expiryHours = 1)
        {
            try
            {
                var request = new
                {
                    ContainerName = containerName,
                    BlobName = blobName,
                    ExpiryHours = expiryHours
                };

                var response = await PostAsync<string>("/blob/generate-sas", request);
                return response.Success ? response.Data : null;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error calling GenerateSasUrl Azure Function");
                return null;
            }
        }

        /// <summary>
        /// Delete blob using Azure Function
        /// </summary>
        public async Task<bool> DeleteBlobAsync(string containerName, string blobName)
        {
            try
            {
                var request = new
                {
                    ContainerName = containerName,
                    BlobName = blobName
                };

                var response = await PostAsync<bool>("/blob/delete", request);
                return response.Success && response.Data;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error calling DeleteBlob Azure Function");
                return false;
            }
        }

        #endregion

        #region Queue Storage Functions

        /// <summary>
        /// Send order transaction using Azure Function
        /// </summary>
        public async Task<bool> SendOrderTransactionAsync(string orderId, string customerId, decimal total, List<object> items)
        {
            try
            {
                var request = new
                {
                    OrderId = orderId,
                    CustomerId = customerId,
                    Total = total,
                    Items = items
                };

                var response = await PostAsync<bool>("/queue/send-transaction", request);
                return response.Success && response.Data;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error calling SendOrderTransaction Azure Function");
                return false;
            }
        }

        /// <summary>
        /// Send inventory update using Azure Function
        /// </summary>
        public async Task<bool> SendInventoryUpdateAsync(string productId, int quantityChange, string reason)
        {
            try
            {
                var request = new
                {
                    ProductId = productId,
                    QuantityChange = quantityChange,
                    Reason = reason
                };

                var response = await PostAsync<bool>("/queue/send-inventory", request);
                return response.Success && response.Data;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error calling SendInventoryUpdate Azure Function");
                return false;
            }
        }

        /// <summary>
        /// Send notification using Azure Function
        /// </summary>
        public async Task<bool> SendNotificationAsync(string customerId, string message, string type = "Info")
        {
            try
            {
                var request = new
                {
                    CustomerId = customerId,
                    Message = message,
                    Type = type
                };

                var response = await PostAsync<bool>("/queue/send-notification", request);
                return response.Success && response.Data;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error calling SendNotification Azure Function");
                return false;
            }
        }

        /// <summary>
        /// Get queue statistics using Azure Function
        /// </summary>
        public async Task<object?> GetQueueStatsAsync(string queueName)
        {
            try
            {
                var request = new { QueueName = queueName };
                var response = await PostAsync<object>("/queue/get-stats", request);
                return response.Success ? response.Data : null;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error calling GetQueueStats Azure Function");
                return null;
            }
        }

        #endregion

        #region Azure Files Functions

        /// <summary>
        /// Archive log file using Azure Function
        /// </summary>
        public async Task<bool> ArchiveLogFileAsync(string logContent, string fileName)
        {
            try
            {
                var request = new
                {
                    LogContent = logContent,
                    FileName = fileName
                };

                var response = await PostAsync<bool>("/files/archive-log", request);
                return response.Success && response.Data;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error calling ArchiveLogFile Azure Function");
                return false;
            }
        }

        /// <summary>
        /// Generate report using Azure Function
        /// </summary>
        public async Task<bool> GenerateReportAsync(string reportName, string reportContent, string reportType = "json")
        {
            try
            {
                var request = new
                {
                    ReportName = reportName,
                    ReportContent = reportContent,
                    ReportType = reportType
                };

                var response = await PostAsync<string>("/files/generate-report", request);
                return response.Success;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error calling GenerateReport Azure Function");
                return false;
            }
        }

        /// <summary>
        /// Backup configuration using Azure Function
        /// </summary>
        public async Task<bool> BackupConfigurationAsync(string configName, string configContent)
        {
            try
            {
                var request = new
                {
                    ConfigName = configName,
                    ConfigContent = configContent
                };

                var response = await PostAsync<string>("/files/backup-config", request);
                return response.Success;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error calling BackupConfiguration Azure Function");
                return false;
            }
        }

        /// <summary>
        /// List files using Azure Function
        /// </summary>
        public async Task<List<object>> ListFilesAsync(string shareName, string directoryPath = "")
        {
            try
            {
                var request = new
                {
                    ShareName = shareName,
                    DirectoryPath = directoryPath
                };

                var response = await PostAsync<List<object>>("/files/list", request);
                return response.Success && response.Data != null ? response.Data : new List<object>();
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error calling ListFiles Azure Function");
                return new List<object>();
            }
        }

        #endregion

        #region Helper Methods

        private async Task<FunctionResponse<T>> PostAsync<T>(string endpoint, object data)
        {
            try
            {
                var json = JsonConvert.SerializeObject(data);
                var content = new StringContent(json, Encoding.UTF8, "application/json");

                var response = await _httpClient.PostAsync($"{_baseUrl}{endpoint}", content);
                var responseContent = await response.Content.ReadAsStringAsync();

                if (response.IsSuccessStatusCode)
                {
                    var result = JsonConvert.DeserializeObject<FunctionResponse<T>>(responseContent);
                    return result ?? new FunctionResponse<T> { Success = false, Message = "Invalid response format" };
                }
                else
                {
                    _logger.LogError("Azure Function call failed. Status: {statusCode}, Response: {response}",
                        response.StatusCode, responseContent);
                    return new FunctionResponse<T>
                    {
                        Success = false,
                        Message = $"HTTP {response.StatusCode}: {responseContent}"
                    };
                }
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error calling Azure Function endpoint: {endpoint}", endpoint);
                return new FunctionResponse<T> { Success = false, Error = ex.Message };
            }
        }

        #endregion
    }

    /// <summary>
    /// Response model for Azure Function calls
    /// </summary>
    public class FunctionResponse<T>
    {
        public bool Success { get; set; }
        public string? Message { get; set; }
        public T? Data { get; set; }
        public string? Error { get; set; }
    }
}