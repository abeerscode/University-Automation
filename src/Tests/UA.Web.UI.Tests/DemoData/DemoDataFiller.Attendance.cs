using System.Globalization;
using SkiaSharp;
using UA.Facade.DTO.Academics;
using UA.Facade.DTO.Common;
using UA.Facade.Interface.Academics;
using UA.Framework.Constants;

namespace UA.Web.UI.Tests.DemoData;

/// <summary>The classes of the semester that has ended, their attendance and the standings (FR-ACA-12 to FR-ACA-15).</summary>
internal sealed partial class DemoDataFiller
{
    /// <summary>A few classes of every course are enough to see how it works.</summary>
    private const int ClassesPerOffering = 4;
    private const string Ill = "Tasfia Nawar";

    /// <summary>Absent in every so-many-th class: about 67% is non-collegiate, 50% is dis-collegiate. All others miss a class now and then.</summary>
    private static readonly Dictionary<string, int> OftenAbsent = new(StringComparer.Ordinal) { ["Rifat Mahmud"] = 3, ["Pritom Barua"] = 3, ["Shuvo Mondal"] = 3, ["Tanjila Akter"] = 2 };

    /// <summary>Every class is recorded on its own day by its teacher, as in <see cref="AddRegistrationsAsync"/>. After the lock the standings are fixed.</summary>
    private async Task AddAttendanceAsync()
    {
        // The roles of the sample accounts start today, so they are read before the clock goes back.
        var teachers = new Dictionary<string, Actor>();
        foreach (var person in DemoPeople.All.Where(p => p.FacultyType is not null))
            teachers.Add(person.UserName, await AsAsync(person.UserName));
        var year = await FirstBatchYearAsync();
        var first = await GetAsync<IClassService, MyClassesDto>(teachers[DemoPeople.ChairmanOf("CSE")], s => s.GetMineAsync(null, _cancellation));
        if (first.LockOn is not { } lockOn || !first.IsLocked)
            return; // the teachers record the classes of a running semester themselves
        try
        {
            var isNew = false;
            foreach (var teacher in teachers.Values)
                isNew |= await RecordClassesAsync(teacher, lockOn);
            if (!isNew)
                return;
            await AddMakeUpClassAsync(teachers["ashraful.kabir"], lockOn);
            await AddExcusedAbsenceAsync(teachers, year, lockOn);
            _clock.Set(lockOn.AddDays(1), 1);
            await GetAsync<IAttendanceLockService, int>(null, s => s.RunAsync(_cancellation));
        }
        finally
        {
            _clock.Reset();
        }
    }

    /// <returns>False when the teacher has recorded classes already, or teaches nobody.</returns>
    private async Task<bool> RecordClassesAsync(Actor teacher, DateOnly lockOn)
    {
        _clock.Set(lockOn, 20);
        var mine = await GetAsync<IClassService, MyClassesDto>(teacher, s => s.GetMineAsync(null, _cancellation));
        var offerings = mine.Offerings.Where(o => o.Students > 0 && o.Held == 0).Select(o => o.OfferingId).ToHashSet();
        if (offerings.Count == 0)
            return false;
        var due = await GetAsync<IClassService, IReadOnlyList<ClassToRecordDto>?>(teacher, s => s.FindToRecordAsync(_cancellation)) ?? [];
        foreach (var classes in due.Where(c => offerings.Contains(c.Key.OfferingId)).GroupBy(c => c.Key.OfferingId).Select(g => g.ToList()))
        {
            var count = Math.Min(ClassesPerOffering, classes.Count);
            for (var i = 0; i < count; i++)
                await RecordClassAsync(teacher, classes[i * classes.Count / count], i);
        }

        return true;
    }

    private async Task RecordClassAsync(Actor teacher, ClassToRecordDto due, int no)
    {
        _clock.Set(due.Date, 20);
        await RunAsync<IClassService>(teacher, async s =>
        {
            var sheet = await s.GetAsync(due.Key, _cancellation);
            if (sheet.CannotRecord is null)
                await s.SaveAsync(new SaveAttendanceRequest(due.Key, sheet.RowVersion, sheet.Students.ToDictionary(l => l.LineId, l => StatusOf(l, due, no)), null), _cancellation);
        });
    }

    private static string StatusOf(ClassStudentDto student, ClassToRecordDto due, int no)
    {
        var course = due.Key.OfferingId;
        if (student.Name == Ill && due.Date.Month == 9 && due.Date.Day is >= 13 and <= 26)
            return "Absent";
        if (OftenAbsent.TryGetValue(student.Name, out var every))
            return (no + course) % every == 0 ? "Absent" : "Present";
        return (((no * 5) + (course * 3) + student.LineId) % 17) switch { 0 => "Absent", 1 or 2 => "Late", _ => "Present" };
    }

    /// <summary>A class that could not be held and its make-up class on a free Saturday.</summary>
    private async Task AddMakeUpClassAsync(Actor teacher, DateOnly lockOn)
    {
        const int daysBefore = 40;
        _clock.Set(lockOn, 20);
        var withStudents = (await GetAsync<IClassService, MyClassesDto>(teacher, s => s.GetMineAsync(null, _cancellation))).Offerings.Where(o => o.Students > 0).Select(o => o.OfferingId).ToHashSet();
        var due = await GetAsync<IClassService, IReadOnlyList<ClassToRecordDto>?>(teacher, s => s.FindToRecordAsync(_cancellation)) ?? [];
        if (due.FirstOrDefault(c => withStudents.Contains(c.Key.OfferingId) && c.Date >= lockOn.AddDays(-daysBefore)) is not { } missed)
            return;
        _clock.Set(missed.Date.AddDays(-1), 16);
        await RunAsync<IClassService>(teacher, s => s.CancelAsync(missed.Key, "", "The classroom has no electricity on this day because of repair work.", _cancellation));
        var saturday = missed.Date.AddDays(((int)DayOfWeek.Saturday - (int)missed.Date.DayOfWeek + 7) % 7 + 7);
        await RunAsync<IClassService>(teacher, async s =>
        {
            var form = await s.GetMakeUpFormAsync(missed.Key.OfferingId, _cancellation);
            var room = form.Rooms.First(r => r.Type == "Classroom");
            var start = new TimeOnly(10, 0);
            await s.PlanMakeUpAsync(new MakeUpRequest(missed.Key.OfferingId, saturday, start, start.AddMinutes(form.Minutes), room.Id, form.Cancelled[0].Id, []), _cancellation);
        });
        _clock.Set(saturday, 20);
        due = await GetAsync<IClassService, IReadOnlyList<ClassToRecordDto>?>(teacher, s => s.FindToRecordAsync(_cancellation)) ?? [];
        await RecordClassAsync(teacher, due.Single(c => c.Key.SessionId is not null), no: 1);
    }

    /// <summary>FR-ACA-13: the Coordinator sends the certificate, the Chairman approves on paper.</summary>
    private async Task AddExcusedAbsenceAsync(Dictionary<string, Actor> teachers, int year, DateOnly lockOn)
    {
        var student = DemoStudents.All.Single(s => s.Name == Ill);
        var (from, to) = (new DateOnly(lockOn.Year, 9, 13), new DateOnly(lockOn.Year, 9, 26));
        if (from >= lockOn || from.AddMonths(2) < lockOn)
            return; // another semester
        var id = student.IdIn(year);
        _clock.Set(to.AddDays(2), 11);
        var requestId = await GetAsync<IExcusedAbsenceService, int>(teachers[DemoPeople.CoordinatorOf(student.Department)], s => s.RequestAsync(
            new ExcuseRequest(id, from, to, "Dr. Farhana Rahman, University Medical Centre", to.AddDays(1), null), new FileUpload("medical-certificate.png", DrawCertificate(student.Name, from, to)), _cancellation));
        _clock.Set(to.AddDays(3), 15);
        var chairman = teachers[DemoPeople.ChairmanOf(student.Department)];
        var approvalNo = await RecordDecisionAsync(chairman, ApprovingBodyCodes.DepartmentChairman, ApprovalTypeCodes.ExcusedAbsence, $"Excused absence of student {id} because of dengue fever", ownDepartment: student.Department);
        await RunAsync<IExcusedAbsenceService>(chairman, async s => await s.ApproveAsync(requestId, (await s.GetAsync(requestId, _cancellation)).RowVersion, approvalNo, _cancellation));
    }

    private static byte[] DrawCertificate(string name, DateOnly from, DateOnly to)
    {
        using var bitmap = new SKBitmap(900, 500);
        using var canvas = new SKCanvas(bitmap);
        using var font = new SKFont(SKTypeface.Default, 26);
        using var ink = new SKPaint { Color = SKColors.Black, IsAntialias = true };
        canvas.Clear(SKColors.White);
        string[] lines =
        [
            "Medical certificate (sample, not a real document)", "", $"Patient: {name}", "Illness: dengue fever",
            string.Create(CultureInfo.InvariantCulture, $"Rest advised: {from:d MMMM yyyy} to {to:d MMMM yyyy}"), "", "Endorsed: University Medical Centre"
        ];
        foreach (var (i, line) in lines.Index())
            canvas.DrawText(line, 60, 80 + (i * 50), font, ink);
        using var image = SKImage.FromBitmap(bitmap);
        using var data = image.Encode(SKEncodedImageFormat.Png, 90);
        return data.ToArray();
    }
}
