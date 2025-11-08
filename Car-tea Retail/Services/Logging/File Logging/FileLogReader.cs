using Car_tea_Retail.Services.Logging.Core;
using Azure.Storage.Files.Shares;

namespace Car_tea_Retail.Services.Logging.File_Logging
{
    public class AzureFileLogReader : ILogReader
    {
        private readonly string _connectionString;
        private readonly string _shareName;
        private readonly ILogPathResolver _pathResolver;

        public AzureFileLogReader(string connectionString, string shareName, ILogPathResolver pathResolver)
        {
            _connectionString = connectionString;
            _shareName = shareName;
            _pathResolver = pathResolver;
        }

        public async Task<IEnumerable<string>> ReadLinesAsync(string domain)
        {
            var filePath = _pathResolver.ResolvePath(domain);
            var normalizedPath = filePath.Replace('\\', '/').TrimStart('/');

            var fileClient = new ShareFileClient(_connectionString, _shareName, normalizedPath);

            if (!await fileClient.ExistsAsync())
                return Array.Empty<string>();

            var downloadResponse = await fileClient.DownloadAsync();

            var lines = new List<string>();
            using (var streamReader = new StreamReader(downloadResponse.Value.Content))
            {
                string? line;
                while ((line = await streamReader.ReadLineAsync()) != null)
                {
                    lines.Add(line);
                }
            }

            return lines;
        }
    }
}
