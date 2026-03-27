using ReceiptWebApp.Data.Entities;

namespace ReceiptWebApp.Data.Repositories;

public interface IReceiptRepository
{
    Task<Receipt> CreateAsync(Receipt receipt, CancellationToken cancellationToken = default);
    Task<Receipt?> GetByIdAsync(string id, string userEmail, CancellationToken cancellationToken = default);
    Task<IEnumerable<Receipt>> GetByUserEmailAsync(string userEmail, CancellationToken cancellationToken = default);
    Task<Receipt> UpdateAsync(Receipt receipt, CancellationToken cancellationToken = default);
    Task<bool> DeleteAsync(string id, string userEmail, CancellationToken cancellationToken = default);
    Task<IEnumerable<Receipt>> GetAllReceiptsWithCategoriesAsync(string userEmail, CancellationToken cancellationToken = default);
    Task<bool> ExistsAsync(string userEmail, string storeName, DateTime transactionDateTime, CancellationToken cancellationToken = default);
}