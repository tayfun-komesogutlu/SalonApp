using Microsoft.Data.Sqlite;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using SalonApp.Core.Interfaces;
using SalonApp.Core.Options;

namespace SalonApp.Infrastructure.Services;

public class DailyBackupService : BackgroundService
{
    private readonly IServiceProvider _serviceProvider;
    private readonly BackupOptions _options;
    private readonly ILogger<DailyBackupService> _logger;

    public DailyBackupService(
        IServiceProvider serviceProvider,
        IOptions<BackupOptions> options,
        ILogger<DailyBackupService> logger)
    {
        _serviceProvider = serviceProvider;
        _options = options.Value;
        _logger = logger;
    }

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        _logger.LogInformation("Daily Backup Service is starting.");

        while (!stoppingToken.IsCancellationRequested)
        {
            var now = DateTime.Now;
            if (TimeSpan.TryParse(_options.BackupTime, out var backupTime))
            {
                var nextRun = now.Date.Add(backupTime);
                if (now > nextRun)
                {
                    nextRun = nextRun.AddDays(1);
                }

                var delay = nextRun - now;
                _logger.LogInformation("Next backup scheduled for {NextRun}", nextRun);
                
                try
                {
                    await Task.Delay(delay, stoppingToken);
                    await PerformBackupAsync();
                    CleanupOldBackups();
                }
                catch (OperationCanceledException)
                {
                    break;
                }
                catch (Exception ex)
                {
                    _logger.LogError(ex, "Error occurred during backup process.");
                    // Wait a bit before retrying if there was an error
                    await Task.Delay(TimeSpan.FromMinutes(5), stoppingToken);
                }
            }
            else
            {
                _logger.LogError("Invalid BackupTime format: {BackupTime}", _options.BackupTime);
                await Task.Delay(TimeSpan.FromHours(1), stoppingToken);
            }
        }
    }

    private async Task PerformBackupAsync()
    {
        _logger.LogInformation("Starting database backup...");

        if (!Directory.Exists(_options.BackupPath))
        {
            Directory.CreateDirectory(_options.BackupPath);
        }

        using var scope = _serviceProvider.CreateScope();
        var connectionFactory = scope.ServiceProvider.GetRequiredService<IDbConnectionFactory>();
        
        using var source = (SqliteConnection)connectionFactory.CreateConnection();
        
        var backupFileName = $"backup_{DateTime.Now:yyyyMMdd_HHmmss}.db";
        var backupPath = Path.Combine(_options.BackupPath, backupFileName);

        using var destination = new SqliteConnection($"Data Source={backupPath}");
        destination.Open();

        source.BackupDatabase(destination);
        
        _logger.LogInformation("Backup completed successfully: {BackupPath}", backupPath);
        await Task.CompletedTask;
    }

    private void CleanupOldBackups()
    {
        _logger.LogInformation("Cleaning up old backups...");

        if (!Directory.Exists(_options.BackupPath)) return;

        var directory = new DirectoryInfo(_options.BackupPath);
        var files = directory.GetFiles("backup_*.db");

        var threshold = DateTime.Now.AddDays(-_options.RetentionDays);

        foreach (var file in files)
        {
            if (file.CreationTime < threshold)
            {
                file.Delete();
                _logger.LogInformation("Deleted old backup: {FileName}", file.Name);
            }
        }
    }
}
