namespace ReceiptWebApp.Services.Validation;

public interface IFileValidator
{
    Task<FileValidationResult> ValidateAsync(IFormFile file);
}

public class FileValidationResult
{
    public bool IsValid { get; init; }
    public string? ErrorMessage { get; init; }
    
    public static FileValidationResult Success() => new() { IsValid = true };
    
    public static FileValidationResult Failure(string errorMessage) => 
        new() { IsValid = false, ErrorMessage = errorMessage };
}