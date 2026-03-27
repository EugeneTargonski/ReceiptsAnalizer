namespace ReceiptWebApp.Services.OCR.Models;

public class ExtractedReceiptData
{
    public string StoreName { get; set; } = "Unknown Store";
    public List<ExtractedProduct> Products { get; set; } = new();
    public DateTime? TransactionDate { get; set; }
    public bool IsSuccessful { get; set; }
    public string? ErrorMessage { get; set; }

    // Computed property
    public double TotalAmount => Products.Sum(p => p.TotalPrice);
}

public class ExtractedProduct
{
    public string ProductName { get; set; } = string.Empty;
    public string Category { get; set; } = string.Empty;
    public double Price { get; set; }
    public double Quantity { get; set; } = 1;
    public double TotalPrice { get; set; }
}