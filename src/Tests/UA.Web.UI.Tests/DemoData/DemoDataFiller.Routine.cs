using UA.Facade.DTO.Academics;
using UA.Facade.Interface.Academics;

namespace UA.Web.UI.Tests.DemoData;

/// <summary>The class routines of the open semesters (FR-ACA-11).</summary>
internal sealed partial class DemoDataFiller
{
    private const int TheoryClassesPerWeek = 2;

    /// <summary>Every section gets its week. Of the coming semester the last section of each department stays a draft.</summary>
    private async Task AddRoutinesAsync()
    {
        var no = 0;
        foreach (var department in _departments.Keys.Where(DemoCurricula.All.ContainsKey))
        {
            var coordinator = await AsAsync(DemoPeople.CoordinatorOf(department));
            var terms = (await GetAsync<IRoutineService, RoutineListDto>(coordinator, s => s.ListAsync(null, null, 1, _cancellation))).Terms;
            foreach (var term in terms)
            {
                var sections = await AllAsync<IRoutineService, SectionRoutineDto>(coordinator, async (s, page) => (await s.ListAsync(term.Id, _departments[department], page, _cancellation)).Sections);
                foreach (var (index, section) in sections.Index())
                {
                    no++;
                    if (section.State == "None")
                        await AddRoutineAsync(coordinator, term.Id, section.SectionId, no, publishes: index < sections.Count - 1 || term.IsPresent);
                }
            }
        }
    }

    private async Task AddRoutineAsync(Actor coordinator, int termId, int sectionId, int no, bool publishes)
    {
        var routine = await GetAsync<IRoutineService, SectionRoutineDetailsDto>(coordinator, s => s.GetAsync(termId, sectionId, _cancellation));
        if (routine.TeachingFrom is not { } start)
            return;
        try
        {
            if (start <= _today)
                _clock.Set(start.AddDays(-3), 11); // prepared before the classes began
            var step = no;
            foreach (var course in routine.Courses.Where(c => c.Teachers.Count > 0))
                for (var i = 0; i < (course.Type == "Theory" ? TheoryClassesPerWeek : 1); i++)
                    step = await PlaceAsync(coordinator, termId, sectionId, course, no, step + 1);
            if (publishes)
                await RunAsync<IRoutineService>(coordinator, async s =>
                {
                    var clashes = await s.PublishAsync(termId, sectionId, (await s.GetAsync(termId, sectionId, _cancellation)).RowVersion, [], _cancellation);
                    if (clashes.Count > 0)
                        throw new InvalidOperationException(string.Join(" ", clashes));
                });
        }
        finally
        {
            _clock.Reset();
        }
    }

    /// <summary>Tries one place of the week after the other until the class clashes with no other.</summary>
    /// <returns>The place that was free.</returns>
    private async Task<int> PlaceAsync(Actor coordinator, int termId, int sectionId, RoutineCourseDto course, int no, int step)
    {
        const int workingDays = 5; // Sunday to Thursday
        var form = await GetAsync<IRoutineService, RoutineSlotFormDto>(coordinator, s => s.GetFormAsync(termId, sectionId, course.OfferingId, null, _cancellation));
        var isTheory = course.Type == "Theory";
        List<RoomChoiceDto> rooms = [.. form.Rooms.Where(r => r.Type == (isTheory ? "Classroom" : "Laboratory"))];
        var places = workingDays * form.Periods.Count;
        for (var i = step; i < step + places * rooms.Count; i++)
        {
            var period = form.Periods[i / workingDays % form.Periods.Count];
            var room = rooms[(no + (i - step) / places + (isTheory ? 0 : i)) % rooms.Count];
            var clashes = await GetAsync<IRoutineService, IReadOnlyList<string>>(coordinator, s => s.SaveSlotAsync(new SaveRoutineSlotRequest(termId, sectionId, course.OfferingId, null, form.Routine.RowVersion,
                new RoutineSlotValues(form.Teachers[i % form.Teachers.Count].Id, room.Id, (DayOfWeek)(i % workingDays), period.Id, null, null), []), _cancellation));
            if (clashes.Count == 0)
                return i;
        }

        throw new InvalidOperationException($"No free place in the week for {course.Code}.");
    }
}
