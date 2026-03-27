using Microsoft.Extensions.Options;
using ReceiptWebApp.Configuration;

namespace ReceiptWebApp.Services.OCR;

public interface IReceiptDataExtractorFactory
{
    IReceiptDataExtractor GetExtractor();
    ExtractorType GetCurrentExtractorType();
    void SetExtractorType(ExtractorType extractorType);
}

public class ReceiptDataExtractorFactory : IReceiptDataExtractorFactory
{
    private readonly IServiceScopeFactory _scopeFactory;
    private readonly ILogger<ReceiptDataExtractorFactory> _logger;
    private ExtractorType _currentExtractorType;
    private readonly object _lock = new();

    public ReceiptDataExtractorFactory(
        IServiceScopeFactory scopeFactory,
        IOptions<OcrOptions> ocrOptions,
        ILogger<ReceiptDataExtractorFactory> logger)
    {
        _scopeFactory = scopeFactory;
        _logger = logger;
        _currentExtractorType = ocrOptions.Value.ActiveExtractor;
        
        _logger.LogInformation("ReceiptDataExtractorFactory initialized with {ExtractorType}", _currentExtractorType);
    }

    public IReceiptDataExtractor GetExtractor()
    {
        ExtractorType currentType;
        lock (_lock)
        {
            currentType = _currentExtractorType;
        }

        var scope = _scopeFactory.CreateScope();
        var serviceProvider = scope.ServiceProvider;

        return currentType switch
        {
            ExtractorType.OpenAI => serviceProvider.GetRequiredService<OpenAIReceiptDataExtractor>(),
            ExtractorType.DocumentIntelligence => serviceProvider.GetRequiredService<DocumentIntelligenceReceiptDataExtractor>(),
            _ => throw new InvalidOperationException($"Unknown extractor type: {currentType}")
        };
    }

    public ExtractorType GetCurrentExtractorType()
    {
        lock (_lock)
        {
            return _currentExtractorType;
        }
    }

    public void SetExtractorType(ExtractorType extractorType)
    {
        lock (_lock)
        {
            _logger.LogInformation("Switching extractor from {CurrentType} to {NewType}", 
                _currentExtractorType, extractorType);
            _currentExtractorType = extractorType;
        }
    }
}