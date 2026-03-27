using Microsoft.EntityFrameworkCore;
using ReceiptWebApp.Data.Entities;

namespace ReceiptWebApp.Data.Repositories;

public class ReceiptRepository : IReceiptRepository
{
    private readonly ReceiptDbContext _context;
    private readonly ILogger<ReceiptRepository> _logger;

    public ReceiptRepository(ReceiptDbContext context, ILogger<ReceiptRepository> logger)
    {
        _context = context;
        _logger = logger;
    }

    public async Task<Receipt> CreateAsync(Receipt receipt, CancellationToken cancellationToken = default)
    {
        try
        {
            _context.Receipts.Add(receipt);
            await _context.SaveChangesAsync(cancellationToken);
            
            _logger.LogInformation("Created receipt {ReceiptId} for user {UserEmail}", 
                receipt.Id, receipt.UserEmail);
            
            return receipt;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error creating receipt for user {UserEmail}", receipt.UserEmail);
            throw;
        }
    }

    public async Task<Receipt?> GetByIdAsync(string id, string userEmail, CancellationToken cancellationToken = default)
    {
        try
        {
            return await _context.Receipts
                .WithPartitionKey(userEmail)
                .FirstOrDefaultAsync(r => r.Id == id, cancellationToken);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error retrieving receipt {ReceiptId} for user {UserEmail}", 
                id, userEmail);
            throw;
        }
    }

    public async Task<IEnumerable<Receipt>> GetByUserEmailAsync(string userEmail, CancellationToken cancellationToken = default)
    {
        try
        {
            return await _context.Receipts
                .WithPartitionKey(userEmail)
                .OrderByDescending(r => r.UploadedAt)
                .ToListAsync(cancellationToken);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error retrieving receipts for user {UserEmail}", userEmail);
            throw;
        }
    }

    public async Task<IEnumerable<Receipt>> GetAllReceiptsWithCategoriesAsync(string userEmail, CancellationToken cancellationToken = default)
    {
        try
        {
            // Get receipts that have products (which contain category information)
            return await _context.Receipts
                .WithPartitionKey(userEmail)
                .Where(r => r.Products.Any())
                .ToListAsync(cancellationToken);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error retrieving receipts with products for user {UserEmail}", userEmail);
            throw;
        }
    }

    public async Task<Receipt> UpdateAsync(Receipt receipt, CancellationToken cancellationToken = default)
    {
        try
        {
            _context.Receipts.Update(receipt);
            await _context.SaveChangesAsync(cancellationToken);
            
            _logger.LogInformation("Updated receipt {ReceiptId} for user {UserEmail}", 
                receipt.Id, receipt.UserEmail);
            
            return receipt;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error updating receipt {ReceiptId}", receipt.Id);
            throw;
        }
    }

    public async Task<bool> DeleteAsync(string id, string userEmail, CancellationToken cancellationToken = default)
    {
        try
        {
            var receipt = await GetByIdAsync(id, userEmail, cancellationToken);
            if (receipt == null)
            {
                return false;
            }

            _context.Receipts.Remove(receipt);
            await _context.SaveChangesAsync(cancellationToken);
            
            _logger.LogInformation("Deleted receipt {ReceiptId} for user {UserEmail}", 
                id, userEmail);
            
            return true;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error deleting receipt {ReceiptId}", id);
            throw;
        }
    }

    public async Task<bool> ExistsAsync(string userEmail, string storeName, DateTime transactionDateTime, CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(userEmail) || string.IsNullOrWhiteSpace(storeName))
        {
            return false;
        }

        try
        {
            _logger.LogInformation(
                "Checking for duplicate receipt: User={UserEmail}, Store={StoreName}, DateTime={DateTime}",
                userEmail, storeName, transactionDateTime);

            // Use FirstOrDefaultAsync instead of AnyAsync to avoid EXISTS query issues
            var duplicate = await _context.Receipts
                .WithPartitionKey(userEmail)
                .Where(r => r.StoreName == storeName && r.TransactionDateTime == transactionDateTime)
                .FirstOrDefaultAsync(cancellationToken);

            var exists = duplicate != null;

            if (exists)
            {
                _logger.LogInformation(
                    "Duplicate receipt found for user {UserEmail}: Store={StoreName}, DateTime={DateTime}, ReceiptId={ReceiptId}",
                    userEmail, storeName, transactionDateTime, duplicate!.Id);
            }
            else
            {
                _logger.LogInformation(
                    "No duplicate receipt found for user {UserEmail}: Store={StoreName}, DateTime={DateTime}",
                    userEmail, storeName, transactionDateTime);
            }

            return exists;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error checking for duplicate receipt for user {UserEmail}", userEmail);
            throw;
        }
    }
}