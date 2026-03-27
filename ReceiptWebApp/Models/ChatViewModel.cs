using ReceiptWebApp.Configuration;

namespace ReceiptWebApp.Models;

public class ChatViewModel
{
    public List<ChatMessage> Messages { get; set; } = new();
    public string? CurrentMessage { get; set; }
    public int ContextMonths { get; set; }
}