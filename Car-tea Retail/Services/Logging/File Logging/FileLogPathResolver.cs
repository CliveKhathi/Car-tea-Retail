using Car_tea_Retail.Services.Logging.Core;

namespace Car_tea_Retail.Services.Logging.File_Logging
{
    public class AzureFileLogPathResolver : ILogPathResolver
    {
        private readonly string _basePath;

        public AzureFileLogPathResolver(string basePath)
        {
            _basePath = basePath?.Trim('/') ?? string.Empty;
        }

        public string ResolvePath(string domain)
        {
            var now = DateTime.UtcNow;

            // Example path: logs/Orders/2025/10/2025-10-02.log
            var folder = $"{_basePath}/{domain}/{now:yyyy/MM}";
            var fileName = $"{now:yyyy-MM-dd}.log";

            var fullPath = $"{folder}/{fileName}";

            // Normalize to forward slashes for Azure File Storage compatibility
            return fullPath.Replace('\\', '/');
        }
    }
}
