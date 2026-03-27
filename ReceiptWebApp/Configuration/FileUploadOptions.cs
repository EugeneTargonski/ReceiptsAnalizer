namespace ReceiptWebApp.Configuration;

public class FileUploadOptions
{
    public const string SectionName = "FileUpload";

    public int MaxFileSizeInMB { get; set; } = 10;
    public string[] AllowedExtensions { get; set; } = { ".jpg", ".jpeg", ".png", ".pdf" };

    public long MaxFileSizeInBytes => MaxFileSizeInMB * 1024 * 1024;
}