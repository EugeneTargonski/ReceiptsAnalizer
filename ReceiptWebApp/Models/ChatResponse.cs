namespace ReceiptWebApp.Models;

public class ChatResponse
{
    public string Message { get; set; } = string.Empty;
    public bool IsSuccessful { get; set; }
    public string? ErrorMessage { get; set; }
}