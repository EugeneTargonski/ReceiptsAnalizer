using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Options;
using ReceiptWebApp.Configuration;
using ReceiptWebApp.Models;
using ReceiptWebApp.Services.Chat;
using AppChatMessage = ReceiptWebApp.Models.ChatMessage;

namespace ReceiptWebApp.Controllers;

[Authorize(Policy = "AuthorizedUser")]
public class ChatController : BaseController
{
    private readonly IChatAssistantService _chatService;
    private readonly ChatAssistantOptions _chatOptions;
    private readonly ILogger<ChatController> _logger;

    public ChatController(
        IChatAssistantService chatService,
        IOptions<ChatAssistantOptions> chatOptions,
        ILogger<ChatController> logger)
    {
        _chatService = chatService;
        _chatOptions = chatOptions.Value;
        _logger = logger;
    }

    public IActionResult Index()
    {
        var viewModel = new ChatViewModel
        {
            ContextMonths = _chatOptions.ContextMonths
        };

        return View(viewModel);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> SendMessage([FromBody] ChatRequest request, CancellationToken cancellationToken)
    {
        var userEmail = GetUserEmail();

        if (string.IsNullOrEmpty(userEmail))
        {
            return Json(new { success = false, message = "Unable to retrieve your email address." });
        }

        if (string.IsNullOrWhiteSpace(request.Message))
        {
            return Json(new { success = false, message = "Message cannot be empty." });
        }

        try
        {
            _logger.LogInformation("Processing chat message for user: {UserEmail}, MessageLength: {Length}", 
                userEmail, request.Message.Length);

            var response = await _chatService.GetResponseAsync(
                userEmail, 
                request.Message, 
                request.ConversationHistory,
                cancellationToken);

            _logger.LogInformation("Chat response completed successfully for user: {UserEmail}, Success: {Success}", 
                userEmail, response.IsSuccessful);

            return Json(new
            {
                success = response.IsSuccessful,
                message = response.Message,
                timestamp = DateTime.UtcNow
            });
        }
        catch (OperationCanceledException)
        {
            _logger.LogWarning("Chat request cancelled for user: {UserEmail}", userEmail);
            return Json(new
            {
                success = false,
                message = "Request was cancelled. Please try again."
            });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error processing chat message for user: {UserEmail}", userEmail);
            return Json(new
            {
                success = false,
                message = "An error occurred while processing your request. Please try again."
            });
        }
    }
}

public class ChatRequest
{
    public string Message { get; set; } = string.Empty;
    public List<AppChatMessage>? ConversationHistory { get; set; }
}