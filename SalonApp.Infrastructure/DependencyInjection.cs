using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using SalonApp.Core.Interfaces;
using SalonApp.Core.Options;
using SalonApp.Infrastructure.Data;
using SalonApp.Infrastructure.Repositories;
using SalonApp.Infrastructure.Services;

namespace SalonApp.Infrastructure;

public static class DependencyInjection
{
    public static IServiceCollection AddInfrastructure(this IServiceCollection services, IConfiguration configuration)
    {
        // Options
        services.Configure<StorageOptions>(configuration.GetSection(StorageOptions.SectionName));
        services.Configure<BackupOptions>(configuration.GetSection(BackupOptions.SectionName));

        // Data
        services.AddSingleton<IDbConnectionFactory, SqliteDbConnectionFactory>();
        services.AddTransient<DbInitializer>();

        // Repositories
        services.AddScoped<IAppointmentRepository, AppointmentRepository>();
        services.AddScoped<ICustomerRepository, CustomerRepository>();
        services.AddScoped<IProductRepository, ProductRepository>();
        services.AddScoped<IPaymentRepository, PaymentRepository>();

        // Services
        services.AddScoped<IFileStorageService, LocalFileStorageService>();
        services.AddHostedService<DailyBackupService>();

        return services;
    }
}
