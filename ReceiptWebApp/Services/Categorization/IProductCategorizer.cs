namespace ReceiptWebApp.Services.Categorization;

using ReceiptWebApp.Services.OCR.Models;

public interface IProductCategorizer
{
    Task CategorizeProductsAsync(IEnumerable<ExtractedProduct> products, CancellationToken cancellationToken = default);
}