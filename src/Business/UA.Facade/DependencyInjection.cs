using Microsoft.Extensions.DependencyInjection;
using UA.DataAccess;
using UA.Facade.Implementation.Academics;
using UA.Facade.Implementation.Administration;
using UA.Facade.Implementation.Common;
using UA.Facade.Implementation.Examinations;
using UA.Facade.Implementation.Faculty;
using UA.Facade.Implementation.Finance;
using UA.Facade.Implementation.Students;
using UA.Facade.Interface.Academics;
using UA.Facade.Interface.Administration;
using UA.Facade.Interface.Common;
using UA.Facade.Interface.Examinations;
using UA.Facade.Interface.Faculty;
using UA.Facade.Interface.Finance;
using UA.Facade.Interface.Students;

namespace UA.Facade;

public static class DependencyInjection
{
    public static IServiceCollection AddUniversityAutomationBusiness(this IServiceCollection services, string connectionString)
    {
        services.AddUniversityAutomationDataAccess(connectionString);

        services.AddScoped<IConfigurationParameterService, ConfigurationParameterService>();
        services.AddScoped<IReferenceDataService, ReferenceDataService>();
        services.AddScoped<IProgramService, ProgramService>();
        services.AddScoped<OutcomeLines>();
        services.AddScoped<ICurriculumService, CurriculumService>();
        services.AddScoped<IOutcomeService, OutcomeService>();
        services.AddScoped<IEquivalenceService, EquivalenceService>();
        services.AddScoped<BatchService>();
        services.AddScoped<IBatchService>(provider => provider.GetRequiredService<BatchService>());
        services.AddScoped<IYearlyBatchService>(provider => provider.GetRequiredService<BatchService>());
        services.AddScoped<IOfferingService, OfferingService>();
        services.AddScoped<RegistrationBook>();
        services.AddScoped<IRegistrationOpeningService, RegistrationOpeningService>();
        services.AddScoped<IRegistrationService, RegistrationService>();
        services.AddScoped<IMyRegistrationService, MyRegistrationService>();
        services.AddScoped<IRoomService, RoomService>();
        services.AddScoped<IMarkSchemeService, MarkSchemeService>();
        services.AddScoped<IImportHandler, CurriculumImport>();
        services.AddScoped<IImportHandler, BatchImport>();
        services.AddScoped<IImportHandler, SectionImport>();
        services.AddScoped<IImportHandler, StudentImport>();
        services.AddScoped<MigrationReconciliation>();
        services.AddScoped<StudentRecordApproval>();
        services.AddScoped<IStudentRecordService, StudentRecordService>();
        services.AddScoped<IMyStudentRecordService, MyStudentRecordService>();
        services.AddScoped<SectionSeatKeeper>();
        services.AddScoped<IStudentStatusService, StudentStatusService>();
        services.AddScoped<IStudentSectionService, StudentSectionService>();
        services.AddScoped<IEmployeeService, EmployeeService>();
        services.AddScoped<IOfficeService, OfficeService>();
        services.AddScoped<RoutineHandover>();
        services.AddScoped<IOfferingTeacherService, OfferingTeacherService>();
        services.AddScoped<IMentorService, MentorService>();
        services.AddScoped<ITeachingLoadService, TeachingLoadService>();
        services.AddScoped<AssignedRoles>();
        services.AddScoped<LedgerBook>();
        services.AddScoped<LedgerView>();
        services.AddScoped<IApprovalUses, FinanceApprovalUses>();
        services.AddScoped<IFeeService, FeeService>();
        services.AddScoped<ILedgerService, LedgerService>();
        services.AddScoped<IMyFeesService, MyFeesService>();
        services.AddScoped<IRefundService, RefundService>();
        services.AddScoped<IFinanceReportService, FinanceReportService>();
        services.AddScoped<IDueReminderService, DueReminderService>();
        services.AddScoped<GatewayAttempts>();
        services.AddScoped<IOnlinePaymentService, OnlinePaymentService>();
        services.AddScoped<IGatewayCallbackService, GatewayMessageService>();
        services.AddScoped<IGatewayCheckService, GatewayMessageService>();
        services.AddScoped<ITestGatewayService, GatewayMessageService>();
        services.AddScoped<IReconciliationService, ReconciliationService>();
        services.AddScoped<IWaiverService, WaiverService>();
        services.AddScoped<IAcademicCalendarService, AcademicCalendarService>();
        services.AddScoped<IAuditLogWriter, AuditLogWriter>();
        services.AddScoped<IDocumentService, DocumentService>();
        services.AddScoped<Exporter>();
        services.AddScoped<ApprovalRecordService>();
        services.AddScoped<IApprovalRecordService>(provider => provider.GetRequiredService<ApprovalRecordService>());
        services.AddScoped<IApprovalReferenceService>(provider => provider.GetRequiredService<ApprovalRecordService>());
        services.AddScoped<INotificationQueue, NotificationQueue>();
        services.AddScoped<INotificationDispatchService, NotificationDispatchService>();

        services.AddScoped<IAccessService, AccessService>();
        services.AddScoped<IPermissionMatrixService, PermissionMatrixService>();
        services.AddScoped<IUserAccountService, UserAccountService>();
        services.AddScoped<IMyAccountService, MyAccountService>();
        services.AddScoped<IParameterAdministrationService, ParameterAdministrationService>();
        services.AddScoped<IActingAppointmentService, ActingAppointmentService>();
        services.AddScoped<IAppointingAuthorityService, AppointingAuthorityService>();
        services.AddScoped<IActingAppointmentNoticeService, ActingAppointmentNoticeService>();
        services.AddScoped<INoticeService, NoticeService>();
        services.AddScoped<INoticeBoardService, NoticeBoardService>();
        services.AddScoped<INoticeDeliveryService, NoticeDeliveryService>();
        services.AddScoped<ITemplateService, TemplateService>();
        services.AddScoped<IBackupService, BackupService>();
        services.AddScoped<IBackupJobService, BackupJobService>();
        services.AddScoped<IAuditLogService, AuditLogService>();
        services.AddScoped<IImportService, ImportService>();
        services.AddScoped<IDashboardService, DashboardService>();
        services.AddScoped<ISignInService, SignInService>();
        services.AddScoped<IPasswordResetService, PasswordResetService>();
        services.AddScoped<IFirstAdministratorService, FirstAdministratorService>();
        return services;
    }
}
