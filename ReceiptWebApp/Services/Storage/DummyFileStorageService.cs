namespace ReceiptWebApp.Services.Storage;

public class DummyFileStorageService : IFileStorageService
{
    private readonly ILogger<DummyFileStorageService> _logger;

    public DummyFileStorageService(ILogger<DummyFileStorageService> logger)
    {
        _logger = logger;
    }

    public Task<string> SaveFileAsync(byte[] fileContent, string fileName, string userEmail, CancellationToken cancellationToken = default)
    {
        _logger.LogInformation("DummyFileStorageService: Simulating file save for {FileName} by user {UserEmail}", fileName, userEmail);
        
        // Return a dummy file path
        return Task.FromResult($"dummy://storage/{userEmail}/{fileName}");
    }

    public Task<byte[]?> GetFileAsync(string fileUrl, CancellationToken cancellationToken = default)
    {
        _logger.LogInformation("DummyFileStorageService: Simulating file retrieval for {FileUrl}", fileUrl);
        
        // Return null to indicate file not found
        return Task.FromResult<byte[]?>(null);
    }

    public Task<bool> DeleteFileAsync(string fileUrl, CancellationToken cancellationToken = default)
    {
        _logger.LogInformation("DummyFileStorageService: Simulating file deletion for {FileUrl}", fileUrl);
        
        // Return true to indicate successful deletion
        return Task.FromResult(true);
    }
}