namespace UA.Facade.DTO.Common;

/// <param name="Text">Part of the reference number, subject or approver.</param>
/// <param name="TypeCode">A code of the approval type; null for all.</param>
/// <param name="PageNumber">1 for the first page.</param>
public sealed record ApprovalSearchRequest(string? Text, string? TypeCode, int PageNumber);

public sealed record ApprovalListItemDto(
    int Id, string ReferenceNo, string TypeName, string BodyName, string? DepartmentName, DateOnly DecisionDate, string Subject,
    bool IsCurrent);

/// <param name="ReplacedBy">The record that corrected this one.</param>
/// <param name="Replaces">The wrong record that this one corrects.</param>
/// <param name="Uses">What the decision authorises, also through the wrong records that this one corrects.</param>
/// <param name="Scope">University, SelectedDepartments or OwnDepartment; null in records made before SEC1a.</param>
/// <param name="ScopeText">For whom the decision counts, in words.</param>
/// <param name="DepartmentIds">The departments named, for SelectedDepartments.</param>
/// <param name="Lines">The persons and roles an order names (Q-10).</param>
public sealed record ApprovalDetailsDto(
    ApprovalListItemDto Record, string TypeCode, string BodyCode, int? DepartmentId, string? ApproverName, string? CorrectionReason,
    bool HasScan, string RecordedBy, DateTimeOffset RecordedAt, ApprovalLinkDto? Replaces, ApprovalLinkDto? ReplacedBy,
    IReadOnlyList<string> Uses, string? Scope, string ScopeText, IReadOnlyList<int> DepartmentIds, IReadOnlyList<ApprovalLineDto> Lines);

/// <param name="Use">What was given by the line, or "Not used yet".</param>
public sealed record ApprovalLineDto(
    string UserName, string PersonName, string RoleCode, string RoleName, int? DepartmentId, string? DepartmentName, string Use);

public sealed record ApprovalLinkDto(int Id, string ReferenceNo);

/// <param name="ReferenceNo">DEPT-TYPE-YYYY-NNNN, as written on the paper (BR-41).</param>
/// <param name="BodyCode">The body or office that decided.</param>
/// <param name="DepartmentId">Required when the body is departmental, otherwise null.</param>
/// <param name="ApproverName">The person who signed, when known.</param>
/// <param name="Scan">An optional copy of the paper.</param>
/// <param name="Scope">For a body of the whole university: University or SelectedDepartments (Q-11).</param>
/// <param name="DepartmentIds">The departments named, for SelectedDepartments.</param>
/// <param name="Lines">For an order of the type ROLE or ACT: who receives which role (Q-10).</param>
public sealed record ApprovalRequest(
    string ReferenceNo, string TypeCode, string BodyCode, int? DepartmentId, string? ApproverName, DateOnly DecisionDate,
    string Subject, FileUpload? Scan, string? Scope = null, IReadOnlyList<int>? DepartmentIds = null,
    IReadOnlyList<ApprovalLineRequest>? Lines = null);

/// <param name="UserName">The account of the person; it must exist before the order is recorded.</param>
public sealed record ApprovalLineRequest(string UserName, string RoleCode, int? DepartmentId);

/// <summary>What the user may choose when recording a decision: a department role only its own departments.</summary>
/// <param name="OrderRoles">The roles an order may name: the privileged roles and the acting offices.</param>
public sealed record ApprovalChoicesDto(
    IReadOnlyList<ApprovalTypeDto> Types, IReadOnlyList<ApprovingBodyDto> Bodies, IReadOnlyList<DepartmentDto> Departments,
    IReadOnlyList<RoleDto> OrderRoles);

public sealed record ApprovalTypeDto(string Code, string Name);

public sealed record ApprovingBodyDto(string Code, string Name, bool IsDepartmental);
