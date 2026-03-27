using ReceiptWebApp.Helpers;

namespace ReceiptWebApp.Models;

public class ReceiptDto
{
    public string Id { get; set; } = string.Empty;
    public string StoreName { get; set; } = string.Empty;
    public int ProductCount { get; set; }
    public double Sum { get; set; }
    public string Currency { get; set; } = "USD";
    public DateTime TransactionDateTime { get; set; }
    public DateTime UploadedAt { get; set; }
    
    public string FormattedSum => CurrencyHelper.Format(Sum, Currency);
    public string FormattedTransactionDate => TransactionDateTime.ToString("MMM dd, yyyy");
    public string FormattedUploadDate => UploadedAt.ToString("MMM dd, yyyy HH:mm");
}