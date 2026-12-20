using UA.Entities.Administration.Enums;

namespace UA.DataAccess.Data.Seed;

/// <summary>
/// The notification events of Section 12.2 and their first texts, which the System Administrator can change
/// (FR-SEC-15). IDs follow the position in the list: add new rows at the end and never reorder.
/// </summary>
internal static class NotificationSeed
{
    /// <summary>
    /// The text of an event is used by all three channels, so it must not name marks, grades or amounts (NFR-PRV-04).
    /// </summary>
    private static readonly (string Code, string Name, string Text)[] EventRows =
    [
        ("ADM.ApplicationSubmitted", "Application submitted", "Your application {{ApplicationNo}} was submitted."),
        ("ADM.ApplicationPaid", "Application fee paid", "The fee of your application {{ApplicationNo}} was received."),
        ("ADM.ApplicationIneligible", "Application not eligible", "Your application {{ApplicationNo}} does not meet the admission rules. Sign in to see the reasons."),
        ("ADM.EquivalenceApproved", "Equivalence approved", "The equivalence of your results was approved. You can now pay the application fee."),
        ("ADM.EquivalenceRefused", "Equivalence refused", "The equivalence of your results was refused. Reason: {{Reason}}"),
        ("ADM.AdmitCardReady", "Admission test admit card ready", "Your admit card for the admission test is ready. Sign in to download it."),
        ("ADM.TestResultPublished", "Admission test result published", "The admission test result is published. Sign in to see it."),
        ("ADM.Allocated", "Department allocated", "You were allocated a seat in {{Department}}. Pay the admission fee by {{Deadline}} to keep it."),
        ("ADM.Migrated", "Moved to a higher choice", "You were moved to your higher choice, {{Department}}."),
        ("ADM.SeatLost", "Seat lost", "You lost your seat in {{Department}}. Reason: {{Reason}}"),
        ("ADM.AdmissionFeeDeadlineNear", "Admission fee deadline near", "Pay the admission fee by {{Deadline}}. After that date you lose the seat."),
        ("ADM.AdmissionConfirmed", "Admission confirmed", "Your admission to {{Department}} is confirmed."),
        ("STU.StudentIdCreated", "Student ID created", "Your student ID is {{StudentId}}. Use it to sign in to the student portal."),
        ("STU.PromotionFailed", "Promotion failed", "{{StudentId}} did not meet the promotion rule of Year {{Year}} and is listed for readmission."),
        ("STU.ReadmissionPlaced", "Readmission placed", "{{StudentId}} was readmitted to {{YearSemester}} with batch {{Batch}}, section {{Section}}."),
        ("STU.StatusChanged", "Student status changed", "Your student status changed to {{Status}}, effective {{Date}}."),
        ("STU.ClearanceGiven", "Clearance given", "{{Office}} gave you clearance."),
        ("STU.ClearanceRefused", "Clearance refused", "{{Office}} refused your clearance. Reason: {{Reason}}"),
        ("STU.SevenYearLimitWarning", "Maximum duration near", "{{StudentId}} reaches the maximum duration of the program on {{Date}}."),
        ("ACA.RegistrationOpened", "Registration open", "Semester registration is open until {{Deadline}}."),
        ("ACA.RegistrationConfirmed", "Registration confirmed", "Your registration for {{YearSemester}} is confirmed."),
        ("ACA.RegistrationBlocked", "Registration blocked", "Your registration is blocked by overdue dues. Pay them to continue."),
        ("ACA.AttendanceNonCollegiate", "Attendance: non-collegiate", "The attendance standing of {{StudentId}} is now non-collegiate. The fine must be paid before the examination."),
        ("ACA.AttendanceDisCollegiate", "Attendance: dis-collegiate", "The attendance standing of {{StudentId}} is now dis-collegiate. The student may not sit the examination."),
        ("ACA.RoutinePublished", "Class routine published", "The class routine of {{YearSemester}} is published."),
        ("ACA.RoutineChanged", "Class routine changed", "The class routine of {{YearSemester}} changed. Sign in to see it."),
        ("EXM.EntryFormOpened", "Exam entry form open", "The exam entry form is open until {{Deadline}}."),
        ("EXM.AdmitCardReady", "Examination admit card ready", "Your admit card for {{Examination}} is ready. Sign in to download it."),
        ("EXM.AdmitCardBlocked", "Examination admit card blocked", "Your admit card for {{Examination}} is blocked. Reason: {{Reason}}"),
        ("EXM.RoutinePublished", "Examination routine published", "The routine of {{Examination}} is published."),
        ("EXM.RoutineChanged", "Examination routine changed", "The routine of {{Examination}} changed. Sign in to see it."),
        ("EXM.SeatPlanPublished", "Seat plan published", "The seat plan of {{Examination}} is published."),
        ("EXM.SeatPlanChanged", "Seat plan changed", "The seat plan of {{Examination}} changed. Sign in to see it."),
        ("EXM.DutyAssigned", "Examination duty assigned", "You were assigned as {{Duty}} for {{Course}}."),
        ("EXM.MarksReturned", "Marks returned with a query", "Your entry for {{Course}} was returned with a query: {{Reason}}"),
        ("EXM.ThirdExaminerAssigned", "Third-examiner case assigned", "You were assigned as third examiner for {{Course}}."),
        ("EXM.ResultPublished", "Result published", "The result of {{Examination}} is published. Sign in to see it."),
        ("EXM.ResultCorrected", "Result corrected", "Your result of {{Examination}} was corrected. Sign in to see it."),
        ("FIN.DueCreated", "New due", "A new due was added: {{FeeType}}, to be paid by {{Deadline}}."),
        ("FIN.DueDateNear", "Due date near", "Your due for {{FeeType}} must be paid by {{Deadline}}."),
        ("FIN.PaymentReceived", "Payment received", "Your payment for {{FeeType}} was received. The receipt number is {{ReceiptNo}}."),
        ("FIN.RefundRecorded", "Refund recorded", "A refund for {{FeeType}} was recorded."),
        ("SEC.ActingAppointmentStarted", "Acting appointment started", "{{ActingUser}} is acting {{Role}} from {{StartDate}} to {{EndDate}}."),
        ("SEC.ActingAppointmentEnded", "Acting appointment ended", "The appointment of {{ActingUser}} as acting {{Role}} has ended."),
        ("SEC.AccountCreated", "Account created", "An account was created for you. Your user name is {{UserName}}."),
        ("SEC.PasswordResetRequested", "Password reset", "Set a new password with this link: {{Link}} It works for 30 minutes."),
        ("SEC.VerificationCode", "Verification code", "Your code is {{Code}}. It works for 10 minutes. Do not share it."),
        ("SEC.NoticePublished", "New notice", "{{NoticeTitle}}"),
        ("SEC.SecurityAlert", "Security alert", "{{Severity}} security alert at {{Time}}: {{Cause}}")
    ];

    /// <summary>No one could register or reset a password by mobile without these (Q-02).</summary>
    private static readonly string[] SmsFromTheStart = ["SEC.PasswordResetRequested", "SEC.VerificationCode"];

    public static object[] Events { get; } = EventRows.Select((row, index) => (object)new
    {
        Id = index + 1,
        row.Code,
        row.Name,
        SeedDefaults.CreatedAt
    }).ToArray();

    public static object[] Templates { get; } = EventRows.SelectMany((row, index) => new[]
    {
        // The portal is already open when this is read, so a secret is never repeated there.
        Template(index + 1, NotificationChannel.InApp, row.Name, InAppText(row.Code, row.Text), true),
        Template(index + 1, NotificationChannel.Email, row.Name, $"Dear {{{{RecipientName}}}},\n\n{EmailText(row.Code, row.Text)}", true),
        Template(index + 1, NotificationChannel.Sms, null, row.Text, SmsFromTheStart.Contains(row.Code))
    }).ToArray();

    /// <summary>The fullest first text of each event: the email.</summary>
    public static IEnumerable<(string Code, string Text)> FirstTexts => EventRows.Select(row => (row.Code, EmailText(row.Code, row.Text)));

    /// <summary>FR-SEC-10: the notice itself is sent by email, not only its title.</summary>
    private static string EmailText(string code, string text) =>
        code == "SEC.NoticePublished" ? text + "\n\n{{NoticeText}}" : text;

    private static string InAppText(string code, string text) => code switch
    {
        "SEC.PasswordResetRequested" => "A link to set a new password was sent to you. If you did not ask for it, tell the System Administrator.",
        "SEC.VerificationCode" => "A verification code was sent to you.",
        _ => text
    };

    private static object Template(int eventId, NotificationChannel channel, string? subject, string body, bool isEnabled) => new
    {
        Id = eventId * 10 + (int)channel + 1,
        NotificationEventId = eventId,
        Channel = channel,
        Subject = subject,
        Body = body,
        IsEnabled = isEnabled,
        SeedDefaults.CreatedAt
    };
}
