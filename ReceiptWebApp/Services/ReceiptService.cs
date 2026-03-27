using Microsoft.Extensions.Options;
using ReceiptWebApp.Configuration;
using ReceiptWebApp.Data.Entities;
using ReceiptWebApp.Data.Repositories;
using ReceiptWebApp.Models;
using ReceiptWebApp.Services.OCR;
using ReceiptWebApp.Services.Storage;
using ReceiptWebApp.Services.Validation;

namespace ReceiptWebApp.Services;

public class ReceiptService : IReceiptService
{
    private readonly IFileValidator _fileValidator;
    private readonly IFileStorageService _fileStorageService;
    private readonly IReceiptDataExtractorFactory _extractorFactory;
    private readonly IReceiptRepository _receiptRepository;
    private readonly IUserRepository _userRepository;
    private readonly ILogger<ReceiptService> _logger;

    public ReceiptService(
        IFileValidator fileValidator,
        IFileStorageService fileStorageService,
        IReceiptDataExtractorFactory extractorFactory,
        IReceiptRepository receiptRepository,
        IUserRepository userRepository,
        ILogger<ReceiptService> logger)
    {
        _fileValidator = fileValidator;
        _fileStorageService = fileStorageService;
        _extractorFactory = extractorFactory;
        _receiptRepository = receiptRepository;
        _userRepository = userRepository;
        _logger = logger;
    }

    public async Task<ReceiptProcessingResult> ProcessReceiptAsync(IFormFile file, string userEmail)
    {
        try
        {
            _logger.LogInformation("Starting receipt processing for file: {FileName} by user: {UserEmail}",
                file.FileName, userEmail);

            // Step 1: Validate the file
            var validationResult = await _fileValidator.ValidateAsync(file);
            if (!validationResult.IsValid)
            {
                _logger.LogWarning("File validation failed: {Error}", validationResult.ErrorMessage);

                return ReceiptProcessingResult.FailureResult(
                    ReceiptProcessingErrorType.ValidationError,
                    validationResult.ErrorMessage ?? "File validation failed.");
            }

            // Step 2: Read file data
            byte[] fileData;
            using (var memoryStream = new MemoryStream())
            {
                await file.CopyToAsync(memoryStream);
                fileData = memoryStream.ToArray();
            }

            _logger.LogInformation("File data read successfully, size: {Size} bytes", fileData.Length);

            // Step 3: Extract receipt data using OCR (via factory)
            var extractor = _extractorFactory.GetExtractor();
            var extractorType = _extractorFactory.GetCurrentExtractorType();
            
            _logger.LogInformation("Using {ExtractorType} for OCR processing", extractorType);
            
            var extractedData = await extractor.ExtractDataAsync(fileData, file.FileName);

            if (!extractedData.IsSuccessful)
            {
                _logger.LogWarning("OCR extraction failed for file: {FileName}", file.FileName);
                return ReceiptProcessingResult.FailureResult(
                    ReceiptProcessingErrorType.ExtractionError,
                    "Failed to extract receipt data. Please ensure the image is clear and try again.");
            }

            // Ensure we have a valid transaction date
            var transactionDate = extractedData.TransactionDate ?? DateTime.UtcNow;

            // Step 4: Check for duplicate receipt
            var isDuplicate = await _receiptRepository.ExistsAsync(
                userEmail, 
                extractedData.StoreName, 
                transactionDate);

            if (isDuplicate)
            {
                _logger.LogWarning("Duplicate receipt detected: Store={StoreName}, Date={Date}", 
                    extractedData.StoreName, transactionDate);
                return ReceiptProcessingResult.DuplicateResult(
                    extractedData.StoreName, 
                    transactionDate);
            }

            // Step 5: Get user's default currency
            var user = await _userRepository.GetByEmailAsync(userEmail);
            var currency = user?.DefaultCurrency ?? "USD";

            // Step 6: Store the file
            var filePath = await _fileStorageService.SaveFileAsync(fileData, file.FileName, userEmail);
            _logger.LogInformation("File stored successfully at: {FilePath}", filePath);

            // Step 7: Save receipt to database
            var receipt = new Receipt
            {
                UserEmail = userEmail,
                StoreName = extractedData.StoreName,
                TransactionDateTime = transactionDate,
                Sum = extractedData.TotalAmount,
                Currency = currency,
                UploadedAt = DateTime.UtcNow,
                Products = extractedData.Products.Select(p => new ReceiptProduct
                {
                    ProductName = p.ProductName,
                    Category = p.Category,
                    Price = p.Price,
                    Quantity = p.Quantity,
                    TotalPrice = p.TotalPrice
                }).ToList()
            };

            await _receiptRepository.CreateAsync(receipt);
            _logger.LogInformation("Receipt saved successfully with ID: {ReceiptId}, Currency: {Currency}", 
                receipt.Id, receipt.Currency);

            return ReceiptProcessingResult.SuccessResult();
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error processing receipt for file: {FileName}", file.FileName);
            return ReceiptProcessingResult.FailureResult(
                ReceiptProcessingErrorType.UnknownError,
                "An unexpected error occurred while processing the receipt. Please try again.");
        }
    }
}