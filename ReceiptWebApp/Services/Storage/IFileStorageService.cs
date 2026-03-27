namespace ReceiptWebApp.Services.Storage;

public interface IFileStorageService
{
    Task<string> SaveFileAsync(byte[] fileContent, string fileName, string userEmail, CancellationToken cancellationToken = default);
    Task<byte[]?> GetFileAsync(string fileUrl, CancellationToken cancellationToken = default);
    Task<bool> DeleteFileAsync(string fileUrl, CancellationToken cancellationToken = default);
}