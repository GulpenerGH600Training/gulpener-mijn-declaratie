namespace gulpener_mijn_declaratie.Services;

public sealed class ReceiptStorage(IWebHostEnvironment environment) : IReceiptStorage
{
    public const long MaximumFileSize = 10 * 1024 * 1024;
    private static readonly byte[] PngSignature = [137, 80, 78, 71, 13, 10, 26, 10];

    public async Task<string> SaveAsync(IFormFile file, CancellationToken cancellationToken)
    {
        if (file.Length is <= 0 or > MaximumFileSize)
        {
            throw new ArgumentOutOfRangeException(nameof(file), "The receipt must be between 1 byte and 10 MB.");
        }

        var extension = Path.GetExtension(file.FileName).ToLowerInvariant();
        SignatureValidator validSignature = extension switch
        {
            ".pdf" => IsPdfAsync,
            ".jpg" or ".jpeg" => IsJpegAsync,
            ".png" => IsPngAsync,
            _ => throw new ArgumentException("Only PDF, JPEG, and PNG receipts are allowed.", nameof(file))
        };

        if (!await validSignature(file, cancellationToken))
        {
            throw new ArgumentException("The file content does not match its extension.", nameof(file));
        }

        var storedFileName = $"{Guid.NewGuid():N}{extension}";
        var directory = GetReceiptDirectory();
        Directory.CreateDirectory(directory);

        await using var input = file.OpenReadStream();
        await using var output = new FileStream(
            Path.Combine(directory, storedFileName),
            FileMode.CreateNew,
            FileAccess.Write,
            FileShare.None,
            81920,
            FileOptions.Asynchronous | FileOptions.SequentialScan);
        await input.CopyToAsync(output, cancellationToken);
        return storedFileName;
    }

    public Task<(Stream Content, string ContentType, string DownloadName)?> OpenReadAsync(
        string storedFileName,
        CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        if (!Guid.TryParseExact(Path.GetFileNameWithoutExtension(storedFileName), "N", out _))
        {
            return Task.FromResult<(Stream Content, string ContentType, string DownloadName)?>(null);
        }

        var extension = Path.GetExtension(storedFileName).ToLowerInvariant();
        var contentType = extension switch
        {
            ".pdf" => "application/pdf",
            ".jpg" or ".jpeg" => "image/jpeg",
            ".png" => "image/png",
            _ => null
        };
        if (contentType is null)
        {
            return Task.FromResult<(Stream Content, string ContentType, string DownloadName)?>(null);
        }

        var path = Path.Combine(GetReceiptDirectory(), Path.GetFileName(storedFileName));
        if (!File.Exists(path))
        {
            return Task.FromResult<(Stream Content, string ContentType, string DownloadName)?>(null);
        }

        var stream = new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.Read, 81920, FileOptions.Asynchronous);
        return Task.FromResult<(Stream Content, string ContentType, string DownloadName)?>((stream, contentType, $"bonnetje{extension}"));
    }

    private string GetReceiptDirectory() => Path.Combine(environment.ContentRootPath, "App_Data", "receipts");

    private static async Task<bool> IsPdfAsync(IFormFile file, CancellationToken cancellationToken)
    {
        var header = new byte[5];
        await using var stream = file.OpenReadStream();
        return await stream.ReadAsync(header, cancellationToken) == header.Length
            && header.AsSpan().SequenceEqual("%PDF-"u8);
    }

    private static async Task<bool> IsJpegAsync(IFormFile file, CancellationToken cancellationToken)
    {
        var header = new byte[3];
        await using var stream = file.OpenReadStream();
        return await stream.ReadAsync(header, cancellationToken) == header.Length
            && header[0] == 0xFF && header[1] == 0xD8 && header[2] == 0xFF;
    }

    private static async Task<bool> IsPngAsync(IFormFile file, CancellationToken cancellationToken)
    {
        var header = new byte[PngSignature.Length];
        await using var stream = file.OpenReadStream();
        return await stream.ReadAsync(header, cancellationToken) == header.Length
            && header.AsSpan().SequenceEqual(PngSignature);
    }

    private delegate Task<bool> SignatureValidator(IFormFile file, CancellationToken cancellationToken);
}
