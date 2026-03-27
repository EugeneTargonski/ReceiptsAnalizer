using Microsoft.Extensions.Options;
using OpenAI;
using OpenAI.Chat;
using ReceiptWebApp.Configuration;
using ReceiptWebApp.Data.Repositories;
using System.ClientModel;
using System.Text.Json;

namespace ReceiptWebApp.Services;

public class StoreNameNormalizationService : IStoreNameNormalizationService
{
    private readonly IReceiptRepository _receiptRepository;
    private readonly OpenAIOptions _openAIOptions;
    private readonly ILogger<StoreNameNormalizationService> _logger;

    public StoreNameNormalizationService(
        IReceiptRepository receiptRepository,
        IOptions<OpenAIOptions> openAIOptions,
        ILogger<StoreNameNormalizationService> logger)
    {
        _receiptRepository = receiptRepository;
        _openAIOptions = openAIOptions.Value;
        _logger = logger;
    }

    public async Task<string> GetNormalizedStoreNameAsync(string storeName, CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(storeName))
        {
            return storeName;
        }

        try
        {
            ChatClient client = new(
                credential: new ApiKeyCredential(_openAIOptions.ApiKey),
                model: _openAIOptions.Model,
                options: new OpenAIClientOptions()
                {
                    Endpoint = new Uri(_openAIOptions.Endpoint),
                });

            string prompt = $@"Given the store name ""{storeName}"", return the normalized brand name of the store chain.
For example:
- ""Walmart Supercenter #1234"" -> ""Walmart""
- ""Target Store T-0567"" -> ""Target""
- ""McDonald's #456"" -> ""McDonald's""
- ""7-Eleven Store 12345"" -> ""7-Eleven""

Return ONLY the normalized store chain name, nothing else.";

            ChatCompletionOptions options = new()
            {
                MaxOutputTokenCount = 50,
                Temperature = 0.0f
            };

            ChatCompletion completion = await Task.Run(() => client.CompleteChat(
                [new UserChatMessage(prompt)],
                options), cancellationToken);

            string normalizedName = completion.Content[0].Text.Trim().Trim('"');
            
            _logger.LogInformation("Normalized store name: '{OriginalName}' -> '{NormalizedName}'", storeName, normalizedName);
            
            return normalizedName;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error normalizing store name: {StoreName}", storeName);
            return storeName; // Return original name if normalization fails
        }
    }

    public async Task<Dictionary<string, string>> FindAndNormalizeChainStoresAsync(string userEmail, CancellationToken cancellationToken = default)
    {
        var receipts = await _receiptRepository.GetByUserEmailAsync(userEmail, cancellationToken);
        var uniqueStoreNames = receipts.Select(r => r.StoreName).Distinct().OrderBy(s => s).ToList();

        if (!uniqueStoreNames.Any())
        {
            return new Dictionary<string, string>();
        }

        try
        {
            ChatClient client = new(
                credential: new ApiKeyCredential(_openAIOptions.ApiKey),
                model: _openAIOptions.Model,
                options: new OpenAIClientOptions()
                {
                    Endpoint = new Uri(_openAIOptions.Endpoint),
                });

            string storeList = string.Join(", ", uniqueStoreNames.Select(s => $"\"{s}\""));
            string prompt = $@"Analyze the following list of store names and identify which ones belong to the same chain/brand.
Group them together and provide a normalized name for each chain.

Store names: {storeList}

Return a JSON object where keys are the original store names and values are the normalized chain names.
Only include stores that can be normalized (have variations). If a store name is already normalized or unique, don't include it.

Example output format:
{{
  ""Walmart Supercenter #1234"": ""Walmart"",
  ""Walmart Store 5678"": ""Walmart"",
  ""Target T-0567"": ""Target"",
  ""Target Store #890"": ""Target""
}}";

            ChatCompletionOptions options = new()
            {
                ResponseFormat = ChatResponseFormat.CreateJsonObjectFormat(),
                Temperature = 0.0f
            };

            _logger.LogInformation("Finding chain stores for user: {UserEmail}", userEmail);

            ChatCompletion completion = await Task.Run(() => client.CompleteChat(
                [new UserChatMessage(prompt)],
                options), cancellationToken);

            string jsonResponse = completion.Content[0].Text;
            _logger.LogInformation("Chain store analysis response: {Response}", jsonResponse);

            var mappings = JsonSerializer.Deserialize<Dictionary<string, string>>(jsonResponse) 
                ?? new Dictionary<string, string>();

            _logger.LogInformation("Found {Count} store names to normalize", mappings.Count);

            return mappings;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error finding chain stores for user: {UserEmail}", userEmail);
            return new Dictionary<string, string>();
        }
    }

    public async Task<int> RenameChainStoresAsync(string userEmail, Dictionary<string, string> storeNameMappings, CancellationToken cancellationToken = default)
    {
        if (!storeNameMappings.Any())
        {
            return 0;
        }

        var receipts = await _receiptRepository.GetByUserEmailAsync(userEmail, cancellationToken);
        int updatedCount = 0;

        foreach (var receipt in receipts)
        {
            if (storeNameMappings.TryGetValue(receipt.StoreName, out var normalizedName))
            {
                receipt.StoreName = normalizedName;
                await _receiptRepository.UpdateAsync(receipt, cancellationToken);
                updatedCount++;
                _logger.LogInformation("Updated receipt {ReceiptId}: '{OldName}' -> '{NewName}'", 
                    receipt.Id, storeNameMappings.Keys.First(k => storeNameMappings[k] == normalizedName), normalizedName);
            }
        }

        _logger.LogInformation("Renamed {Count} receipts for user: {UserEmail}", updatedCount, userEmail);

        return updatedCount;
    }
}