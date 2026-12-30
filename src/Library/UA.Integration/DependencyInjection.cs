using Microsoft.Extensions.DependencyInjection;
using UA.Facade.Interface.Integration;
using UA.Integration.BackgroundJobs;
using UA.Integration.Backups;
using UA.Integration.Import;
using UA.Integration.Messaging;
using UA.Integration.Payments;
using UA.Integration.Reporting;
using UA.Integration.Security;
using UA.Integration.Storage;

namespace UA.Integration;

public static class DependencyInjection
{
    /// <param name="services">The service collection of the host.</param>
    /// <param name="useFakeAdapters">True in development: messages go to the log, because no provider is chosen yet (Q-02), payments go to an invented gateway (Q-01), and the
    /// file store and the encryption of personal data need no settings.</param>
    public static IServiceCollection AddUniversityAutomationIntegration(this IServiceCollection services, bool useFakeAdapters)
    {
        services.AddSingleton<IPasswordHasher, BCryptPasswordHasher>();
        services.AddSingleton<IVerificationTokenGenerator, VerificationTokenGenerator>();
        services.AddSingleton<IExportFileWriter, ExportFileWriter>();
        services.AddSingleton<IDocumentWriter, PdfDocumentWriter>();
        services.AddSingleton<IImportFileReader, ImportFileReader>();

        if (useFakeAdapters)
        {
            services.AddSingleton<IEmailSender, LoggingMessageSender>();
            services.AddSingleton<ISmsSender, LoggingMessageSender>();
            services.AddSingleton<FakePaymentGateway>();
            services.AddSingleton<IPaymentGateway>(provider => provider.GetRequiredService<FakePaymentGateway>());
            services.AddSingleton<IGatewaySimulator>(provider => provider.GetRequiredService<FakePaymentGateway>());
        }
        else
        {
            services.AddSingleton<IEmailSender, MissingMessageSender>();
            services.AddSingleton<ISmsSender, MissingMessageSender>();
            services.AddSingleton<IPaymentGateway, MissingPaymentGateway>();
        }

        services.AddFileStore(useFakeAdapters);
        services.AddPersonalDataCipher(useFakeAdapters);
        services.AddHostedService<NotificationQueueJob>();
        services.AddHostedService<ActingAppointmentJob>();
        services.AddHostedService<NoticeDeliveryJob>();
        services.AddHostedService<GatewayCheckJob>();
        services.AddHostedService<YearlyBatchJob>();
        services.AddHostedService<RegistrationOpeningJob>();
        services.AddHostedService<DueReminderJob>();
        services.AddHostedService<ExamEntryOpeningJob>();
        services.AddHostedService<AttendanceLockJob>();
        services.AddBackupFiles();
        services.AddHostedService<BackupJob>();
        return services;
    }
}
