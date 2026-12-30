using UA.Facade.DTO.Academics;
using UA.Facade.DTO.Common;
using UA.Facade.DTO.Examinations;
using UA.Facade.Interface.Academics;
using UA.Facade.Interface.Examinations;
using UA.Framework.Constants;

namespace UA.Web.UI.Tests.DemoData;

/// <summary>The class tests and lab marks of the semester that has ended, with two make-up requests (FR-EXM-12, BR-13, BR-14, BR-16).</summary>
internal sealed partial class DemoDataFiller
{
    private const string WithoutCertificate = "Rifat Mahmud";

    /// <summary>Days before the attendance lock on which the class tests are.</summary>
    private static readonly int[] TestDays = [84, 60, 30, 12];

    private async Task AddInCourseMarksAsync()
    {
        // The roles of the sample accounts start today, so everything that asks for them is read before the clock goes back.
        var year = await FirstBatchYearAsync();
        var teachers = new Dictionary<string, Actor>();
        foreach (var person in DemoPeople.All.Where(p => p.FacultyType is not null))
            teachers.Add(person.UserName, await AsAsync(person.UserName));
        var first = await GetAsync<IClassService, MyClassesDto>(teachers[DemoPeople.ChairmanOf("CSE")], s => s.GetMineAsync(null, _cancellation));
        if (first.LockOn is not { } lockOn || !first.IsLocked)
            return; // the teachers mark the tests of a running semester themselves
        try
        {
            var isNew = false;
            foreach (var teacher in teachers.Values)
            {
                _clock.Set(lockOn, 18);
                foreach (var offering in (await GetAsync<IInCourseMarkService, MyMarkingDto>(teacher, s => s.GetMineAsync(null, _cancellation))).Offerings.Where(o => o is { Students: > 0, Tests: 0 }))
                {
                    await MarkOfferingAsync(teacher, offering.OfferingId, lockOn);
                    isNew = true;
                }
            }

            if (isNew)
                await AddMakeUpTestsAsync(teachers, year, lockOn);
        }
        finally
        {
            _clock.Reset();
        }
    }

    private async Task MarkOfferingAsync(Actor teacher, int offeringId, DateOnly lockOn)
    {
        var course = await ReadMarksAsync(teacher, offeringId);
        foreach (var part in course.Parts.Where(p => p.CannotEnter is null))
            if (!part.HasTests)
                await EnterMarksAsync(teacher, offeringId, part.Assessments[0], lockOn);
            else
                for (var no = 1; no <= part.Held; no++)
                {
                    var day = lockOn.AddDays(-TestDays[no - 1]);
                    if (day.DayOfWeek == DayOfWeek.Friday)
                        day = day.AddDays(1);
                    // The last test of a bigger course is an assignment in every third course.
                    var kind = no == 4 && offeringId % 3 == 0 ? "Assignment" : "ClassTest";
                    _clock.Set(day, 9);
                    await RunAsync<IInCourseMarkService>(teacher, s => s.SaveTestAsync(new SaveTestRequest(offeringId, null, "", kind, day, no == 4 ? 30 : 20), _cancellation));
                    var test = (await ReadMarksAsync(teacher, offeringId)).Parts.Single(p => p.HasTests).Assessments[^1];
                    _clock.Set(day.AddDays(4 + (offeringId % 5)), 20);
                    await EnterMarksAsync(teacher, offeringId, test, day);
                }
    }

    private Task<MarkingCourseDto> ReadMarksAsync(Actor teacher, int offeringId) => GetAsync<IInCourseMarkService, MarkingCourseDto>(teacher, s => s.GetCourseAsync(offeringId, _cancellation));

    private Task EnterMarksAsync(Actor teacher, int offeringId, AssessmentDto assessment, DateOnly day) => RunAsync<IInCourseMarkService>(teacher, async s =>
    {
        var key = new AssessmentKey(offeringId, assessment.Part, assessment.Id);
        var sheet = await s.GetSheetAsync(key, _cancellation);
        await s.SaveMarksAsync(new SaveMarksRequest(key, sheet.Assessment.RowVersion, [.. sheet.Students.Select(r => MarkOf(r, sheet.Assessment, offeringId, day))]), _cancellation);
    });

    /// <summary>Each student has a level of their own, from about half to nearly all of the marks, and does a little better or worse in each test.</summary>
    private static MarkEntry MarkOf(MarkSheetRowDto student, AssessmentDto assessment, int offeringId, DateOnly day)
    {
        var no = int.Parse(student.StudentId[^3..], System.Globalization.CultureInfo.InvariantCulture);
        var isIll = student.Name == Ill && day.Month == 9 && day.Day is >= 13 and <= 26;
        var isAway = assessment.No == 2 && OftenAbsent.ContainsKey(student.Name);
        if (assessment.Kind != "WholeComponent" && (isIll || isAway))
            return new MarkEntry(student.StudentId, null, true);
        var percent = 48 + (no * 17 % 45) + (((no * 7) + (offeringId * 3) + (assessment.No * 5)) % 11) - 5;
        return new MarkEntry(student.StudentId, Math.Round(assessment.MaxMarks * percent / 100 * 2, MidpointRounding.AwayFromZero) / 2, false);
    }

    /// <summary>BR-16: one request with the certificate is approved and the test marked; another one without a reason that counts is refused.</summary>
    private async Task AddMakeUpTestsAsync(Dictionary<string, Actor> teachers, int year, DateOnly lockOn)
    {
        foreach (var name in new[] { Ill, WithoutCertificate })
        {
            var student = DemoStudents.All.Single(s => s.Name == name);
            var id = student.IdIn(year);
            var (coordinator, chairman) = (teachers[DemoPeople.CoordinatorOf(student.Department)], teachers[DemoPeople.ChairmanOf(student.Department)]);
            _clock.Set(lockOn.AddDays(-20), 11);
            if ((await GetAsync<IMakeUpTestService, MissedTestsDto>(coordinator, s => s.FindMissedAsync(id, _cancellation))).Tests.FirstOrDefault() is not { } missed)
                continue;
            var (from, to) = (missed.HeldOn!.Value.AddDays(-2), missed.HeldOn.Value.AddDays(5));
            var evidence = name == Ill ? new FileUpload("medical-certificate.png", DrawCertificate(name, from, to)) : null;
            var requestId = await GetAsync<IMakeUpTestService, int>(coordinator, s => s.RequestAsync(new RequestMakeUpRequest(id, missed.AssessmentId, "Illness", evidence), _cancellation));
            _clock.Set(lockOn.AddDays(-18), 15);
            if (name != Ill)
            {
                await RunAsync<IMakeUpTestService>(chairman, async s => await s.RefuseAsync(requestId, (await s.GetAsync(requestId, _cancellation)).RowVersion,
                    "The student brought no medical certificate, also not after a reminder.", _cancellation));
                continue;
            }

            var approvalNo = await RecordDecisionAsync(chairman, ApprovingBodyCodes.DepartmentChairman, ApprovalTypeCodes.MakeUpTest, $"Make-up test of student {id} in {missed.CourseCode} because of dengue fever",
                ownDepartment: student.Department);
            await RunAsync<IMakeUpTestService>(chairman, async s => await s.ApproveAsync(requestId, (await s.GetAsync(requestId, _cancellation)).RowVersion, approvalNo, _cancellation));
            await EnterMakeUpMarkAsync(teachers, id, missed.AssessmentId, lockOn);
        }
    }

    private async Task EnterMakeUpMarkAsync(Dictionary<string, Actor> teachers, string studentId, int assessmentId, DateOnly lockOn)
    {
        _clock.Set(lockOn.AddDays(-10), 17);
        foreach (var teacher in teachers.Values)
            foreach (var offering in (await GetAsync<IInCourseMarkService, MyMarkingDto>(teacher, s => s.GetMineAsync(null, _cancellation))).Offerings)
                if ((await ReadMarksAsync(teacher, offering.OfferingId)).Parts.SelectMany(p => p.Assessments).FirstOrDefault(a => a.Id == assessmentId && a.CannotEnter is null) is { } test)
                {
                    await RunAsync<IInCourseMarkService>(teacher, async s =>
                    {
                        var key = new AssessmentKey(offering.OfferingId, test.Part, test.Id);
                        var sheet = await s.GetSheetAsync(key, _cancellation);
                        await s.SaveMarksAsync(new SaveMarksRequest(key, sheet.Assessment.RowVersion,
                            [.. sheet.Students.Select(r => r.StudentId == studentId ? new MarkEntry(studentId, 14.5m, false) : new MarkEntry(r.StudentId, r.Marks, r.IsAbsent))]), _cancellation);
                    });
                    return;
                }
    }
}
