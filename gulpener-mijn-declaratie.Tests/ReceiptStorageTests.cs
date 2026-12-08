using gulpener_mijn_declaratie.Services;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.FileProviders;

namespace gulpener_mijn_declaratie.Tests;

public sealed class ReceiptStorageTests
{
    [Fact]
    public async Task SaveAsync_stores_valid_pdf_outside_the_public_web_root()
    {
        var root = Path.Combine(Path.GetTempPath(), $"receipt-test-{Guid.NewGuid():N}");
        Directory.CreateDirectory(root);

        try
        {
            var environment = new TestWebHostEnvironment(root);
            var storage = new ReceiptStorage(environment);
            var bytes = "%PDF-1.7\nreceipt"u8.ToArray();
            var file = CreateFile("claim.pdf", bytes);

            var storedName = await storage.SaveAsync(file, CancellationToken.None);

            Assert.NotEqual(file.FileName, storedName);
            Assert.EndsWith(".pdf", storedName, StringComparison.Ordinal);
            Assert.True(File.Exists(Path.Combine(root, "App_Data", "receipts", storedName)));
            Assert.False(File.Exists(Path.Combine(root, "wwwroot", storedName)));

            var saved = await storage.OpenReadAsync(storedName, CancellationToken.None);
            Assert.NotNull(saved);
            await using var savedStream = saved.Value.Content;
            using var contents = new MemoryStream();
            await savedStream.CopyToAsync(contents);
            Assert.Equal(bytes, contents.ToArray());
            Assert.Equal("application/pdf", saved.Value.ContentType);
        }
        finally
        {
            Directory.Delete(root, recursive: true);
        }
    }

    [Fact]
    public async Task SaveAsync_rejects_an_unsupported_extension()
    {
        var storage = new ReceiptStorage(new TestWebHostEnvironment(Path.GetTempPath()));
        var file = CreateFile("claim.txt", "not a receipt"u8.ToArray());

        await Assert.ThrowsAsync<ArgumentException>(() => storage.SaveAsync(file, CancellationToken.None));
    }

    [Fact]
    public async Task SaveAsync_rejects_a_signature_that_does_not_match_the_extension()
    {
        var storage = new ReceiptStorage(new TestWebHostEnvironment(Path.GetTempPath()));
        var file = CreateFile("claim.pdf", "not a PDF"u8.ToArray());

        await Assert.ThrowsAsync<ArgumentException>(() => storage.SaveAsync(file, CancellationToken.None));
    }

    [Fact]
    public async Task SaveAsync_rejects_files_larger_than_ten_megabytes()
    {
        var storage = new ReceiptStorage(new TestWebHostEnvironment(Path.GetTempPath()));
        var file = CreateFile("claim.pdf", new byte[ReceiptStorage.MaximumFileSize + 1]);

        await Assert.ThrowsAsync<ArgumentOutOfRangeException>(() => storage.SaveAsync(file, CancellationToken.None));
    }

    private static IFormFile CreateFile(string fileName, byte[] bytes)
    {
        var stream = new MemoryStream(bytes);
        return new FormFile(stream, 0, stream.Length, "Receipt", fileName);
    }

    private sealed class TestWebHostEnvironment(string contentRoot) : IWebHostEnvironment
    {
        public string ApplicationName { get; set; } = "Tests";
        public IFileProvider WebRootFileProvider { get; set; } = new NullFileProvider();
        public string WebRootPath { get; set; } = Path.Combine(contentRoot, "wwwroot");
        public string EnvironmentName { get; set; } = "Testing";
        public string ContentRootPath { get; set; } = contentRoot;
        public IFileProvider ContentRootFileProvider { get; set; } = new NullFileProvider();
    }
}
