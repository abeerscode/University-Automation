namespace UA.Framework.Constants;

/// <summary>Codes of the notification events that the code raises (Section 12.2).</summary>
public static class NotificationEventCodes
{
    public const string ActingAppointmentStarted = "SEC.ActingAppointmentStarted";
    public const string ActingAppointmentEnded = "SEC.ActingAppointmentEnded";
    public const string AccountCreated = "SEC.AccountCreated";
    public const string PasswordResetRequested = "SEC.PasswordResetRequested";
    public const string VerificationCode = "SEC.VerificationCode";
    public const string NoticePublished = "SEC.NoticePublished";
    public const string SecurityAlert = "SEC.SecurityAlert";
    public const string DueCreated = "FIN.DueCreated";
    public const string DueDateNear = "FIN.DueDateNear";
    public const string PaymentReceived = "FIN.PaymentReceived";
    public const string RefundRecorded = "FIN.RefundRecorded";
    public const string RoutinePublished = "ACA.RoutinePublished";
    public const string RoutineChanged = "ACA.RoutineChanged";
    public const string AttendanceNonCollegiate = "ACA.AttendanceNonCollegiate";
    public const string AttendanceDisCollegiate = "ACA.AttendanceDisCollegiate";
    public const string RegistrationOpened = "ACA.RegistrationOpened";
    public const string RegistrationConfirmed = "ACA.RegistrationConfirmed";
    public const string RegistrationBlocked = "ACA.RegistrationBlocked";
    public const string EntryFormOpened = "EXM.EntryFormOpened";
    public const string ExamRoutinePublished = "EXM.RoutinePublished";
    public const string ExamRoutineChanged = "EXM.RoutineChanged";
    public const string ExamDutyAssigned = "EXM.DutyAssigned";
    public const string ThirdExaminerAssigned = "EXM.ThirdExaminerAssigned";
    public const string StudentStatusChanged = "STU.StatusChanged";
}
