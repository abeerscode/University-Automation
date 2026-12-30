using UA.Facade.DTO.Academics;
using UA.Facade.DTO.Faculty;
using UA.Facade.Interface.Academics;
using UA.Facade.Interface.Faculty;

namespace UA.Web.UI.Tests.DemoData;

/// <summary>Who teaches what, and who follows which section (FR-FAC-05, FR-FAC-09, FR-FAC-10).</summary>
internal sealed partial class DemoDataFiller
{
    /// <summary>
    /// The first course of a semester goes to a teacher of another department, the second is shared by two, the third got a new teacher, and
    /// the last one waits, so that every state can be seen.
    /// </summary>
    private async Task AddTeachersAsync()
    {
        foreach (var department in _departments.Keys.Where(DemoCurricula.All.ContainsKey))
        {
            var coordinator = await AsAsync(DemoPeople.CoordinatorOf(department));
            foreach (var term in (await GetAsync<IOfferingService, IReadOnlyList<OfferingTermDto>>(coordinator, s => s.GetTermsAsync(_cancellation))).Where(t => t.IsOpen))
            {
                var offerings = await AllAsync<IOfferingTeacherService, OfferingTeacherListItemDto>(coordinator, async (s, page) =>
                    (await s.SearchAsync(new OfferingTeacherSearchRequest(term.Id, null, null, null, false, page), _cancellation)).Page);
                if (offerings.Any(o => o.Teachers.Count > 0))
                    continue;
                foreach (var (index, offering) in offerings.SkipLast(1).Index())
                    await AssignTeachersAsync(coordinator, department, offering.OfferingId, index);
            }
        }
    }

    private async Task AssignTeachersAsync(Actor coordinator, string department, int offeringId, int index)
    {
        var choices = await GetAsync<IOfferingTeacherService, IReadOnlyList<TeacherChoiceDto>>(coordinator, s => s.GetChoicesAsync(offeringId, _cancellation));
        var (own, others) = (choices.Where(c => c.DepartmentCode == department).ToList(), choices.Where(c => c.DepartmentCode != department).ToList());
        var first = index == 0 ? others[_departments[department] % others.Count] : own[index % own.Count];
        await RunAsync<IOfferingTeacherService>(coordinator, async s => await s.AssignAsync(new AssignTeacherRequest(
            offeringId, (await s.GetAsync(offeringId, _cancellation)).RowVersion, first.FacultyId, new Dictionary<string, int>(), null), _cancellation));
        var second = own.First(c => c.FacultyId != first.FacultyId);
        if (index == 1)
            await RunAsync<IOfferingTeacherService>(coordinator, async s =>
            {
                var offering = await s.GetAsync(offeringId, _cancellation);
                await s.AssignAsync(new AssignTeacherRequest(offeringId, offering.RowVersion, second.FacultyId, offering.Parts.Index()
                    .ToDictionary(p => p.Item.Key, p => p.Index % 2 == 0 ? first.FacultyId : second.FacultyId), null), _cancellation);
            });
        else if (index == 2)
            await RunAsync<IOfferingTeacherService>(coordinator, async s =>
            {
                var offering = await s.GetAsync(offeringId, _cancellation);
                await s.ReplaceAsync(new ReplaceTeacherRequest(offering.Current[0].AssignmentId, offering.RowVersion, second.FacultyId,
                    "The class times clash with the laboratory classes of the first teacher", null), _cancellation);
            });
    }

    /// <summary>Every section gets a mentor, except the last one of each department.</summary>
    private async Task AddMentorsAsync()
    {
        foreach (var department in _departments.Keys.Where(DemoCurricula.All.ContainsKey))
        {
            var coordinator = await AsAsync(DemoPeople.CoordinatorOf(department));
            var sections = await AllAsync<IMentorService, SectionMentorDto>(coordinator, (s, page) => s.ListAsync(page, _cancellation));
            if (sections.Any(s => s.MentorName is not null))
                continue;
            foreach (var (index, section) in sections.OrderBy(s => s.AdmissionYear).ThenBy(s => s.SectionName).SkipLast(1).Index())
                await RunAsync<IMentorService>(coordinator, async s =>
                {
                    var mentor = await s.GetAsync(section.SectionId, _cancellation);
                    await s.AssignAsync(section.SectionId, mentor.Section.RowVersion, mentor.Choices[index % mentor.Choices.Count].FacultyId, null, _cancellation);
                });
        }
    }
}
