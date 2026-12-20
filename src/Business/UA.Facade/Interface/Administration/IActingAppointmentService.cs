using UA.Facade.DTO.Administration;
using UA.Framework.Common;

namespace UA.Facade.Interface.Administration;

/// <summary>
/// Acting appointments (FR-SEC-05). The person signs in with their own account and has the role from the first to the last
/// day; nobody has to end it. What they do through it is logged as "acting for".
/// </summary>
public interface IActingAppointmentService
{
    /// <summary>The latest first.</summary>
    Task<PagedResult<ActingAppointmentDto>> ListAsync(int pageNumber, CancellationToken cancellationToken = default);

    Task<ActingAppointmentDto> GetAsync(int id, CancellationToken cancellationToken = default);

    Task RecordAsync(NewActingAppointment request, CancellationToken cancellationToken = default);

    /// <summary>Ends the appointment at once, or cancels one that has not started.</summary>
    Task RevokeAsync(int id, string reason, CancellationToken cancellationToken = default);
}

/// <summary>Tells the acting user and the System Administrators when an appointment starts or ends (Section 12.2).</summary>
public interface IActingAppointmentNoticeService
{
    /// <summary>Queues the messages that are due. It may run as often as needed: nobody gets one twice.</summary>
    Task NotifyAsync(CancellationToken cancellationToken = default);
}
