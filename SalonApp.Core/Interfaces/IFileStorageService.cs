namespace SalonApp.Core.Interfaces;

public interface IFileStorageService
{
    Task<string> SaveImageAsync(Stream fileStream, string fileName, string folder);
    Task DeleteFileAsync(string relativePath);
}
