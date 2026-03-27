using Microsoft.Extensions.Options;
using ReceiptWebApp.Configuration;

namespace ReceiptWebApp.Services.Validation;

public class FileValidator : IFileValidator
{
    private readonly FileUploadOptions _options;
    private readonly ILogger<FileValidator> _logger;

    public FileValidator(IOptions<FileUploadOptions> options, ILogger<FileValidator> logger)
    {
        _options = options.Value;
        _logger = logger;
    }

    public Task<FileValidationResult> ValidateAsync(IFormFile file)
    {
        // Validate file exists
        if (file == null || file.Length == 0)
        {
            _logger.LogWarning("Empty or null file provided");
            return Task.FromResult(FileValidationResult.Failure("File is empty or missing."));
        }

        // Validate file size
        if (file.Length > _options.MaxFileSizeInBytes)
        {
            _logger.LogWarning("File too large: {Size} bytes (max: {MaxSize})", 
                file.Length, _options.MaxFileSizeInBytes);
            return Task.FromResult(FileValidationResult.Failure(
                $"File size exceeds maximum allowed size of {_options.MaxFileSizeInMB}MB."));
        }

        // Validate file extension
        var extension = Path.GetExtension(file.FileName).ToLowerInvariant();
        if (!_options.AllowedExtensions.Contains(extension))
        {
            _logger.LogWarning("Invalid file extension: {Extension}. Allowed: {AllowedExtensions}", 
                extension, string.Join(", ", _options.AllowedExtensions));
            return Task.FromResult(FileValidationResult.Failure(
                $"File type '{extension}' is not allowed. Allowed types: {string.Join(", ", _options.AllowedExtensions)}"));
        }

        return Task.FromResult(FileValidationResult.Success());
    }
}