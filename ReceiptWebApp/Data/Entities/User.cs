namespace ReceiptWebApp.Data.Entities;

public class User
{
    public string Id { get; set; } = Guid.NewGuid().ToString();
    public string UserEmail { get; set; } = string.Empty;
    public bool IsActive { get; set; } = true;
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    public string Discriminator { get; set; } = nameof(User);
    
    // User preferences
    public string DefaultCurrency { get; set; } = "USD";
    
    // Partition key property
    public string PartitionKey => UserEmail;
}