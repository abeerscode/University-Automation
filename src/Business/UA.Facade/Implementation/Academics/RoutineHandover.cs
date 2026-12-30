using Microsoft.EntityFrameworkCore;
using UA.DataAccess.Interface.Common;
using UA.Entities.Academics;
using UA.Entities.Academics.Enums;
using UA.Framework.Time;

namespace UA.Facade.Implementation.Academics;

/// <summary>
/// ACA2, RoutineSlot: a weekly class belongs to a teacher of the offering. When one leaves it, the successor takes over the weekly classes and the
/// planned make-up classes from that day. The caller saves, so that it happens in one step with the reassignment (SR-12).
/// </summary>
internal sealed class RoutineHandover(IRepository<RoutineSlot> slots, IRepository<ClassSession> classes, RoutineBook book, IClock clock)
{
    /// <param name="currentTeacherIds">Who teaches the offering now; the classes of anybody else move.</param>
    /// <param name="toFacultyId">Who takes them over.</param>
    public async Task MoveAsync(int offeringId, IReadOnlyCollection<int> currentTeacherIds, int toFacultyId, CancellationToken cancellationToken)
    {
        var today = clock.Today;
        var held = await slots.Query().Include(s => s.ClassRoutine).Where(s => s.OfferingId == offeringId && !currentTeacherIds.Contains(s.FacultyId) && s.CancelledAt == null
            && (s.EffectiveTo == null || s.EffectiveTo >= today)).ToListAsync(cancellationToken);
        var changed = new List<RoutineSlot>();
        foreach (var slot in held)
        {
            // A class of today that is recorded already stays with the person who held it. Nobody holds a class ahead.
            var recorded = await classes.Query().Where(c => c.RoutineSlotId == slot.Id && c.ClassDate >= today).ToListAsync(cancellationToken);
            var from = recorded.Exists(c => c.ClassDate == today && c.Status == ClassStatus.Held) ? today.AddDays(1) : today;
            if (slot.EffectiveTo < from)
                continue;
            var successor = new RoutineSlot
            {
                ClassRoutineId = slot.ClassRoutineId, AcademicTermId = slot.AcademicTermId, OfferingId = offeringId, FacultyId = toFacultyId,
                RoomId = slot.RoomId, DayOfWeek = slot.DayOfWeek, FirstPeriodId = slot.FirstPeriodId, LastPeriodId = slot.LastPeriodId,
                EffectiveFrom = slot.EffectiveFrom > from ? slot.EffectiveFrom : from, EffectiveTo = slot.EffectiveTo
            };
            await slots.AddAsync(successor, cancellationToken);
            changed.Add(slot);
            foreach (var ahead in recorded.Where(c => c.ClassDate >= from)) // cancelled ahead, and stays cancelled
                (ahead.RoutineSlot, ahead.FacultyId) = (successor, toFacultyId);
            if (slot.EffectiveFrom >= from)
                slot.CancelledAt = clock.Now;
            else
                slot.EffectiveTo = from.AddDays(-1);
        }

        foreach (var group in changed.GroupBy(s => s.ClassRoutineId))
            await book.ChangeAsync(group.First().ClassRoutine, [.. group.Select(s => s.FacultyId), toFacultyId], cancellationToken);

        foreach (var makeUp in await classes.Query().Where(c => c.OfferingId == offeringId && !currentTeacherIds.Contains(c.FacultyId)
            && c.Status == ClassStatus.Planned && c.ClassDate >= today).ToListAsync(cancellationToken))
            makeUp.FacultyId = toFacultyId;
    }
}
