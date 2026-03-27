using ReceiptWebApp.Models;

namespace ReceiptWebApp.Services;

public interface IReceiptService
{
    Task<ReceiptProcessingResult> ProcessReceiptAsync(IFormFile file, string userEmail);
}