using ReceiptWebApp.Helpers;

namespace ReceiptWebApp.Models;

public class ReceiptListViewModel
{
    public List<ReceiptDetailDto> Receipts { get; set; } = new();
    public ReceiptFilterDto Filter { get; set; } = new();
    public List<string> AvailableStores { get; set; } = new();
    public string SortBy { get; set; } = "TransactionDate";
    public bool SortDescending { get; set; } = true;
}

public class ReceiptFilterDto
{
    public string? StoreName { get; set; }
    public DateTime? StartDate { get; set; }
    public DateTime? EndDate { get; set; }
    public double? MinSum { get; set; }
    public double? MaxSum { get; set; }
}

public class ReceiptDetailDto
{
    public string Id { get; set; } = string.Empty;
    public string StoreName { get; set; } = string.Empty;
    public List<ReceiptProductDto> Products { get; set; } = new();
    public double Sum { get; set; }
    public string Currency { get; set; } = "USD";
    public DateTime TransactionDateTime { get; set; }
    public DateTime UploadedAt { get; set; }
    
    public string FormattedSum => CurrencyHelper.Format(Sum, Currency);
    public string FormattedTransactionDate => TransactionDateTime.ToString("MMM dd, yyyy HH:mm");
    public string FormattedUploadDate => UploadedAt.ToString("MMM dd, yyyy HH:mm");
}

public class ReceiptProductDto
{
    public string ProductName { get; set; } = string.Empty;
    public string Category { get; set; } = string.Empty;
    public double Price { get; set; }
    public double Quantity { get; set; }
    public double TotalPrice { get; set; }
}