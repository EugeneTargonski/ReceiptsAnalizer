namespace ReceiptWebApp.Data.Entities;

public class Receipt
{
    public string Id { get; set; } = Guid.NewGuid().ToString();
    public string UserEmail { get; set; } = string.Empty;
    public string StoreName { get; set; } = string.Empty;
    public List<ReceiptProduct> Products { get; set; } = new();
    public double Sum { get; set; }
    public string Currency { get; set; } = "USD";
    public DateTime TransactionDateTime { get; set; } = DateTime.UtcNow;
    public DateTime UploadedAt { get; set; } = DateTime.UtcNow;
    public string PartitionKey => UserEmail;
}

public class ReceiptProduct
{
    public string ProductName { get; set; } = string.Empty;
    public string Category { get; set; } = string.Empty;
    public double Price { get; set; }
    public double Quantity { get; set; } = 1;
    public double TotalPrice { get; set; }
}
