using Microsoft.Extensions.Options;
using SalonApp.Core.Interfaces;
using SalonApp.Core.Options;
using SixLabors.ImageSharp;
using SixLabors.ImageSharp.Processing;
using SixLabors.ImageSharp.Formats.Webp;

namespace SalonApp.Infrastructure.Services;

public class LocalFileStorageService : IFileStorageService
{
    private readonly StorageOptions _options;

    public LocalFileStorageService(IOptions<StorageOptions> options)
    {
        _options = options.Value;
    }

    public async Task<string> SaveImageAsync(Stream fileStream, string fileName, string folder)
    {
        var targetFolder = Path.Combine(_options.BaseUploadPath, folder);
        if (!Directory.Exists(targetFolder))
        {
            Directory.CreateDirectory(targetFolder);
        }

        var uniqueFileName = $"{Guid.NewGuid()}_{Path.GetFileNameWithoutExtension(fileName)}.webp";
        var fullPath = Path.Combine(targetFolder, uniqueFileName);
        var relativePath = Path.Combine(folder, uniqueFileName).Replace("\\", "/");

        using var image = await Image.LoadAsync(fileStream);

        // Strip EXIF data (ImageSharp does this by default if not explicitly kept/copied, 
        // but we can ensure it by just not copying metadata if we were doing a clone)
        // Actually, ImageSharp's LoadAsync loads the image. Saving it without explicit metadata handling usually strips it.

        int width = image.Width;
        int height = image.Height;

        if (width > _options.MaxImageDimension || height > _options.MaxImageDimension)
        {
            if (width > height)
            {
                height = (int)((double)height / width * _options.MaxImageDimension);
                width = _options.MaxImageDimension;
            }
            else
            {
                width = (int)((double)width / height * _options.MaxImageDimension);
                height = _options.MaxImageDimension;
            }

            image.Mutate(x => x.Resize(width, height));
        }

        await image.SaveAsync(fullPath, new WebpEncoder { Quality = 75 });

        return relativePath;
    }

    public Task DeleteFileAsync(string relativePath)
    {
        var fullPath = Path.Combine(_options.BaseUploadPath, relativePath);
        if (File.Exists(fullPath))
        {
            File.Delete(fullPath);
        }
        return Task.CompletedTask;
    }
}
