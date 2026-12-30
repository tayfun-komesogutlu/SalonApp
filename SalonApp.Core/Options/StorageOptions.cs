namespace SalonApp.Core.Options;

public class StorageOptions
{
    public const string SectionName = "StorageOptions";
    public string BaseUploadPath { get; set; } = "Data/Uploads";
    public int MaxImageDimension { get; set; } = 1280;
}
