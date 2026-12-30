using NSubstitute;
using UA.Entities.Academics.Enums;
using UA.Entities.Administration;
using UA.Entities.Examinations;
using UA.Entities.Students.Enums;
using UA.Facade.DTO.Administration;
using UA.Facade.DTO.Examinations;
using UA.Facade.Implementation.Examinations;
using UA.Facade.Tests.Fakes;
using UA.Framework.Constants;
using UA.Framework.Security;
using static UA.Facade.Tests.Fakes.Campus;

namespace UA.Facade.Tests.Services.Examinations;

/// <summary>FR-EXM-04, BR-33: who has submitted the exam entry form, and the message when it opens.</summary>
public class ExamEntryListTests
{
    private readonly Campus _campus = new();
    private readonly List<Notification> _sent = [];
    private readonly ExamEntryService _list;
    private readonly ExamEntryOpeningService _opening;
    private readonly ExamEvent _exam;

    public ExamEntryListTests()
    {
        _exam = _campus.AddExam(_campus.Algorithms, _campus.AlgorithmsLab);
        Reach(true);
        _campus.Notifications.EnqueueAsync(Arg.Any<UserAccount>(), Arg.Any<string>(), Arg.Any<string>(), Arg.Any<IReadOnlyDictionary<string, string>>(), null, Arg.Any<CancellationToken>()).Returns(call =>
        {
            _sent.Add(new Notification { RecipientId = call.Arg<UserAccount>().Id, EventKey = call.ArgAt<string>(2) });
            return true;
        });
        _list = new ExamEntryService(_campus.Exams.AsRepository(), _campus.Forms.AsRepository(), _campus.Registrations.AsRepository(), _campus.Access, _campus.Clock);
        _opening = new ExamEntryOpeningService(_campus.Exams.AsRepository(), _campus.Students.AsRepository(), _campus.Registrations.AsRepository(), _campus.Results.AsRepository(), _sent.AsRepository(),
            _campus.Entry, _campus.Notifications, _campus.UnitOfWork);
    }

    private static CancellationToken Token => TestContext.Current.CancellationToken;

    private void Reach(bool isUniversityWide, params int[] departments) =>
        _campus.Access.RequireAsync(Permissions.ExamEntryView, Arg.Any<CancellationToken>()).Returns(new AccessScopeDto(isUniversityWide, departments, []));

    private async Task RegisterAsync(params string[] confirmed)
    {
        foreach (var id in new[] { Nusrat, Rafid })
            (await _campus.OpenRegistrationAsync(id)).Status = confirmed.Contains(id) ? RegistrationStatus.Confirmed : RegistrationStatus.Provisional;
        _sent.Clear();
        _campus.Clock.Now = At(2027, 4, 20);
    }

    private ExamEntryForm AddForm(string id, bool isLate = false, bool isCancelled = false)
    {
        var form = new ExamEntryForm
        {
            Id = _campus.Next(), ExamEventId = _exam.Id, ExamEvent = _exam, StudentId = id, Student = _campus.Student(id), SubmittedAt = _campus.Clock.Now, IsLate = isLate,
            CancelledAt = isCancelled ? _campus.Clock.Now : null
        };
        _campus.Forms.Add(form);
        return form;
    }

    private async Task<string[]> StatesAsync(string? state = null) =>
        [.. (await _list.SearchAsync(new ExamEntrySearchRequest(null, null, state, null, 1), Token)).Items.Items.Select(i => $"{i.StudentId} {i.State}")];

    [Fact]
    public async Task BR33_Registered_students_without_a_form_are_missing()
    {
        await RegisterAsync(Nusrat, Rafid);
        AddForm(Nusrat, isLate: true);
        Assert.Equal([$"{Nusrat} Late", $"{Rafid} Missing"], await StatesAsync());
        Assert.Equal([$"{Rafid} Missing"], await StatesAsync("Missing"));

        _campus.RegistrationOf(Rafid).Status = RegistrationStatus.Provisional;
        Assert.Equal([$"{Nusrat} Late"], await StatesAsync());
    }

    [Fact]
    public async Task FREXM04_A_cancelled_form_counts_only_when_no_other_one_follows()
    {
        await RegisterAsync(Nusrat);
        AddForm(Nusrat, isCancelled: true);
        Assert.Equal([$"{Nusrat} Missing"], await StatesAsync()); // it has to be submitted again
        _campus.RegistrationOf(Nusrat).Status = RegistrationStatus.Cancelled;
        Assert.Equal([$"{Nusrat} Cancelled"], await StatesAsync());
        AddForm(Nusrat);
        Assert.Equal([$"{Nusrat} Submitted"], await StatesAsync());
    }

    [Fact]
    public async Task SR04_Another_department_sees_none_of_them()
    {
        await RegisterAsync(Nusrat, Rafid);
        AddForm(Nusrat);
        Reach(false, Bba);
        Assert.Empty(await StatesAsync());
        Reach(false, Cse);
        Assert.Equal(2, (await StatesAsync()).Length);
    }

    [Fact]
    public async Task FREXM04_The_registered_students_are_told_once_when_the_form_opens()
    {
        await RegisterAsync(Nusrat);
        _campus.Clock.Now = At(2027, 4, 19);
        Assert.Equal(0, await _opening.TellAsync(Token));

        _campus.Clock.Now = At(2027, 4, 20);
        Assert.Equal(1, await _opening.TellAsync(Token));
        await _campus.Notifications.Received(1).EnqueueAsync(Arg.Is<UserAccount>(a => a.Id == NusratUser), NotificationEventCodes.EntryFormOpened, Arg.Any<string>(),
            Arg.Is<IReadOnlyDictionary<string, string>>(v => v["Deadline"] == "29 Apr 2027"), null, Arg.Any<CancellationToken>());
        Assert.Equal(0, await _opening.TellAsync(Token));

        _campus.RegistrationOf(Rafid).Status = RegistrationStatus.Confirmed;
        _campus.Student(Rafid).Status = StudentStatus.Suspended;
        Assert.Equal(0, await _opening.TellAsync(Token));
    }
}
