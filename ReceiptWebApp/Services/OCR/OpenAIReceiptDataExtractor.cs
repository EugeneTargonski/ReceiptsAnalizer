using Microsoft.Extensions.Options;
using OpenAI;
using OpenAI.Chat;
using ReceiptWebApp.Configuration;
using ReceiptWebApp.Services.OCR.Models;
using System.ClientModel;
using System.Text.Json;

namespace ReceiptWebApp.Services.OCR;

public class OpenAIReceiptDataExtractor : IReceiptDataExtractor
{
    private readonly ILogger<OpenAIReceiptDataExtractor> _logger;
    private readonly OpenAIOptions _openAIOptions;

    public OpenAIReceiptDataExtractor(
        ILogger<OpenAIReceiptDataExtractor> logger,
        IOptions<OpenAIOptions> openAIOptions)
    {
        _logger = logger;
        _openAIOptions = openAIOptions.Value;
    }

    public async Task<ExtractedReceiptData> ExtractDataAsync(byte[] imageData, string fileName, CancellationToken cancellationToken = default)
    {
        try
        {
            _logger.LogInformation("Starting OCR processing for file: {FileName}", fileName);

            // Validate OpenAI configuration
            if (string.IsNullOrEmpty(_openAIOptions.ApiKey) || string.IsNullOrEmpty(_openAIOptions.Endpoint))
            {
                _logger.LogError("OpenAI configuration is missing. ApiKey and Endpoint are required.");
                throw new InvalidOperationException("OpenAI configuration is missing. Please configure OpenAI:ApiKey and OpenAI:Endpoint in appsettings.json");
            }

            // Create OpenAI client
            ChatClient client = new(
                credential: new ApiKeyCredential(_openAIOptions.ApiKey),
                model: _openAIOptions.Model,
                options: new OpenAIClientOptions()
                {
                    Endpoint = new Uri(_openAIOptions.Endpoint),
                });

            // Determine MIME type based on file extension
            string extension = Path.GetExtension(fileName).ToLowerInvariant();
            string mimeType = extension switch
            {
                ".pdf" => "application/pdf",
                ".jpg" or ".jpeg" => "image/jpeg",
                ".png" => "image/png",
                ".gif" => "image/gif",
                ".webp" => "image/webp",
                ".heic" => "image/heic",
                ".bmp" => "image/bmp",
                _ => "image/jpeg" // Default fallback
            };

            // Convert image to base64
            string base64File = Convert.ToBase64String(imageData);

            // Create appropriate content part based on file type
#pragma warning disable OPENAI001 // Type is for evaluation purposes only and is subject to change or removal in future updates.
            ChatMessageContentPart filePart = extension == ".pdf"
                ? ChatMessageContentPart.CreateFilePart(BinaryData.FromBytes(imageData), mimeType, fileName)
                : ChatMessageContentPart.CreateImagePart(new Uri($"data:{mimeType};base64,{base64File}"));
#pragma warning restore OPENAI001 // Type is for evaluation purposes only and is subject to change or removal in future updates.

            // Configure chat completion options
            ChatCompletionOptions options = new()
            {
                ResponseFormat = ChatResponseFormat.CreateJsonObjectFormat()
            };

            // Send request to OpenAI
            _logger.LogInformation("Sending OCR request to OpenAI for file: {FileName}", fileName);

            ChatCompletion completion = await Task.Run(() => client.CompleteChat(
                [
                    new UserChatMessage(
                        ChatMessageContentPart.CreateTextPart(_openAIOptions.ReceiptAnalysisPrompt),
                        filePart
                    ),
                ],
                options), cancellationToken);

            // Parse JSON response
            string jsonResponse = completion.Content[0].Text;
            _logger.LogInformation("Received OCR response: {Response}", jsonResponse);

            using JsonDocument jsonDocument = JsonDocument.Parse(jsonResponse);
            var root = jsonDocument.RootElement;

            // Extract data from JSON
            var extractedData = new ExtractedReceiptData
            {
                StoreName = root.TryGetProperty("StoreName", out var storeNameElement)
                    ? storeNameElement.GetString() ?? "Unknown Store"
                    : "Unknown Store",

                Products = root.TryGetProperty("Products", out var productsElement)
                    ? productsElement.EnumerateArray()
                        .Select(prod => new ExtractedProduct
                        {
                            ProductName = prod.TryGetProperty("ProductName", out var prodName)
                                ? prodName.GetString() ?? "Unknown Product"
                                : "Unknown Product",
                            Category = prod.TryGetProperty("Category", out var cat)
                                ? cat.GetString() ?? "Other"
                                : "Other",
                            Price = prod.TryGetProperty("Price", out var price)
                                ? price.GetDouble()
                                : 0.0,
                            Quantity = prod.TryGetProperty("Quantity", out var qty)
                                ? qty.GetDouble()
                                : 1.0,
                            TotalPrice = prod.TryGetProperty("TotalPrice", out var total)
                                ? total.GetDouble()
                                : 0.0
                        })
                        .ToList()
                    : new List<ExtractedProduct>(),

                TransactionDate = root.TryGetProperty("DateTime", out var dateTimeElement)
                    ? DateTime.TryParse(dateTimeElement.GetString(), out var parsedDate)
                        ? parsedDate
                        : DateTime.UtcNow
                    : DateTime.UtcNow,

                IsSuccessful = true
            };

            _logger.LogInformation(
                "Successfully extracted data from {FileName}: Store={StoreName}, Products={ProductCount}, Total={Total}",
                fileName, extractedData.StoreName, extractedData.Products.Count, extractedData.TotalAmount);

            return extractedData;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error during OCR processing for file: {FileName}", fileName);
            throw;
        }
    }
}