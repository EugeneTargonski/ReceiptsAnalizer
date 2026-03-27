namespace ReceiptWebApp.Services;

public interface IStoreNameNormalizationService
{
    Task<string> GetNormalizedStoreNameAsync(string storeName, CancellationToken cancellationToken = default);
    Task<Dictionary<string, string>> FindAndNormalizeChainStoresAsync(string userEmail, CancellationToken cancellationToken = default);
    Task<int> RenameChainStoresAsync(string userEmail, Dictionary<string, string> storeNameMappings, CancellationToken cancellationToken = default);
}