using Azure;
using Azure.AI.DocumentIntelligence;
using Microsoft.Extensions.Options;
using ReceiptWebApp.Configuration;
using ReceiptWebApp.Services.Categorization;
using ReceiptWebApp.Services.OCR.Models;

namespace ReceiptWebApp.Services.OCR;

public class DocumentIntelligenceReceiptDataExtractor : IReceiptDataExtractor
{
    private readonly ILogger<DocumentIntelligenceReceiptDataExtractor> _logger;
    private readonly DocumentIntelligenceOptions _options;
    private readonly DocumentIntelligenceClient _client;
    private readonly IProductCategorizer _productCategorizer;

    public DocumentIntelligenceReceiptDataExtractor(
        ILogger<DocumentIntelligenceReceiptDataExtractor> logger,
        IOptions<DocumentIntelligenceOptions> options,
        IProductCategorizer productCategorizer)
    {
        _logger = logger;
        _options = options.Value;
        _productCategorizer = productCategorizer;

        if (string.IsNullOrEmpty(_options.Endpoint) || string.IsNullOrEmpty(_options.ApiKey))
        {
            throw new InvalidOperationException(
                "Document Intelligence configuration is missing. Please configure DocumentIntelligence:Endpoint and DocumentIntelligence:ApiKey");
        }

        AzureKeyCredential credential = new AzureKeyCredential(_options.ApiKey);
        _client = new DocumentIntelligenceClient(new Uri(_options.Endpoint), credential);
    }

    public async Task<ExtractedReceiptData> ExtractDataAsync(
        byte[] imageData,
        string fileName,
        CancellationToken cancellationToken = default)
    {
        try
        {
            _logger.LogInformation("Starting Document Intelligence processing for file: {FileName} using model: {ModelId}",
                fileName, _options.ModelId);

            BinaryData fileBytes = BinaryData.FromBytes(imageData);

            Operation<AnalyzeResult> operation = await _client.AnalyzeDocumentAsync(
                WaitUntil.Completed,
                _options.ModelId,
                fileBytes,
                cancellationToken: cancellationToken);

            AnalyzeResult result = operation.Value;

            if (result.Documents == null || result.Documents.Count == 0)
            {
                _logger.LogWarning("No receipt data found in file: {FileName}", fileName);
                return CreateEmptyReceiptData();
            }

            AnalyzedDocument receipt = result.Documents[0];
            var extractedData = new ExtractedReceiptData
            {
                IsSuccessful = true,
                StoreName = ExtractMerchantName(receipt),
                TransactionDate = ExtractTransactionDate(receipt),
                Products = ExtractProducts(receipt)
            };

            // Categorize products using injected categorizer
            await _productCategorizer.CategorizeProductsAsync(extractedData.Products, cancellationToken);

            LogReceiptTotal(receipt);

            _logger.LogInformation(
                "Successfully extracted data from {FileName}: Store={StoreName}, Products={ProductCount}, Total={Total}",
                fileName, extractedData.StoreName, extractedData.Products.Count, extractedData.TotalAmount);

            return extractedData;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error during Document Intelligence processing for file: {FileName}", fileName);
            throw;
        }
    }

    private ExtractedReceiptData CreateEmptyReceiptData()
    {
        return new ExtractedReceiptData
        {
            IsSuccessful = false,
            StoreName = "Unknown Store",
            Products = new List<ExtractedProduct>(),
            TransactionDate = DateTime.UtcNow
        };
    }

    private string ExtractMerchantName(AnalyzedDocument receipt)
    {
        if (receipt.Fields.TryGetValue("MerchantName", out DocumentField merchantNameField))
        {
            if (merchantNameField.FieldType == DocumentFieldType.String)
            {
                var merchantName = merchantNameField.ValueString ?? "Unknown Store";
                _logger.LogInformation("Merchant Name: '{MerchantName}', with confidence {Confidence}",
                    merchantName, merchantNameField.Confidence);
                return merchantName;
            }
        }

        return "Unknown Store";
    }

    private DateTime ExtractTransactionDate(AnalyzedDocument receipt)
    {
        DateTime resultDate = DateTime.UtcNow;
        bool dateFound = false;

        // First, try to extract the date
        if (receipt.Fields.TryGetValue("TransactionDate", out DocumentField transactionDateField))
        {
            if (transactionDateField.FieldType == DocumentFieldType.Date)
            {
                DateTimeOffset? transactionDate = transactionDateField.ValueDate;
                if (transactionDate.HasValue)
                {
                    resultDate = transactionDate.Value.DateTime;
                    dateFound = true;
                    _logger.LogInformation("Transaction Date: '{TransactionDate}', with confidence {Confidence}",
                        transactionDate, transactionDateField.Confidence);
                }
            }
        }

        // Then, try to extract and combine the time (independently of whether date was found)
        if (receipt.Fields.TryGetValue("TransactionTime", out DocumentField transactionTimeField))
        {
            if (transactionTimeField.FieldType == DocumentFieldType.Time)
            {
                var time = transactionTimeField.ValueTime;
                if (time.HasValue)
                {
                    // If we have a date, add the time components to it
                    // If we don't have a date, use today's date with the time
                    var baseDate = dateFound ? resultDate.Date : DateTime.Today;
                    resultDate = baseDate
                        .AddHours(time.Value.Hours)
                        .AddMinutes(time.Value.Minutes)
                        .AddSeconds(time.Value.Seconds);
                    
                    _logger.LogInformation("Transaction Time: '{TransactionTime}', with confidence {Confidence}",
                        time, transactionTimeField.Confidence);
                }
            }
        }

        if (!dateFound)
        {
            _logger.LogWarning("No transaction date found, using current date/time: {DateTime}", resultDate);
        }

        return resultDate;
    }

    private List<ExtractedProduct> ExtractProducts(AnalyzedDocument receipt)
    {
        var products = new List<ExtractedProduct>();

        if (receipt.Fields.TryGetValue("Items", out DocumentField itemsField))
        {
            if (itemsField.FieldType == DocumentFieldType.List)
            {
                foreach (DocumentField itemField in itemsField.ValueList)
                {
                    if (itemField.FieldType == DocumentFieldType.Dictionary)
                    {
                        var product = ExtractProductFromFields(itemField.ValueDictionary);
                        products.Add(product);
                    }
                }
            }
        }

        // Clean up products: handle negative values and empty names
        products = CleanupExtractedProducts(products);

        return products;
    }

    private List<ExtractedProduct> CleanupExtractedProducts(List<ExtractedProduct> products)
    {
        var cleanedProducts = new List<ExtractedProduct>();

        for (int i = 0; i < products.Count; i++)
        {
            var currentProduct = products[i];

            // Check if current product has a name with zero total price and next product has empty name but has total price
            if (i < products.Count - 1 && 
                !string.IsNullOrWhiteSpace(currentProduct.ProductName) && 
                currentProduct.ProductName != "Unknown Product" &&
                currentProduct.TotalPrice == 0)
            {
                var nextProduct = products[i + 1];
                
                if ((string.IsNullOrWhiteSpace(nextProduct.ProductName) || nextProduct.ProductName == "Unknown Product") &&
                    nextProduct.TotalPrice > 0)
                {
                    // Merge: keep next product's data but use current product's name
                    nextProduct.ProductName = currentProduct.ProductName;
                    
                    _logger.LogInformation(
                        "Merged products at index {Index}: Combined name '{ProductName}' with price data from next item (TotalPrice={TotalPrice})",
                        i, currentProduct.ProductName, nextProduct.TotalPrice);
                    
                    // Skip current product, continue to next iteration which will process the merged product
                    continue;
                }
            }

            // Skip items with empty or whitespace-only product names
            if (string.IsNullOrWhiteSpace(currentProduct.ProductName) || 
                currentProduct.ProductName == "Unknown Product")
            {
                _logger.LogWarning("Skipping product with empty or unknown name at index {Index}", i);
                continue;
            }

            // Handle items with negative total price
            if (currentProduct.TotalPrice < 0)
            {
                if (cleanedProducts.Count > 0)
                {
                    // Add negative sum to the previous product
                    var previousProduct = cleanedProducts[^1];
                    previousProduct.TotalPrice += currentProduct.TotalPrice;
                    
                    _logger.LogInformation(
                        "Applied negative adjustment of {Adjustment} to previous product '{ProductName}'. New total: {NewTotal}",
                        currentProduct.TotalPrice, previousProduct.ProductName, previousProduct.TotalPrice);
                }
                else
                {
                    _logger.LogWarning(
                        "Skipping product with negative total price {TotalPrice} at index {Index} (no previous product to adjust)",
                        currentProduct.TotalPrice, i);
                }
                continue;
            }

            // Skip items with zero total price
            if (currentProduct.TotalPrice == 0)
            {
                _logger.LogWarning(
                    "Skipping product '{ProductName}' with zero total price at index {Index}",
                    currentProduct.ProductName, i);
                continue;
            }

            // Skip items with other negative values (price or quantity)
            if (currentProduct.Price < 0 || currentProduct.Quantity < 0)
            {
                _logger.LogWarning(
                    "Skipping product '{ProductName}' with negative values: Price={Price}, Quantity={Quantity}",
                    currentProduct.ProductName, currentProduct.Price, currentProduct.Quantity);
                continue;
            }

            cleanedProducts.Add(currentProduct);
        }

        _logger.LogInformation(
            "Product cleanup complete: {OriginalCount} items -> {CleanedCount} items",
            products.Count, cleanedProducts.Count);

        return cleanedProducts;
    }

    private ExtractedProduct ExtractProductFromFields(IReadOnlyDictionary<string, DocumentField> itemFields)
    {
        var product = new ExtractedProduct
        {
            ProductName = "Unknown Product",
            Category = "Other",
            Price = 0.0,
            Quantity = 1.0,
            TotalPrice = 0.0
        };

        if (itemFields.TryGetValue("Description", out DocumentField itemDescriptionField))
        {
            if (itemDescriptionField.FieldType == DocumentFieldType.String)
            {
                product.ProductName = itemDescriptionField.ValueString ?? "Unknown Product";
            }
        }

        if (itemFields.TryGetValue("Quantity", out DocumentField quantityField))
        {
            if (quantityField.FieldType == DocumentFieldType.Double)
            {
                product.Quantity = quantityField.ValueDouble ?? 1.0;
            }
        }

        if (itemFields.TryGetValue("Price", out DocumentField priceField))
        {
            if (priceField.FieldType == DocumentFieldType.Currency && priceField.ValueCurrency != null)
            {
                product.Price = priceField.ValueCurrency.Amount;
            }
        }

        if (itemFields.TryGetValue("TotalPrice", out DocumentField itemTotalPriceField))
        {
            // Try to extract from Currency type (most common)
            if (itemTotalPriceField.FieldType == DocumentFieldType.Currency && itemTotalPriceField.ValueCurrency != null)
            {
                product.TotalPrice = itemTotalPriceField.ValueCurrency.Amount;
            }
            // Try Double type
            else if (itemTotalPriceField.FieldType == DocumentFieldType.Double && itemTotalPriceField.ValueDouble.HasValue)
            {
                product.TotalPrice = itemTotalPriceField.ValueDouble.Value;
            }
            // Last resort: try to parse Content string ("40,00" → 40.00)
            //else if (!string.IsNullOrEmpty(itemTotalPriceField.Content))
            //{
            //    var cleanedContent = itemTotalPriceField.Content.Replace(" ", "").Replace(",", ".");
            //    if (double.TryParse(cleanedContent, System.Globalization.NumberStyles.Any, 
            //        System.Globalization.CultureInfo.InvariantCulture, out var parsedValue))
            //    {
            //        product.TotalPrice = parsedValue;
            //    }
            //}
        }
        
        // Handle missing Price: if we have TotalPrice but no Price, calculate Price from TotalPrice
        if (product.Price == 0 && product.TotalPrice > 0 && product.Quantity > 0)
        {
            product.Price = product.TotalPrice / product.Quantity;
        }
        // Handle missing TotalPrice: if we have Price but no TotalPrice, calculate TotalPrice
        else if (product.TotalPrice == 0 && product.Price > 0)
        {
            product.TotalPrice = product.Price * product.Quantity;
        }

        return product;
    }

    private void LogReceiptTotal(AnalyzedDocument receipt)
    {
        if (receipt.Fields.TryGetValue("Total", out DocumentField totalField))
        {
            if (totalField.FieldType == DocumentFieldType.Currency)
            {
                double total = totalField.ValueCurrency?.Amount ?? 0.0;
                _logger.LogInformation("Receipt Total: '{Total}', with confidence '{Confidence}'",
                    total, totalField.Confidence);
            }
        }
    }
}