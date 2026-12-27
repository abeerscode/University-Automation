using System.Globalization;
using Microsoft.EntityFrameworkCore;
using UA.DataAccess.Interface.Common;
using UA.Entities.Academics;
using UA.Entities.Administration;

namespace UA.Facade.Implementation.Academics;

/// <summary>
/// What a change of a curriculum version does to its objectives and outcomes (FR-ACA-03). Nothing is saved here: the
/// calling service saves its whole action once (SR-12).
/// </summary>
internal sealed class OutcomeLines(
    IDraftLineRepository<ProgramObjective> objectives, IDraftLineRepository<ProgramOutcome> programOutcomes,
    IDraftLineRepository<CourseOutcome> courseOutcomes, IDraftLineRepository<CourseOutcomeMap> maps, IRepository<AuditEntry> auditEntries)
{
    /// <summary>Gives a new draft the active objectives, outcomes and mappings of the version it is copied from.</summary>
    /// <param name="courseCopies">The new course for the ID of each course of the source.</param>
    public async Task CopyAsync(
        int sourceVersionId, CurriculumVersion draft, IReadOnlyDictionary<int, CurriculumCourse> courseCopies, CancellationToken cancellationToken)
    {
        foreach (var source in await objectives.Query().AsNoTracking().Where(o => o.CurriculumVersionId == sourceVersionId && o.IsActive).ToListAsync(cancellationToken))
            await objectives.AddAsync(new ProgramObjective
            {
                CurriculumVersion = draft, ObjectiveNo = source.ObjectiveNo, Description = source.Description
            }, cancellationToken);

        var outcomeCopies = new Dictionary<int, ProgramOutcome>();
        foreach (var source in await programOutcomes.Query().AsNoTracking().Where(o => o.CurriculumVersionId == sourceVersionId && o.IsActive).ToListAsync(cancellationToken))
        {
            var copy = new ProgramOutcome
            {
                CurriculumVersion = draft, OutcomeNo = source.OutcomeNo, Title = source.Title, Description = source.Description
            };
            outcomeCopies.Add(source.Id, copy);
            await programOutcomes.AddAsync(copy, cancellationToken);
        }

        var lineIds = courseCopies.Keys.ToList();
        var sources = await courseOutcomes.Query().AsNoTracking().Where(o => lineIds.Contains(o.CurriculumCourseId) && o.IsActive).ToListAsync(cancellationToken);
        var sourceIds = sources.Select(o => o.Id).ToList();
        var sourceMaps = await maps.Query().AsNoTracking().Where(m => sourceIds.Contains(m.CourseOutcomeId) && m.IsActive).ToListAsync(cancellationToken);
        foreach (var source in sources)
        {
            var copy = new CourseOutcome
            {
                CurriculumCourse = courseCopies[source.CurriculumCourseId], OutcomeNo = source.OutcomeNo, Description = source.Description
            };
            await courseOutcomes.AddAsync(copy, cancellationToken);
            foreach (var map in sourceMaps.Where(m => m.CourseOutcomeId == source.Id && outcomeCopies.ContainsKey(m.ProgramOutcomeId)))
                await maps.AddAsync(new CourseOutcomeMap
                {
                    CourseOutcome = copy, ProgramOutcome = outcomeCopies[map.ProgramOutcomeId], Strength = map.Strength
                }, cancellationToken);
        }
    }

    /// <summary>Removes the outcomes of a course that leaves a draft.</summary>
    public async Task RemoveOfCourseAsync(int lineId, CancellationToken cancellationToken)
    {
        var outcomes = await courseOutcomes.Query().Where(o => o.CurriculumCourseId == lineId).ToListAsync(cancellationToken);
        var ids = outcomes.Select(o => o.Id).ToList();
        foreach (var map in await maps.Query().Where(m => ids.Contains(m.CourseOutcomeId)).ToListAsync(cancellationToken))
            maps.Remove(map);
        foreach (var outcome in outcomes)
            courseOutcomes.Remove(outcome);
    }

    /// <summary>
    /// Everyone who wrote an objective, an outcome or a mapping of the version (BR-43): the present authors, and the earlier
    /// ones that the audit log knows by the version, the course or the outcome that each entry names.
    /// </summary>
    public async Task<IReadOnlyList<int?>> FindAuthorsAsync(int versionId, IReadOnlyCollection<int> lineIds, CancellationToken cancellationToken)
    {
        var present = await objectives.Query().AsNoTracking().Where(o => o.CurriculumVersionId == versionId)
            .Select(o => new { o.CreatedBy, o.UpdatedBy }).ToListAsync(cancellationToken);
        present.AddRange(await programOutcomes.Query().AsNoTracking().Where(o => o.CurriculumVersionId == versionId)
            .Select(o => new { o.CreatedBy, o.UpdatedBy }).ToListAsync(cancellationToken));
        var ofCourses = await courseOutcomes.Query().AsNoTracking().Where(o => lineIds.Contains(o.CurriculumCourseId))
            .Select(o => new { o.Id, o.CreatedBy, o.UpdatedBy }).ToListAsync(cancellationToken);
        var outcomeIds = ofCourses.Select(o => o.Id).ToList();
        present.AddRange(ofCourses.Select(o => new { o.CreatedBy, o.UpdatedBy }));
        present.AddRange(await maps.Query().AsNoTracking().Where(m => outcomeIds.Contains(m.CourseOutcomeId))
            .Select(m => new { m.CreatedBy, m.UpdatedBy }).ToListAsync(cancellationToken));

        var versionKey = Key(versionId);
        var lineKeys = lineIds.Select(Key).ToList();
        var outcomeKeys = outcomeIds.Select(Key).ToList();
        var audited = await auditEntries.Query().AsNoTracking()
            .Where(e =>
                ((e.EntityName == "aca.ProgramObjective" || e.EntityName == "aca.ProgramOutcome")
                    && e.Changes.Any(c => c.FieldName == nameof(ProgramOutcome.CurriculumVersionId) && c.NewValue == versionKey))
                || (e.EntityName == "aca.CourseOutcome"
                    && e.Changes.Any(c => c.FieldName == nameof(CourseOutcome.CurriculumCourseId) && lineKeys.Contains(c.NewValue!)))
                || (e.EntityName == "aca.CourseOutcomeMap"
                    && e.Changes.Any(c => c.FieldName == nameof(CourseOutcomeMap.CourseOutcomeId) && outcomeKeys.Contains(c.NewValue!))))
            .Select(e => e.UserAccountId).Distinct().ToListAsync(cancellationToken);
        return [.. present.SelectMany(p => new[] { p.CreatedBy, p.UpdatedBy }).Concat(audited).Distinct()];
    }

    private static string Key(int id) => id.ToString(CultureInfo.InvariantCulture);
}
