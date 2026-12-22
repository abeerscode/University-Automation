using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.ChangeTracking;
using Microsoft.EntityFrameworkCore.Diagnostics;
using UA.Entities.Academics;
using UA.Entities.Academics.Enums;
using UA.Entities.Common;

namespace UA.DataAccess.Data.Interceptors;

/// <summary>
/// Refuses to delete any row that is not an <see cref="ITemporaryRecord"/> (BR-42). The one exception is an
/// <see cref="IDraftLine"/> whose curriculum version or equivalence table is still a Draft (ACA1).
/// </summary>
internal sealed class NoHardDeleteInterceptor : SaveChangesInterceptor
{
    public override InterceptionResult<int> SavingChanges(DbContextEventData eventData, InterceptionResult<int> result)
    {
        foreach (var entry in ProtectedDeletes(eventData.Context))
        {
            if (DraftQuery(eventData.Context!, entry.Entity)?.SingleOrDefault() != true)
                throw Refusal(entry);
        }

        return base.SavingChanges(eventData, result);
    }

    public override async ValueTask<InterceptionResult<int>> SavingChangesAsync(
        DbContextEventData eventData, InterceptionResult<int> result, CancellationToken cancellationToken = default)
    {
        foreach (var entry in ProtectedDeletes(eventData.Context))
        {
            if (DraftQuery(eventData.Context!, entry.Entity) is not { } query || !await query.SingleOrDefaultAsync(cancellationToken))
                throw Refusal(entry);
        }

        return await base.SavingChangesAsync(eventData, result, cancellationToken);
    }

    private static List<EntityEntry> ProtectedDeletes(DbContext? context) =>
        context?.ChangeTracker.Entries().Where(e => e.State == EntityState.Deleted && e.Entity is not ITemporaryRecord).ToList() ?? [];

    /// <summary>
    /// True when the version or table of a draft line is still a Draft, read from the database as it was before this save;
    /// null for every other row, which is never deleted.
    /// </summary>
    private static IQueryable<bool>? DraftQuery(DbContext context, object entity) => entity switch
    {
        CurriculumCourse line => VersionIsDraft(context.Set<CurriculumVersion>().Where(v => v.Id == line.CurriculumVersionId)),
        ProgramObjective line => VersionIsDraft(context.Set<CurriculumVersion>().Where(v => v.Id == line.CurriculumVersionId)),
        ProgramOutcome line => VersionIsDraft(context.Set<CurriculumVersion>().Where(v => v.Id == line.CurriculumVersionId)),
        CoursePrerequisite line => VersionIsDraft(context.Set<CurriculumCourse>().Where(c => c.Id == line.CurriculumCourseId)
            .Select(c => c.CurriculumVersion)),
        CourseOutcome line => VersionIsDraft(context.Set<CurriculumCourse>().Where(c => c.Id == line.CurriculumCourseId)
            .Select(c => c.CurriculumVersion)),
        CourseOutcomeMap line => VersionIsDraft(context.Set<CourseOutcome>().Where(o => o.Id == line.CourseOutcomeId)
            .Select(o => o.CurriculumCourse.CurriculumVersion)),
        CourseEquivalence line => context.Set<CurriculumEquivalence>().Where(t => t.Id == line.CurriculumEquivalenceId)
            .Select(t => t.Status == EquivalenceStatus.Draft),
        _ => null
    };

    private static IQueryable<bool> VersionIsDraft(IQueryable<CurriculumVersion> versions) =>
        versions.Select(v => v.Status == CurriculumStatus.Draft);

    private static InvalidOperationException Refusal(EntityEntry entry) => new(entry.Entity is IDraftLine
        ? $"{entry.Metadata.DisplayName()} belongs to an approved curriculum or equivalence table and cannot be removed (BR-42). Make a new version instead."
        : $"{entry.Metadata.DisplayName()} is protected history and cannot be deleted (BR-42). Use a status, a version or a reversing entry.");
}
