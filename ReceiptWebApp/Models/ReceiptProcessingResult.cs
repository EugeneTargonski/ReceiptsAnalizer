namespace ReceiptWebApp.Models;

public class ReceiptProcessingResult
{
    public bool Success { get; set; }
    public string? ErrorMessage { get; set; }
    public ReceiptProcessingErrorType? ErrorType { get; set; }
    public string? StoreName { get; set; }
    public DateTime? TransactionDateTime { get; set; }

    public static ReceiptProcessingResult SuccessResult()
    {
        return new ReceiptProcessingResult { Success = true };
    }

    public static ReceiptProcessingResult FailureResult(ReceiptProcessingErrorType errorType, string errorMessage)
    {
        return new ReceiptProcessingResult 
        { 
            Success = false, 
            ErrorType = errorType,
            ErrorMessage = errorMessage 
        };
    }

    public static ReceiptProcessingResult DuplicateResult(string storeName, DateTime transactionDateTime)
    {
        return new ReceiptProcessingResult
        {
            Success = false,
            ErrorType = ReceiptProcessingErrorType.Duplicate,
            StoreName = storeName,
            TransactionDateTime = transactionDateTime,
            ErrorMessage = $"This receipt has already been uploaded. Store: {storeName}, Date: {transactionDateTime:MMM dd, yyyy HH:mm}"
        };
    }
}

public enum ReceiptProcessingErrorType
{
    ValidationError,
    Duplicate,
    ExtractionError,
    StorageError,
    DatabaseError,
    UnknownError
}