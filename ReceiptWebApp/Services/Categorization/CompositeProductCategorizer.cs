using ReceiptWebApp.Services.OCR.Models;

namespace ReceiptWebApp.Services.Categorization;

public class CompositeProductCategorizer : IProductCategorizer
{
    private readonly ILogger<CompositeProductCategorizer> _logger;
    private readonly OpenAIProductCategorizer _openAICategorizer;
    private readonly KeywordProductCategorizer _keywordCategorizer;

    public CompositeProductCategorizer(
        ILogger<CompositeProductCategorizer> logger,
        OpenAIProductCategorizer openAICategorizer,
        KeywordProductCategorizer keywordCategorizer)
    {
        _logger = logger;
        _openAICategorizer = openAICategorizer;
        _keywordCategorizer = keywordCategorizer;
    }

    public async Task CategorizeProductsAsync(IEnumerable<ExtractedProduct> products, CancellationToken cancellationToken = default)
    {
        try
        {
            await _openAICategorizer.CategorizeProductsAsync(products, cancellationToken);
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "OpenAI categorization failed, falling back to keyword-based categorization");
            await _keywordCategorizer.CategorizeProductsAsync(products, cancellationToken);
        }
    }
}