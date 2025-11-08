using Car_tea_Retail.Services.Logging.Core;

namespace Car_tea_Retail.Services.Logging.File_Logging
{
    public class FileLogWriter : ILogWriter
    {
        private readonly ILogPathResolver _pathResolver;

        public FileLogWriter(string shareName, ILogPathResolver pathResolver)
        {
            _pathResolver = pathResolver;
        }

        public async Task WriteAsync(string domain, string message)
        {
            var filePath = _pathResolver.ResolvePath(domain);

            // Ensure all directories exist
            var directory = Path.GetDirectoryName(filePath);
            if (!Directory.Exists(directory))
            {
                Directory.CreateDirectory(directory);
            }

            var logEntry = $"{DateTime.UtcNow:o} - {message}{Environment.NewLine}";
            await File.AppendAllTextAsync(filePath, logEntry);
        }


    }
}