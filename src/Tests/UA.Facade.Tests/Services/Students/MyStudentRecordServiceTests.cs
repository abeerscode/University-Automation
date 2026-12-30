using NSubstitute;
using UA.DataAccess.Interface.Common;
using UA.Entities.Academics;
using UA.Entities.Administration;
using UA.Entities.Administration.Enums;
using UA.Entities.Students;
using UA.Entities.Students.Enums;
using UA.Facade.DTO.Common;
using UA.Facade.DTO.Students;
using UA.Facade.Implementation.Students;
using UA.Facade.Interface.Common;
using UA.Facade.Interface.Integration;
using UA.Facade.Tests.Fakes;
using UA.Framework.Constants;
using UA.Framework.Exceptions;
using UA.Framework.Security;

namespace UA.Facade.Tests.Services.Students;

public class MyStudentRecordServiceTests
{
    private static readonly string Stamp = Convert.ToBase64String([1]);

    private readonly FixedClock _clock = new();
    private readonly FakeUser _user = new(7, new HeldRole(Roles.Student));
    private readonly IUnitOfWork _unitOfWork = Substitute.For<IUnitOfWork>();
    private readonly INotificationQueue _notifications = Substitute.For<INotificationQueue>();
    private readonly IDocumentService _documents = Substitute.For<IDocumentService>();
    private readonly UserAccount _account = new()
    {
        Id = 7, UserName = "24101041", PasswordHash = "hash", Email = "nusrat@example.test", MobileNumber = "01712345678", MobileVerifiedAt = DateTimeOffset.UnixEpoch
    };
    private readonly List<VerificationToken> _tokens = [];
    private readonly Student _own;
    private readonly Student _other;
    private readonly MyStudentRecordService _service;

    public MyStudentRecordServiceTests()
    {
        _own = Student("24101041", _account);
        _other = Student("24101042", new UserAccount { Id = 8 });
        var hasher = Substitute.For<IPasswordHasher>();
        hasher.Verify("Right-1", "hash").Returns(true);
        var parameters = Substitute.For<IConfigurationParameterService>();
        parameters.GetIntAsync(ParameterCodes.LockoutFailedAttempts, Arg.Any<int?>(), Arg.Any<DateOnly?>(), Arg.Any<CancellationToken>()).Returns(2);
        parameters.GetIntAsync(ParameterCodes.LockoutMinutes, Arg.Any<int?>(), Arg.Any<DateOnly?>(), Arg.Any<CancellationToken>()).Returns(15);
        _documents.SaveWithAsync(Arg.Any<FileUpload>(), Arg.Any<string>(), Arg.Any<Func<UploadedDocument, Task>>(), Arg.Any<CancellationToken>())
            .Returns(call => call.Arg<Func<UploadedDocument, Task>>()(new UploadedDocument { Id = 70 }));
        _service = new MyStudentRecordService(new List<Student> { _other, _own }.AsRepository(), new List<UserAccount> { _account }.AsRepository(),
            _tokens.AsRepository(), parameters, _documents, hasher, _notifications, _user, _clock, _unitOfWork);
    }

    private static CancellationToken Token => TestContext.Current.CancellationToken;

    private static Student Student(string id, UserAccount account) => new()
    {
        StudentId = id, UserAccountId = account.Id, UserAccount = account, NameEnglish = "Nusrat Jahan", EarlierReadmissions = 0, Gender = Gender.Female, RowVersion = [1],
        PresentAddress = "Mirpur, Dhaka",
        Section = new Section { Name = "A", Batch = new Batch { AdmissionYear = 2024, Program = new Program { Code = "BSC-CSE", Department = new Department { Name = "Computer Science" } } } }
    };

    private static async Task<string> RefusalAsync(Func<Task> action) => (await Assert.ThrowsAsync<BusinessRuleException>(action)).Message;

    [Fact]
    public async Task SR04_A_student_reaches_only_the_own_record_and_others_none()
    {
        Assert.Equal("24101041", (await _service.GetAsync(Token))!.StudentId);

        foreach (int? stranger in new int?[] { 99, null })
        {
            _user.UserId = stranger;
            Assert.Null(await _service.GetAsync(Token));
            await Assert.ThrowsAsync<AccessDeniedException>(() => _service.SaveAddressesAsync(new(Stamp, "a", "b"), Token));
            await Assert.ThrowsAsync<AccessDeniedException>(() => _service.ChangeMobileNumberAsync(new("01812345678", "Right-1"), Token));
            await Assert.ThrowsAsync<AccessDeniedException>(() => _service.SavePhotoAsync(Stamp, new FileUpload("p.jpg", [1]), Token));
            await Assert.ThrowsAsync<AccessDeniedException>(() => _service.OpenPhotoAsync(Token));
        }
        await _unitOfWork.DidNotReceive().SaveChangesAsync(Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task FRSTU16_A_student_changes_the_addresses_without_an_approval()
    {
        await _service.SaveAddressesAsync(new(Stamp, " House 7, Uttara, Dhaka ", "Sadar, Bogura"), Token);

        Assert.Equal(("House 7, Uttara, Dhaka", "Sadar, Bogura", "Mirpur, Dhaka"), (_own.PresentAddress, _own.PermanentAddress, _other.PresentAddress));
        await _unitOfWork.Received(1).SaveChangesAsync(Token);
        Assert.Contains("cannot be removed", await RefusalAsync(() => _service.SaveAddressesAsync(new(Stamp, " ", "Bogura"), Token)), StringComparison.Ordinal);
        Assert.Contains("500", await RefusalAsync(() => _service.SaveAddressesAsync(new(Stamp, new string('a', 501), "Bogura"), Token)), StringComparison.Ordinal);
        await Assert.ThrowsAsync<ConcurrencyException>(() => _service.SaveAddressesAsync(new(Convert.ToBase64String([2]), "a", "b"), Token));
    }

    [Fact]
    public async Task FRSTU16_A_new_number_needs_the_password_and_is_reported_by_email()
    {
        _tokens.Add(new VerificationToken { Id = 1, UserAccountId = 7, Purpose = VerificationPurpose.PasswordReset, ExpiresAt = _clock.Now.AddMinutes(9) });

        await _service.ChangeMobileNumberAsync(new(" 01812345678 ", "Right-1"), Token);

        Assert.Equal(("01812345678", null), (_account.MobileNumber, _account.MobileVerifiedAt));
        Assert.NotNull(_tokens[0].UsedAt); // a link sent to the old number may be in the hands of someone else
        await _notifications.Received(1).EnqueueAsync(_account, NotificationEventCodes.SecurityAlert, Arg.Any<string>(),
            Arg.Is<IReadOnlyDictionary<string, string>>(v => v["Cause"].Contains("mobile number") && !v["Cause"].Contains("018")), null, Token);
        await _unitOfWork.Received(1).SaveChangesAsync(Token);
    }

    [Fact]
    public async Task FRSEC01_Wrong_passwords_on_the_form_lock_the_account_too()
    {
        Assert.Contains("password is wrong", await RefusalAsync(() => _service.ChangeMobileNumberAsync(new("01812345678", "Wrong"), Token)), StringComparison.Ordinal);
        Assert.Equal(1, _account.FailedSignInCount);
        Assert.Contains("locked", await RefusalAsync(() => _service.ChangeMobileNumberAsync(new("01812345678", "Wrong"), Token)), StringComparison.Ordinal);
        await _unitOfWork.Received(2).SaveChangesAsync(Token); // each failure is saved

        Assert.Contains("locked", await RefusalAsync(() => _service.ChangeMobileNumberAsync(new("01812345678", "Right-1"), Token)), StringComparison.Ordinal);
        Assert.Equal("01712345678", _account.MobileNumber);
    }

    [Theory]
    [InlineData("12", true, "not a mobile number")]
    [InlineData("01712345678", true, "present number")]
    [InlineData("01812345678", false, "no email address")] // nobody would learn of the change
    public async Task FRSTU16_A_wrong_new_number_is_refused(string number, bool hasEmail, string expected)
    {
        if (!hasEmail)
            _account.Email = null;

        Assert.Contains(expected, await RefusalAsync(() => _service.ChangeMobileNumberAsync(new(number, "Right-1"), Token)), StringComparison.Ordinal);
        Assert.Equal("01712345678", _account.MobileNumber);
    }

    [Fact]
    public async Task FRSTU16_A_student_changes_the_photo_without_an_approval()
    {
        await _service.SavePhotoAsync(Stamp, new FileUpload("p.jpg", [1]), Token);

        Assert.Equal((70, null), (_own.PhotoDocument!.Id, _other.PhotoDocument));
        await _documents.Received(1).SaveWithAsync(Arg.Any<FileUpload>(), DocumentCategoryCodes.Photo, Arg.Any<Func<UploadedDocument, Task>>(), Token);
        await Assert.ThrowsAsync<NotFoundException>(() => _service.OpenPhotoAsync(Token));
    }
}
