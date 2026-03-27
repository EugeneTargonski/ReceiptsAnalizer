using ReceiptWebApp.Models;

namespace ReceiptWebApp.Services;

public interface ICategoryReportService
{
    Task<CategoryReportDto> GenerateReportAsync(string userEmail, DateTime? startDate = null, DateTime? endDate = null, CancellationToken cancellationToken = default);
}