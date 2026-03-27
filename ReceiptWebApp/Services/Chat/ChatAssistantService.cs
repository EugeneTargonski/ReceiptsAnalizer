using Microsoft.Extensions.Options;
using OpenAI;
using OpenAI.Chat;
using ReceiptWebApp.Configuration;
using ReceiptWebApp.Data.Repositories;
using ReceiptWebApp.Models;
using ReceiptWebApp.Helpers;
using System.ClientModel;
using System.Text;
using AppChatMessage = ReceiptWebApp.Models.ChatMessage;
using OpenAIChatMessage = OpenAI.Chat.ChatMessage;

namespace ReceiptWebApp.Services.Chat;

public class ChatAssistantService : IChatAssistantService
{
    private readonly IReceiptRepository _receiptRepository;
    private readonly OpenAIOptions _openAIOptions;
    private readonly ChatAssistantOptions _chatOptions;
    private readonly ILogger<ChatAssistantService> _logger;
    private readonly ChatClient _chatClient;

    public ChatAssistantService(
        IReceiptRepository receiptRepository,
        IOptions<OpenAIOptions> openAIOptions,
        IOptions<ChatAssistantOptions> chatOptions,
        ILogger<ChatAssistantService> logger)
    {
        _receiptRepository = receiptRepository;
        _openAIOptions = openAIOptions.Value;
        _chatOptions = chatOptions.Value;
        _logger = logger;

        if (string.IsNullOrEmpty(_openAIOptions.ApiKey) || string.IsNullOrEmpty(_openAIOptions.Endpoint))
        {
            throw new InvalidOperationException(
                "OpenAI configuration is missing. Please configure OpenAI:ApiKey and OpenAI:Endpoint");
        }

        _chatClient = new ChatClient(
            credential: new ApiKeyCredential(_openAIOptions.ApiKey),
            model: _openAIOptions.Model,
            options: new OpenAIClientOptions()
            {
                Endpoint = new Uri(_openAIOptions.Endpoint),
                NetworkTimeout = TimeSpan.FromSeconds(_chatOptions.NetworkTimeoutSeconds)
            });
    }

    public async Task<ChatResponse> GetResponseAsync(
        string userEmail, 
        string userMessage, 
        List<AppChatMessage>? conversationHistory = null, 
        CancellationToken cancellationToken = default)
    {
        try
        {
            _logger.LogInformation("Processing chat request for user: {UserEmail}", userEmail);

            // Get receipt context
            var receiptContext = await BuildReceiptContextAsync(userEmail, cancellationToken);

            // Build messages - explicitly use OpenAI's ChatMessage type
            var messages = new List<OpenAIChatMessage>
            {
                new SystemChatMessage(_chatOptions.SystemPrompt + "\n\n" + receiptContext)
            };

            // Add conversation history
            if (conversationHistory != null && conversationHistory.Any())
            {
                foreach (var msg in conversationHistory.TakeLast(_chatOptions.MaxConversationHistory))
                {
                    if (msg.IsUser)
                    {
                        messages.Add(new UserChatMessage(msg.Content));
                    }
                    else
                    {
                        messages.Add(new AssistantChatMessage(msg.Content));
                    }
                }
            }

            // Add current user message
            messages.Add(new UserChatMessage(userMessage));

            // Configure completion options
            ChatCompletionOptions options = new()
            {
                MaxOutputTokenCount = _chatOptions.MaxTokens,
                Temperature = _chatOptions.Temperature
            };

            // Get response from OpenAI using async API
            _logger.LogInformation("Sending chat request to OpenAI");

            ChatCompletion completion = await _chatClient.CompleteChatAsync(messages, options, cancellationToken);

            string assistantReply = completion.Content[0].Text;

            _logger.LogInformation("Received chat response from OpenAI");

            return new ChatResponse
            {
                Message = assistantReply,
                IsSuccessful = true
            };
        }
        catch (OperationCanceledException)
        {
            _logger.LogWarning("Chat request cancelled by user: {UserEmail}", userEmail);
            return new ChatResponse
            {
                Message = "The request was cancelled. Please try again.",
                IsSuccessful = false,
                ErrorMessage = "Request cancelled"
            };
        }
        catch (ClientResultException ex) when (ex.Status == 429)
        {
            _logger.LogWarning(ex, "Rate limit exceeded for user: {UserEmail}", userEmail);
            return new ChatResponse
            {
                Message = "I'm receiving too many requests right now. Please wait a moment and try again.",
                IsSuccessful = false,
                ErrorMessage = "Rate limit exceeded"
            };
        }
        catch (ClientResultException ex) when (ex.Status >= 500)
        {
            _logger.LogError(ex, "OpenAI service error for user: {UserEmail}", userEmail);
            return new ChatResponse
            {
                Message = "The AI service is temporarily unavailable. Please try again in a moment.",
                IsSuccessful = false,
                ErrorMessage = "Service unavailable"
            };
        }
        catch (TimeoutException ex)
        {
            _logger.LogError(ex, "Timeout processing chat request for user: {UserEmail}", userEmail);
            return new ChatResponse
            {
                Message = "The request took too long. Please try a shorter question.",
                IsSuccessful = false,
                ErrorMessage = "Request timeout"
            };
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error processing chat request for user: {UserEmail}", userEmail);
            return new ChatResponse
            {
                Message = "I'm sorry, I encountered an error processing your request. Please try again.",
                IsSuccessful = false,
                ErrorMessage = ex.Message
            };
        }
    }

    private async Task<string> BuildReceiptContextAsync(string userEmail, CancellationToken cancellationToken)
    {
        var contextStartDate = DateTime.UtcNow.AddMonths(-_chatOptions.ContextMonths);
        var receipts = await _receiptRepository.GetByUserEmailAsync(userEmail, cancellationToken);
        
        var recentReceipts = receipts
            .Where(r => r.TransactionDateTime >= contextStartDate)
            .OrderByDescending(r => r.TransactionDateTime)
            .ToList();

        if (!recentReceipts.Any())
        {
            return "USER CONTEXT:\nNo recent receipts found in the last " + _chatOptions.ContextMonths + " months.";
        }

        var sb = new StringBuilder();
        sb.AppendLine("USER RECEIPT DATA (Last " + _chatOptions.ContextMonths + " months):");
        sb.AppendLine($"Total Receipts: {recentReceipts.Count}");
        
        // Group by currency for summary
        var currencyGroups = recentReceipts.GroupBy(r => r.Currency);
        sb.AppendLine("Total Spending:");
        foreach (var group in currencyGroups)
        {
            var total = group.Sum(r => r.Sum);
            var formatted = CurrencyHelper.Format(total, group.Key);
            sb.AppendLine($"  - {formatted} ({group.Key})");
        }
        
        sb.AppendLine();

        // Category breakdown - group by currency as well
        var categoryTotals = recentReceipts
            .SelectMany(r => r.Products.Select(p => new { p.Category, p.TotalPrice, r.Currency }))
            .GroupBy(x => new { x.Category, x.Currency })
            .Select(g => new
            {
                Category = g.Key.Category,
                Currency = g.Key.Currency,
                Total = g.Sum(x => x.TotalPrice),
                Count = g.Count()
            })
            .OrderByDescending(x => x.Total)
            .ToList();

        sb.AppendLine("SPENDING BY CATEGORY:");
        foreach (var cat in categoryTotals)
        {
            var formatted = CurrencyHelper.Format(cat.Total, cat.Currency);
            sb.AppendLine($"- {cat.Category}: {formatted} ({cat.Count} items)");
        }
        sb.AppendLine();

        // Store breakdown
        var storeTotals = recentReceipts
            .GroupBy(r => new { r.StoreName, r.Currency })
            .Select(g => new
            {
                Store = g.Key.StoreName,
                Currency = g.Key.Currency,
                Total = g.Sum(r => r.Sum),
                Count = g.Count()
            })
            .OrderByDescending(x => x.Total)
            .Take(10)
            .ToList();

        sb.AppendLine("TOP STORES:");
        foreach (var store in storeTotals)
        {
            var formatted = CurrencyHelper.Format(store.Total, store.Currency);
            sb.AppendLine($"- {store.Store}: {formatted} ({store.Count} receipts)");
        }
        sb.AppendLine();

        // Recent transactions with detailed product information
        sb.AppendLine("RECENT RECEIPTS WITH PRODUCTS:");
        foreach (var receipt in recentReceipts.Take(5)) // Show top 5 receipts with products
        {
            var formattedSum = CurrencyHelper.Format(receipt.Sum, receipt.Currency);
            sb.AppendLine($"\n{receipt.TransactionDateTime:MMM dd, yyyy} - {receipt.StoreName} (Total: {formattedSum} {receipt.Currency}):");
            
            if (receipt.Products.Any())
            {
                foreach (var product in receipt.Products.Take(20)) // Limit products per receipt
                {
                    var formattedPrice = CurrencyHelper.Format(product.TotalPrice, receipt.Currency);
                    sb.AppendLine($"  • {product.ProductName} - {product.Category} - {formattedPrice} (Qty: {product.Quantity})");
                }
                
                if (receipt.Products.Count > 20)
                {
                    sb.AppendLine($"  ... and {receipt.Products.Count - 20} more items");
                }
            }
            else
            {
                sb.AppendLine("  (No products listed)");
            }
        }

        // Summary of older receipts if any
        if (recentReceipts.Count > 5)
        {
            sb.AppendLine($"\n... and {recentReceipts.Count - 5} more receipts from earlier dates");
        }

        return sb.ToString();
    }
}