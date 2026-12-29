using Microsoft.EntityFrameworkCore;
using UA.DataAccess.Interface.Common;
using UA.Entities.Academics;
using UA.Entities.Students;
using UA.Entities.Students.Enums;
using UA.Facade.DTO.Students;
using UA.Facade.Interface.Common;
using UA.Facade.Rules.Students;
using UA.Framework.Constants;
using UA.Framework.Exceptions;

namespace UA.Facade.Implementation.Students;

/// <summary>BR-03: counts and takes the seats of the sections of a batch, for every service that places a student.</summary>
internal sealed class SectionSeatKeeper(
    IRepository<Student> students, IRepository<Section> sections, IRepository<Batch> batches, IConfigurationParameterService parameters)
{
    /// <summary>The sections of the batch with their seats, by name.</summary>
    public async Task<IReadOnlyList<SectionSeatsDto>> FindAsync(int batchId, int departmentId, CancellationToken cancellationToken)
    {
        var tolerance = await ToleranceAsync(departmentId, cancellationToken);
        var seated = await students.Query().Where(s => s.Section.BatchId == batchId && (s.Status == StudentStatus.Active || s.Status == StudentStatus.Suspended))
            .GroupBy(s => s.SectionId).Select(g => new { g.Key, Count = g.Count() }).ToDictionaryAsync(g => g.Key, g => g.Count, cancellationToken);
        var rows = await sections.Query().AsNoTracking().Where(s => s.BatchId == batchId).OrderBy(s => s.Name)
            .Select(s => new { s.Id, s.Name, s.Capacity }).ToListAsync(cancellationToken);
        return [.. rows.Select(s => new SectionSeatsDto(s.Id, s.Name, seated.GetValueOrDefault(s.Id), s.Capacity + tolerance))];
    }

    /// <summary>
    /// Checks the seat of one more student. The batch is read before the students are counted and written in the same save: whoever
    /// takes a seat after the count has changed the batch, so two changes at the same moment cannot both take the last seat (STU1).
    /// </summary>
    /// <exception cref="BusinessRuleException">The section is full.</exception>
    public async Task TakeAsync(Section section, int departmentId, string studentId, CancellationToken cancellationToken)
    {
        batches.Update(await batches.Query().SingleAsync(b => b.Id == section.BatchId, cancellationToken));
        var others = await students.Query().CountAsync(s => s.SectionId == section.Id && s.StudentId != studentId
            && (s.Status == StudentStatus.Active || s.Status == StudentStatus.Suspended), cancellationToken);
        if (SectionSeats.FindProblem(section.Name, section.Capacity, await ToleranceAsync(departmentId, cancellationToken), others + 1) is { } problem)
            throw new BusinessRuleException(SectionSeats.RuleId, problem);
    }

    private Task<int> ToleranceAsync(int departmentId, CancellationToken cancellationToken) =>
        parameters.GetIntAsync(ParameterCodes.SectionOverflowTolerance, departmentId, null, cancellationToken);
}
