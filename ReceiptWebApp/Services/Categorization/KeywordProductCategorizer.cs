using Microsoft.Extensions.Logging;
using ReceiptWebApp.Resources;
using ReceiptWebApp.Services.OCR.Models;

namespace ReceiptWebApp.Services.Categorization;

public class KeywordProductCategorizer : IProductCategorizer
{
    private readonly ILogger<KeywordProductCategorizer> _logger;
    private readonly Dictionary<string, string[]> _categoryKeywords;

    public KeywordProductCategorizer(ILogger<KeywordProductCategorizer> logger)
    {
        _logger = logger;
        _categoryKeywords = LoadKeywordsFromResources();
    }

    public Task CategorizeProductsAsync(IEnumerable<ExtractedProduct> products, CancellationToken cancellationToken = default)
    {
        var productList = products.ToList();
        if (!productList.Any())
        {
            return Task.CompletedTask;
        }

        _logger.LogInformation("Categorizing {Count} products using keyword-based categorization", productList.Count);

        foreach (var product in productList)
        {
            product.Category = CategorizeProduct(product.ProductName);
        }

        _logger.LogDebug("Successfully categorized {Count} products using keywords", productList.Count);
        return Task.CompletedTask;
    }

    private Dictionary<string, string[]> LoadKeywordsFromResources()
    {
        return new Dictionary<string, string[]>
        {
            ["DairyProducts"] = ParseKeywords(ProductKeywords.DairyProducts),
            ["BakeryProducts"] = ParseKeywords(ProductKeywords.BakeryProducts),
            ["MeatProducts"] = ParseKeywords(ProductKeywords.MeatProducts),
            ["FruitsAndVegetables"] = ParseKeywords(ProductKeywords.FruitsAndVegetables),
            ["OtherFood"] = ParseKeywords(ProductKeywords.OtherFood),
            ["Beverages"] = ParseKeywords(ProductKeywords.Beverages),
            ["SnacksAndSweets"] = ParseKeywords(ProductKeywords.SnacksAndSweets),
            ["HouseholdChemicals"] = ParseKeywords(ProductKeywords.HouseholdChemicals),
            ["PersonalCare"] = ParseKeywords(ProductKeywords.PersonalCare)
        };
    }

    private static string[] ParseKeywords(string commaSeparatedKeywords)
    {
        return commaSeparatedKeywords
            .Split(',', StringSplitOptions.RemoveEmptyEntries)
            .Select(k => k.Trim().ToLowerInvariant())
            .ToArray();
    }

    private string CategorizeProduct(string productName)
    {
        var name = productName.ToLowerInvariant();

        if (ContainsAnyKeyword(name, "DairyProducts") ||
            ContainsAnyKeyword(name, "BakeryProducts") ||
            ContainsAnyKeyword(name, "MeatProducts") ||
            ContainsAnyKeyword(name, "FruitsAndVegetables") ||
            ContainsAnyKeyword(name, "OtherFood"))
            return "Food";

        if (ContainsAnyKeyword(name, "Beverages"))
            return "Beverages";

        if (ContainsAnyKeyword(name, "SnacksAndSweets"))
            return "Snacks and Sweets";

        if (ContainsAnyKeyword(name, "HouseholdChemicals"))
            return "Household Chemicals";

        if (ContainsAnyKeyword(name, "PersonalCare"))
            return "Personal Care and Beauty";

        return "Other";
    }

    private bool ContainsAnyKeyword(string productName, string categoryKey)
    {
        if (!_categoryKeywords.TryGetValue(categoryKey, out var keywords))
        {
            return false;
        }

        return keywords.Any(keyword => productName.Contains(keyword, StringComparison.OrdinalIgnoreCase));
    }
}