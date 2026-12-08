namespace gulpener_mijn_declaratie.Services;

public interface IReceiptStorage
{
    Task<string> SaveAsync(IFormFile file, CancellationToken cancellationToken);
    Task<(Stream Content, string ContentType, string DownloadName)?> OpenReadAsync(string storedFileName, CancellationToken cancellationToken);
}
