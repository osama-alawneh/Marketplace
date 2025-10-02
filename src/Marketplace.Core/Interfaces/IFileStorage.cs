namespace Marketplace.Core.Interfaces;

public interface IFileStorage
{
    Task<string> UploadFileAsync(Stream fileStream, string fileName, string contentType);
    Task<bool> DeleteFileAsync(string fileUrl);
    Task<Stream> GetFileAsync(string fileUrl);
}

public class FileUploadResult
{
    public bool Success { get; set; }
    public string FileUrl { get; set; } = string.Empty;
    public string ErrorMessage { get; set; } = string.Empty;
}