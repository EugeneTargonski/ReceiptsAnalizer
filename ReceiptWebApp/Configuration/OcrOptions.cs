namespace ReceiptWebApp.Configuration;

public class OcrOptions
{
    public const string SectionName = "Ocr";
    
    public ExtractorType ActiveExtractor { get; set; } = ExtractorType.OpenAI;
}

public enum ExtractorType
{
    OpenAI,
    DocumentIntelligence
}