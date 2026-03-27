using Microsoft.Extensions.Options;
using ReceiptWebApp.Configuration;
using ReceiptWebApp.Data.Repositories;
using ReceiptWebApp.Models;

namespace ReceiptWebApp.Services;

public class CategoryReportService : ICategoryReportService
{
    private readonly IReceiptRepository _receiptRepository;
    private readonly ILogger<CategoryReportService> _logger;
    private readonly ReportOptions _reportOptions;

    public CategoryReportService(
        IReceiptRepository receiptRepository,
        ILogger<CategoryReportService> logger,
        IOptions<ReportOptions> reportOptions)
    {
        _receiptRepository = receiptRepository;
        _logger = logger;
        _reportOptions = reportOptions.Value;
    }

    public async Task<CategoryReportDto> GenerateReportAsync(string userEmail, DateTime? startDate = null, DateTime? endDate = null, CancellationToken cancellationToken = default)
    {
        try
        {
            // Set default date range using configured period if not provided
            var reportStartDate = startDate ?? DateTime.UtcNow.AddDays(-_reportOptions.DefaultPeriodDays);
            var reportEndDate = endDate ?? DateTime.UtcNow;

            _logger.LogInformation("Generating category report for user: {Email}, Period: {StartDate} to {EndDate}", 
                userEmail, reportStartDate, reportEndDate);

            // Get all receipts with products
            var receipts = await _receiptRepository.GetAllReceiptsWithCategoriesAsync(userEmail, cancellationToken);
            
            // Filter by date range
            var receiptList = receipts
                .Where(r => r.TransactionDateTime >= reportStartDate && r.TransactionDateTime <= reportEndDate)
                .ToList();

            if (!receiptList.Any())
            {
                _logger.LogInformation("No receipts found for user: {Email} in period {StartDate} to {EndDate}", 
                    userEmail, reportStartDate, reportEndDate);
                return new CategoryReportDto 
                { 
                    UserEmail = userEmail,
                    StartDate = reportStartDate,
                    EndDate = reportEndDate
                };
            }

            // Flatten all products from all receipts
            var allProducts = receiptList
                .SelectMany(r => r.Products.Select(p => new
                {
                    Receipt = r,
                    Product = p
                }))
                .ToList();

            // Group by category and calculate summaries
            var categorySummaries = allProducts
                .GroupBy(x => x.Product.Category)
                .Select(g => new CategorySummary
                {
                    Category = g.Key,
                    TotalAmount = g.Sum(x => x.Product.TotalPrice),
                    ReceiptCount = g.Select(x => x.Receipt.Id).Distinct().Count(),
                    Products = g.Select(x => new ProductDetail
                    {
                        ProductName = x.Product.ProductName,
                        Price = x.Product.Price,
                        Quantity = x.Product.Quantity,
                        TotalPrice = x.Product.TotalPrice,
                        StoreName = x.Receipt.StoreName,
                        TransactionDate = x.Receipt.TransactionDateTime
                    }).ToList()
                })
                .OrderByDescending(c => c.TotalAmount)
                .ToList();

            // Calculate total amount
            var totalAmount = categorySummaries.Sum(c => c.TotalAmount);

            // Calculate percentages
            foreach (var summary in categorySummaries)
            {
                summary.Percentage = totalAmount > 0 
                    ? (summary.TotalAmount / totalAmount) * 100 
                    : 0;
            }

            var report = new CategoryReportDto
            {
                UserEmail = userEmail,
                CategorySummaries = categorySummaries,
                TotalAmount = totalAmount,
                TotalReceipts = receiptList.Count,
                EarliestTransaction = receiptList.Any() ? receiptList.Min(r => r.TransactionDateTime) : null,
                LatestTransaction = receiptList.Any() ? receiptList.Max(r => r.TransactionDateTime) : null,
                StartDate = reportStartDate,
                EndDate = reportEndDate
            };

            _logger.LogInformation(
                "Generated category report for {Email}: {CategoryCount} categories, {TotalReceipts} receipts, Total: ${Total}",
                userEmail, categorySummaries.Count, receiptList.Count, totalAmount);

            return report;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error generating category report for user: {Email}", userEmail);
            throw;
        }
    }
}