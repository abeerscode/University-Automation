using System.Globalization;
using Microsoft.EntityFrameworkCore;
using UA.DataAccess.Interface.Common;
using UA.Entities.Administration;
using UA.Entities.Administration.Enums;
using UA.Entities.Students;
using UA.Facade.DTO.Common;
using UA.Facade.DTO.Students;
using UA.Facade.Implementation.Administration;
using UA.Facade.Interface.Common;
using UA.Facade.Interface.Integration;
using UA.Facade.Interface.Students;
using UA.Facade.Rules.Administration;
using UA.Facade.Rules.Common;
using UA.Facade.Rules.Students;
using UA.Framework.Constants;
using UA.Framework.Exceptions;
using UA.Framework.Security;
using UA.Framework.Time;

namespace UA.Facade.Implementation.Students;

internal sealed class MyStudentRecordService(
    IRepository<Student> students, IRepository<UserAccount> accounts, IRepository<VerificationToken> tokens, IConfigurationParameterService parameters,
    IDocumentService documents, IPasswordHasher passwordHasher, INotificationQueue notifications, ICurrentUser currentUser, IClock clock,
    IUnitOfWork unitOfWork) : IMyStudentRecordService
{
    public async Task<MyStudentRecordDto?> GetAsync(CancellationToken cancellationToken = default)
    {
        if (currentUser.UserId is not { } userId)
            return null;
        var student = await students.Query().AsNoTracking().Include(s => s.UserAccount)
            .Include(s => s.Section).ThenInclude(s => s.Batch).ThenInclude(b => b.Program).ThenInclude(p => p.Department)
            .SingleOrDefaultAsync(s => s.UserAccountId == userId, cancellationToken);
        if (student is null)
            return null;
        var batch = student.Section.Batch;
        return new MyStudentRecordDto(
            student.StudentId, Convert.ToBase64String(student.RowVersion), student.NameEnglish, student.NameBangla, batch.Program.Department.Name,
            batch.Program.Code, batch.AdmissionYear, student.Section.Name, student.FatherName, student.MotherName, student.DateOfBirth, student.BloodGroup,
            student.UserAccount.Email, student.UserAccount.MobileNumber, student.PresentAddress, student.PermanentAddress,
            new ContactPersonDto(student.GuardianName, student.GuardianRelation, student.GuardianMobile),
            new ContactPersonDto(student.EmergencyContactName, student.EmergencyContactRelation, student.EmergencyContactMobile),
            student.PhotoDocumentId is not null);
    }

    public async Task SaveAddressesAsync(MyAddressesRequest request, CancellationToken cancellationToken = default)
    {
        var student = await LoadForChangeAsync(request.RowVersion, cancellationToken);
        var (present, permanent) = (Address(request.PresentAddress, "present address"), Address(request.PermanentAddress, "permanent address"));
        if (StudentRecordRule.FindEmptiedProblem(
            [
                new("present address", student.PresentAddress, present, IsRequired: true),
                new("permanent address", student.PermanentAddress, permanent, IsRequired: true)
            ]) is { } emptied)
            throw Refuse(emptied);
        (student.PresentAddress, student.PermanentAddress) = (present, permanent);
        await unitOfWork.SaveChangesAsync(cancellationToken);
    }

    public async Task ChangeMobileNumberAsync(MyMobileNumberRequest request, CancellationToken cancellationToken = default)
    {
        var userId = await RequireStudentAsync(cancellationToken);
        var account = await accounts.Query().SingleAsync(a => a.Id == userId, cancellationToken);
        if (SignInLockout.IsLocked(account.LockedUntil, clock.Now))
            throw FailedSignIn.Locked(account.LockedUntil!.Value);
        if (account.PasswordHash is null || !passwordHasher.Verify(request.Password, account.PasswordHash))
        {
            var refusal = await FailedSignIn.RegisterAsync(account, Refuse("The password is wrong. Type the password that you sign in with."), parameters, clock.Now, cancellationToken);
            await unitOfWork.SaveChangesAsync(cancellationToken); // the failure counts, although nothing else changes
            throw refusal;
        }

        var number = request.MobileNumber.Trim();
        if (ContactFormat.FindMobileProblem(number) is { } problem)
            throw Refuse(problem);
        if (number == account.MobileNumber)
            throw Refuse("This is your present number. Enter the new one.");
        if (account.Email is null)
            throw Refuse("Your account has no email address, and a notice of this change must go there. Ask the System Administrator to enter your email address first.");

        account.FailedSignInCount = 0;
        account.MobileNumber = number;
        account.MobileVerifiedAt = null; // no link for a new password goes to it before it is verified (NotificationQueue)
        await tokens.VoidAsync(account.Id, clock.Now, [VerificationPurpose.PasswordReset, VerificationPurpose.SignIn], cancellationToken);
        await notifications.EnqueueAsync(account, NotificationEventCodes.SecurityAlert, $"MobileChanged:{Guid.NewGuid():N}", new Dictionary<string, string>
        {
            ["Severity"] = "Important", ["Time"] = clock.Now.ToString("d MMM yyyy, h:mm tt", CultureInfo.InvariantCulture),
            ["Cause"] = "the mobile number of your account was changed. If you did not do this, set a new password and tell the System Administrator."
        }, cancellationToken: cancellationToken);
        await unitOfWork.SaveChangesAsync(cancellationToken);
    }

    public async Task SavePhotoAsync(string rowVersion, FileUpload file, CancellationToken cancellationToken = default)
    {
        var student = await LoadForChangeAsync(rowVersion, cancellationToken);
        await documents.SaveWithAsync(file, DocumentCategoryCodes.Photo, async document =>
        {
            student.PhotoDocument = document;
            await unitOfWork.SaveChangesAsync(cancellationToken);
        }, cancellationToken);
    }

    public async Task<FileDownload> OpenPhotoAsync(CancellationToken cancellationToken = default)
    {
        var userId = await RequireStudentAsync(cancellationToken);
        var student = await students.Query().AsNoTracking().SingleAsync(s => s.UserAccountId == userId, cancellationToken);
        return await documents.OpenAsync(student.PhotoDocumentId ?? throw new NotFoundException("Your record has no photo yet."),
            $"Photo of {student.NameEnglish} ({student.StudentId})", cancellationToken);
    }

    /// <returns>The account of the student.</returns>
    private async Task<int> RequireStudentAsync(CancellationToken cancellationToken) =>
        currentUser.UserId is { } userId && await students.Query().AnyAsync(s => s.UserAccountId == userId, cancellationToken)
            ? userId
            : throw new AccessDeniedException("Only a student has this page.");

    private async Task<Student> LoadForChangeAsync(string rowVersion, CancellationToken cancellationToken)
    {
        var userId = await RequireStudentAsync(cancellationToken);
        var studentId = await students.Query().Where(s => s.UserAccountId == userId).Select(s => s.StudentId).SingleAsync(cancellationToken);
        return await students.LoadForChangeAsync(studentId, rowVersion, cancellationToken);
    }

    private static string? Address(string? text, string what)
    {
        var address = string.IsNullOrWhiteSpace(text) ? null : text.Trim();
        return address?.Length > 500 ? throw Refuse($"The {what} is too long. Use at most 500 characters.") : address;
    }

    private static BusinessRuleException Refuse(string message) => new(StudentRecordRule.RuleId, message);
}
