namespace UA.Facade.DTO.Administration;

/// <param name="State">Upcoming, In force, Ended or Revoked.</param>
public sealed record ActingAppointmentDto(
    int Id, int UserId, string PersonName, string RoleName, string? DepartmentName, DateOnly StartDate, DateOnly EndDate,
    int ApprovalRecordId, string ReferenceNo, string State, bool CanBeRevoked, string? RevocationReason);

/// <param name="UserName">The account of the acting person.</param>
/// <param name="DepartmentId">Required for the Chairman, otherwise null.</param>
/// <param name="ReferenceNo">The approval record of the written order (BR-41).</param>
public sealed record NewActingAppointment(
    string UserName, string RoleCode, int? DepartmentId, DateOnly StartDate, DateOnly EndDate, string ReferenceNo);
