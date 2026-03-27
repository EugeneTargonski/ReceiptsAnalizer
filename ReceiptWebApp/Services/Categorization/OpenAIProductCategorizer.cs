using Microsoft.Extensions.Options;
using OpenAI;
using OpenAI.Chat;
using ReceiptWebApp.Configuration;
using ReceiptWebApp.Services.OCR.Models;
using System.ClientModel;
using System.Text.Json;

namespace ReceiptWebApp.Services.Categorization;

public class OpenAIProductCategorizer : IProductCategorizer
{
    private readonly ILogger<OpenAIProductCategorizer> _logger;
    private readonly OpenAIOptions _options;
    private readonly ChatClient _chatClient;

    public OpenAIProductCategorizer(
        ILogger<OpenAIProductCategorizer> logger,
        IOptions<OpenAIOptions> options)
    {
        _logger = logger;
        _options = options.Value;

        if (string.IsNullOrEmpty(_options.ApiKey) || string.IsNullOrEmpty(_options.Endpoint))
        {
            throw new InvalidOperationException(
                "OpenAI configuration is missing. Please configure OpenAI:ApiKey and OpenAI:Endpoint");
        }

        _chatClient = new ChatClient(
            credential: new ApiKeyCredential(_options.ApiKey),
            model: _options.Model,
            options: new OpenAIClientOptions()
            {
                Endpoint = new Uri(_options.Endpoint),
            });
    }

    public async Task CategorizeProductsAsync(IEnumerable<ExtractedProduct> products, CancellationToken cancellationToken = default)
    {
        var productList = products.ToList();
        if (!productList.Any())
        {
            return;
        }

        try
        {
            _logger.LogInformation("Categorizing {Count} products using OpenAI", productList.Count);

            var productNames = productList.Select(p => p.ProductName).ToList();
            var prompt = BuildCategorizationPrompt(productNames);

            ChatCompletionOptions options = new()
            {
                ResponseFormat = ChatResponseFormat.CreateJsonObjectFormat()
            };

            ChatCompletion completion = await Task.Run(() => _chatClient.CompleteChat(
                [
                    new UserChatMessage(prompt)
                ],
                options), cancellationToken);

            string jsonResponse = completion.Content[0].Text;
            _logger.LogDebug("OpenAI categorization response: {Response}", jsonResponse);

            var categories = ParseCategorizationResponse(jsonResponse);
            ApplyCategoriesToProducts(productList, categories);

            _logger.LogInformation("Successfully categorized {Count} products using OpenAI", productList.Count);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error categorizing products with OpenAI");
            throw;
        }
    }

    private string BuildCategorizationPrompt(List<string> productNames)
    {
        return $@"Classify each of the following products into one of these categories:
Food, Beverages, Snacks and Sweets, Toys, Household Chemicals, Personal Care and Beauty, Health and Wellness,
Clothing, Accessories, Home Electronics, Kitchen Electronics, Tools, Furniture, Bedding, Home Decor, Kitchenware,
Stationery and Office Supplies, Pet Supplies, Automotive, Sports and Outdoor, Books Magazines and Media,
Gardening Supplies, Other.

Products:
{string.Join("\n", productNames.Select((name, index) => $"{index + 1}. {name}"))}

Respond with a JSON array of category names in the same order as the products. Example:
[""Food"", ""Beverages"", ""Snacks and Sweets""]";
    }

    private List<string> ParseCategorizationResponse(string jsonResponse)
    {
        using JsonDocument doc = JsonDocument.Parse(jsonResponse);
        var root = doc.RootElement;

        if (root.TryGetProperty("categories", out var categoriesElement) &&
            categoriesElement.ValueKind == JsonValueKind.Array)
        {
            return categoriesElement.EnumerateArray()
                .Select(c => c.GetString() ?? "Other")
                .ToList();
        }
        else if (root.ValueKind == JsonValueKind.Array)
        {
            return root.EnumerateArray()
                .Select(c => c.GetString() ?? "Other")
                .ToList();
        }

        return new List<string>();
    }

    private void ApplyCategoriesToProducts(List<ExtractedProduct> products, List<string> categories)
    {
        for (int i = 0; i < Math.Min(products.Count, categories.Count); i++)
        {
            products[i].Category = categories[i];
        }
    }
}