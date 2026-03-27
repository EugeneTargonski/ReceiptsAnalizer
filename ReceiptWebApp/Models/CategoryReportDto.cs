namespace ReceiptWebApp.Models;

public class CategoryReportDto
{
    public string UserEmail { get; set; } = string.Empty;
    public List<CategorySummary> CategorySummaries { get; set; } = new();
    public double TotalAmount { get; set; }
    public int TotalReceipts { get; set; }
    public DateTime? EarliestTransaction { get; set; }
    public DateTime? LatestTransaction { get; set; }
    public DateTime StartDate { get; set; } = DateTime.UtcNow.AddDays(-30);
    public DateTime EndDate { get; set; } = DateTime.UtcNow;
}

public class CategorySummary
{
    public string Category { get; set; } = string.Empty;
    public double TotalAmount { get; set; }
    public int ReceiptCount { get; set; }
    public double Percentage { get; set; }
    public List<ProductDetail> Products { get; set; } = new();
}

public class ProductDetail
{
    public string ProductName { get; set; } = string.Empty;
    public double Price { get; set; }
    public double Quantity { get; set; }
    public double TotalPrice { get; set; }
    public string StoreName { get; set; } = string.Empty;
    public DateTime TransactionDate { get; set; }
}