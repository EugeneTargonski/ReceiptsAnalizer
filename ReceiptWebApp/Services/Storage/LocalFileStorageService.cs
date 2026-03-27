namespace ReceiptWebApp.Services.Storage;

public class LocalFileStorageService : IFileStorageService
{
    private readonly ILogger<LocalFileStorageService> _logger;
    private readonly string _storagePath;

    public LocalFileStorageService(ILogger<LocalFileStorageService> logger, IWebHostEnvironment environment)
    {
        _logger = logger;
        _storagePath = Path.Combine(environment.ContentRootPath, "uploads");
        
        // Ensure directory exists
        if (!Directory.Exists(_storagePath))
        {
            Directory.CreateDirectory(_storagePath);
        }
    }

    public async Task<string> SaveFileAsync(byte[] fileContent, string fileName, string userEmail, CancellationToken cancellationToken = default)
    {
        try
        {
            var userFolder = Path.Combine(_storagePath, SanitizeEmail(userEmail));
            if (!Directory.Exists(userFolder))
            {
                Directory.CreateDirectory(userFolder);
            }

            var uniqueFileName = $"{Guid.NewGuid()}_{fileName}";
            var filePath = Path.Combine(userFolder, uniqueFileName);

            await File.WriteAllBytesAsync(filePath, fileContent, cancellationToken);
            
            _logger.LogInformation("Saved file to {FilePath}", filePath);
            
            return filePath;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error saving file {FileName} for user {UserEmail}", fileName, userEmail);
            throw;
        }
    }

    public async Task<byte[]?> GetFileAsync(string fileUrl, CancellationToken cancellationToken = default)
    {
        try
        {
            if (!File.Exists(fileUrl))
            {
                return null;
            }

            return await File.ReadAllBytesAsync(fileUrl, cancellationToken);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error reading file {FileUrl}", fileUrl);
            throw;
        }
    }

    public Task<bool> DeleteFileAsync(string fileUrl, CancellationToken cancellationToken = default)
    {
        try
        {
            if (File.Exists(fileUrl))
            {
                File.Delete(fileUrl);
                _logger.LogInformation("Deleted file {FileUrl}", fileUrl);
                return Task.FromResult(true);
            }

            return Task.FromResult(false);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error deleting file {FileUrl}", fileUrl);
            throw;
        }
    }

    private static string SanitizeEmail(string email)
    {
        return email.Replace("@", "_at_").Replace(".", "_");
    }
}