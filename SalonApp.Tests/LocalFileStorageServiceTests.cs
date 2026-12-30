using FluentAssertions;
using Microsoft.Extensions.Options;
using SalonApp.Core.Options;
using SalonApp.Infrastructure.Services;
using SixLabors.ImageSharp;
using SixLabors.ImageSharp.PixelFormats;
using Xunit;

namespace SalonApp.Tests;

public class LocalFileStorageServiceTests : IDisposable
{
    private readonly string _tempDir;
    private readonly LocalFileStorageService _service;

    public LocalFileStorageServiceTests()
    {
        _tempDir = Path.Combine(Path.GetTempPath(), "SalonAppTests_" + Guid.NewGuid());
        Directory.CreateDirectory(_tempDir);

        var options = Options.Create(new StorageOptions
        {
            BaseUploadPath = _tempDir,
            MaxImageDimension = 100
        });

        _service = new LocalFileStorageService(options);
    }

    [Fact]
    public async Task SaveImageAsync_ShouldCompressAndSaveAsWebp()
    {
        // Arrange
        using var bitmap = new Image<Rgba32>(200, 150);
        using var ms = new MemoryStream();
        await bitmap.SaveAsPngAsync(ms);
        ms.Position = 0;

        // Act
        var relativePath = await _service.SaveImageAsync(ms, "test.png", "customers");

        // Assert
        relativePath.Should().EndWith(".webp");
        relativePath.Should().StartWith("customers/");

        var fullPath = Path.Combine(_tempDir, relativePath);
        File.Exists(fullPath).Should().BeTrue();

        using var savedImage = await Image.LoadAsync(fullPath);
        savedImage.Width.Should().BeLessThanOrEqualTo(100);
        savedImage.Height.Should().BeLessThanOrEqualTo(100);
    }

    public void Dispose()
    {
        if (Directory.Exists(_tempDir))
        {
            try
            {
                Directory.Delete(_tempDir, true);
            }
            catch
            {
                // ignore cleanup errors on test teardown if locked
            }
        }
    }
}
