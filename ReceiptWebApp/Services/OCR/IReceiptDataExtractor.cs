using ReceiptWebApp.Services.OCR.Models;

namespace ReceiptWebApp.Services.OCR;

public interface IReceiptDataExtractor
{
    Task<ExtractedReceiptData> ExtractDataAsync(byte[] imageData, string fileName, CancellationToken cancellationToken = default);
}