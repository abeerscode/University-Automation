using UA.Framework.Constants;
using UA.Framework.Security;
using UA.Web.UI.Infrastructure.Authorization;

namespace UA.Web.UI.Infrastructure.Navigation;

/// <param name="Area">The MVC area, also its name in the menu.</param>
/// <param name="ModuleCode">The module the area belongs to.</param>
/// <param name="Policy">Who sees the area.</param>
/// <param name="Pages">The links on the home page of the area.</param>
public sealed record AreaLink(string Area, string ModuleCode, string Policy, params IReadOnlyList<AreaPage> Pages);

/// <param name="Controller">The controller whose Index action is the page.</param>
/// <param name="Title">The text of the link.</param>
/// <param name="Description">What the page is for.</param>
/// <param name="Permission">The permission that opens the page, or a policy of <see cref="Policies.OwnerByPolicy"/> for a page about the person alone.</param>
public sealed record AreaPage(string Controller, string Title, string Description, string Permission);

/// <summary>The eight module areas (ADR-0006) in menu order. The layout shows those the user's roles allow.</summary>
public static class AreaNavigation
{
    public static IReadOnlyList<AreaLink> Links { get; } =
    [
        new("Admission", ModuleCodes.Admission, Policies.Admission),
        new("Students", ModuleCodes.Students, Policies.Students,
            new AreaPage("Records", "Student records", "Find students by ID, name, batch or status, and keep their records.", Permissions.StudentView)),
        new("Academics", ModuleCodes.Academics, Policies.Academics,
            new AreaPage("MyRegistration", "My registration", "Register for the semester, and see your courses and what is still to be paid.", Policies.OwnStudentPages),
            new AreaPage("MyRoutine", "My routine", "See your classes of the week, with the rooms and teachers.", Policies.OwnStudentPages),
            new AreaPage("MyAttendance", "My attendance", "See your attendance per course, your average and your standing.", Policies.OwnStudentPages),
            new AreaPage("MyOfferings", "My offerings", "See the courses that you teach, with the list of their students.", Permissions.OwnOfferingView),
            new AreaPage("MyClasses", "My classes", "Record the attendance of your classes, cancel a class or add a make-up class.", Permissions.AttendanceRecord),
            new AreaPage("MySection", "My section", "Follow the attendance of the students whose mentor you are.", Permissions.OwnSectionView),
            new AreaPage("Programs", "Departments and programs", "See each department's program, seats, sections, credits and attendance thresholds.", Permissions.CurriculumView),
            new AreaPage("Curricula", "Curricula", "Write curriculum versions, their courses, prerequisites, objectives and outcomes, and record their approval.", Permissions.CurriculumView),
            new AreaPage("Equivalences", "Course equivalences", "Match the courses of an old curriculum version with those of a newer one, and approve the table.", Permissions.CurriculumView),
            new AreaPage("Batches", "Batches and sections", "See the batches with their curriculum and sections, and make those of the new year.", Permissions.BatchView),
            new AreaPage("Calendar", "Academic calendar", "Set the dates and holidays of each semester, and publish them.", Permissions.CalendarManage),
            new AreaPage("Offerings", "Offerings", "Generate the courses that each section takes in a semester, and adjust them.", Permissions.OfferingView),
            new AreaPage("Registrations", "Registrations", "Follow the semester registration, and find the students who are not registered.", Permissions.RegistrationView),
            new AreaPage("Week", "Class routines", "See the published week of a section, a teacher or a room.", Permissions.RoutineView),
            new AreaPage("Routines", "Prepare routines", "Set the weekly classes of each section, see the clashes, and publish them.", Permissions.RoutineManage),
            new AreaPage("Attendance", "Attendance and standing", "See the attendance of each section, and who may not sit the examination.", Permissions.AttendanceView),
            new AreaPage("ExcusedAbsences", "Excused absences", "Enter absences with a medical certificate, and decide on them.", Policies.ExcusedAbsences),
            new AreaPage("AttendanceScales", "Attendance marks", "Set how many marks each attendance percentage gets.", Permissions.AttendanceScaleManage),
            new AreaPage("ClassPeriods", "Class periods", "Set the times of the theory and sessional periods of your department.", Permissions.ClassPeriodManage),
            new AreaPage("Rooms", "Rooms", "Keep the classrooms, laboratories and examination halls, with their capacity and seats.", Permissions.RoomManage)),
        new("Examinations", ModuleCodes.Examinations, Policies.Examinations,
            new AreaPage("MyEntryForm", "My exam entry form", "Enter for the examinations of the semester, with the courses that you sit again.", Policies.OwnStudentPages),
            new AreaPage("MyMarks", "My marks", "See your marks in the class tests and the other parts of each course.", Policies.OwnStudentPages),
            new AreaPage("InCourseMarks", "In-course marks", "Enter the marks of the class tests, lab work and viva voce of your courses.", Permissions.InCourseMarkEnter),
            new AreaPage("MyDuties", "My examination duties", "See what you set, examine or tabulate, and the committees you sit in.", Policies.OwnExamDuties),
            new AreaPage("Events", "Examinations", "See the examinations of each semester with their dates and committees.", Permissions.ExamScheduleView),
            new AreaPage("EntryForms", "Exam entry forms", "See who has submitted the exam entry form and who has not.", Permissions.ExamEntryView),
            new AreaPage("MakeUpTests", "Make-up tests", "Ask for a make-up test for a student who missed one, and decide on it.", Policies.MakeUpTests),
            new AreaPage("Committees", "Examination committees", "Record the committee of each batch and semester, and replace a member.", Permissions.ExamCommitteeView),
            new AreaPage("GradingScales", "Grading scales", "Set the marks and points of each grade.", Permissions.GradingScaleManage),
            new AreaPage("MarkSchemes", "Mark schemes", "Set the parts of the 100 marks for each type of course of your department.", Permissions.MarkSchemeManage)),
        new("Finance", ModuleCodes.Finance, Policies.Finance,
            new AreaPage("MyFees", "My fees", "See what you owe and paid, and print your receipts.", Policies.OwnStudentPages),
            new AreaPage("Ledgers", "Student ledgers", "Find a student, record deposits, free-studentships and refunds, and print receipts.", Permissions.LedgerView),
            new AreaPage("Refunds", "Refunds", "Follow the money that goes back until the transfer is made.", Permissions.RefundManage),
            new AreaPage("Reconciliation", "Online payments", "Compare the settlements of the payment gateway with the ledgers, and end what is left open.", Permissions.GatewayReconcile),
            new AreaPage("Collection", "Collection", "See what was paid, by day, fee type or department.", Permissions.FinanceReportView),
            new AreaPage("Dues", "Dues and defaulters", "See who owes what, by department, batch and section.", Permissions.DueView),
            new AreaPage("Waivers", "Free-studentships", "See the free-studentships of a semester.", Permissions.WaiverView),
            new AreaPage("Fees", "Fees", "See the fees of each department, and set the amounts that the Syndicate approved.", Permissions.FeeRateView)),
        new("Faculty", ModuleCodes.Faculty, Policies.Faculty,
            new AreaPage("Employees", "Faculty and staff", "Keep the profiles of teachers and staff members, with their posts and status.", Permissions.ProfileView),
            new AreaPage("OfferingTeachers", "Teachers of offerings", "Assign the teachers of each course, divide a shared course, and replace a teacher.", Permissions.OfferingTeacherManage),
            new AreaPage("Mentors", "Mentors", "Give each section a teacher who follows its students.", Permissions.MentorManage),
            new AreaPage("Load", "Teaching load", "See the credits and examination duties of each teacher in a semester.", Permissions.LoadView),
            new AreaPage("ExternalExaminers", "External examiners", "Keep the examiners and committee members of other universities.", Permissions.ExternalManage),
            new AreaPage("Offices", "Offices", "Keep the list of offices in which staff members work.", Permissions.OfficeManage)),
        new("Administration", ModuleCodes.Administration, Policies.Administration,
            new AreaPage("Users", "Users and roles", "Create accounts, give and revoke roles, deactivate accounts.", Permissions.UserView),
            new AreaPage("ActingAppointments", "Acting appointments", "Let a person hold an office for some days, on a written order.", Permissions.ActingAppointmentManage),
            new AreaPage("AppointingAuthorities", "Who may order appointments", "See which body may order which appointment, and change it with a decision of the Syndicate.", Permissions.UserView),
            new AreaPage("Approvals", "Approval records", "Record decisions taken on paper, with their reference numbers.", Permissions.ApprovalView),
            new AreaPage("Notices", "Write notices", "Write, approve and withdraw notices for the university or a department.", Permissions.NoticeEdit),
            new AreaPage("Parameters", "Configuration parameters", "See and change the values that the rules use.", Permissions.ParameterView),
            new AreaPage("Permissions", "Permission matrix", "Choose what each role may do.", Permissions.PermissionManage),
            new AreaPage("Templates", "Notification templates", "Change the texts of the messages, for each channel.", Permissions.TemplateManage),
            new AreaPage("AuditLog", "Audit log", "See who changed what, and when.", Permissions.AuditView),
            new AreaPage("Imports", "Data import", "Import the curricula, batches, sections and students that run at go-live, and compare them with the official lists.", Permissions.ImportRun),
            new AreaPage("Backups", "Backups", "See the state of the backups, make one, test a restore.", Permissions.BackupView)),
        new("Website", ModuleCodes.Website, Policies.Website)
    ];
}
