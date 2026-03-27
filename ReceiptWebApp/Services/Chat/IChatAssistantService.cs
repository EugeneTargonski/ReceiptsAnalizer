using ReceiptWebApp.Models;
using AppChatMessage = ReceiptWebApp.Models.ChatMessage;

namespace ReceiptWebApp.Services.Chat;

public interface IChatAssistantService
{
    Task<ChatResponse> GetResponseAsync(string userEmail, string userMessage, List<AppChatMessage>? conversationHistory = null, CancellationToken cancellationToken = default);
}