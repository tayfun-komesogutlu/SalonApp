namespace SalonApp.Core.Options;

public class BackupOptions
{
    public const string SectionName = "BackupOptions";
    public string BackupPath { get; set; } = "Data/Backups";
    public string BackupTime { get; set; } = "03:00"; // Daily backup time
    public int RetentionDays { get; set; } = 30;
}
