using UA.Facade.DTO.Academics;
using UA.Facade.DTO.Common;
using UA.Framework.Common;

namespace UA.Facade.Interface.Academics;

/// <summary>The classes of the offerings and their attendance (FR-ACA-12, BR-10, FR-FAC-08).</summary>
/// <remarks>A teacher reaches only the offerings with a current assignment, the Chairman only those of the own department.</remarks>
public interface IClassService
{
    /// <summary>The offerings of the signed-in teacher.</summary>
    Task<MyClassesDto> GetMineAsync(int? termId, CancellationToken cancellationToken = default);

    /// <summary>The classes of an offering, the latest first: due by the routine, recorded, cancelled and make-up.</summary>
    Task<OfferingClassesDto> ListAsync(int offeringId, int pageNumber, CancellationToken cancellationToken = default);

    Task<ClassSheetDto> GetAsync(ClassKey key, CancellationToken cancellationToken = default);

    /// <summary>Records or changes the attendance of a class.</summary>
    /// <exception cref="Framework.Exceptions.BusinessRuleException">The class cannot be recorded, or not by this person any more.</exception>
    Task SaveAsync(SaveAttendanceRequest request, CancellationToken cancellationToken = default);

    /// <summary>A cancelled class is not counted as held (BR-10).</summary>
    Task CancelAsync(ClassKey key, string rowVersion, string reason, CancellationToken cancellationToken = default);

    Task<MakeUpFormDto> GetMakeUpFormAsync(int offeringId, CancellationToken cancellationToken = default);

    /// <returns>The clashes, in words: then nothing is saved, unless the request accepts them.</returns>
    Task<IReadOnlyList<string>> PlanMakeUpAsync(MakeUpRequest request, CancellationToken cancellationToken = default);

    /// <summary>UI-29: null for a user who teaches nothing now.</summary>
    Task<IReadOnlyList<ClassToRecordDto>?> FindToRecordAsync(CancellationToken cancellationToken = default);
}

/// <summary>Attendance per course, average and standing (FR-ACA-14, FR-ACA-15, FR-ACA-17, BR-11, BR-12).</summary>
public interface IAttendanceService
{
    Task<AttendancePageDto> SearchAsync(AttendanceRequest request, CancellationToken cancellationToken = default);

    Task<FileDownload> ExportAsync(AttendanceRequest request, ExportFormat format, CancellationToken cancellationToken = default);

    /// <summary>FR-FAC-10: the attendance of the section that the user mentors.</summary>
    Task<MyMentoredAttendanceDto> GetMentoredAsync(int? sectionId, int? termId, int pageNumber, CancellationToken cancellationToken = default);

    /// <summary>The own attendance; null when the account belongs to no student.</summary>
    Task<MyAttendanceDto?> GetMineAsync(int? termId, CancellationToken cancellationToken = default);

    /// <summary>UI-29: the students of the mentored sections below the collegiate percentage. Null for a user who mentors nobody.</summary>
    Task<int?> CountLowAsync(CancellationToken cancellationToken = default);

    /// <summary>UI-30: the standings of the present semester in the department. Null for who is no Chairman or Coordinator.</summary>
    Task<StandingCountsDto?> CountInDepartmentAsync(CancellationToken cancellationToken = default);
}

/// <summary>FR-ACA-14: fixes the standing on the day after the attendance lock.</summary>
public interface IAttendanceLockService
{
    /// <returns>How many students got their standing.</returns>
    Task<int> RunAsync(CancellationToken cancellationToken = default);
}

/// <summary>FR-ACA-13: days excused on a medical certificate.</summary>
public interface IExcusedAbsenceService
{
    /// <param name="state">Null for all.</param>
    Task<PagedResult<ExcusedAbsenceDto>> ListAsync(string? state, int pageNumber, CancellationToken cancellationToken = default);

    Task<ExcusedAbsenceDto> GetAsync(int id, CancellationToken cancellationToken = default);

    Task<int> RequestAsync(ExcuseRequest request, FileUpload certificate, CancellationToken cancellationToken = default);

    Task WithdrawAsync(int id, string rowVersion, CancellationToken cancellationToken = default);

    /// <param name="approvalNo">The number of the written approval (BR-41).</param>
    Task ApproveAsync(int id, string rowVersion, string approvalNo, CancellationToken cancellationToken = default);

    Task RefuseAsync(int id, string rowVersion, string reason, CancellationToken cancellationToken = default);

    /// <summary>Takes a wrong approval back.</summary>
    Task RevokeAsync(int id, string rowVersion, string reason, CancellationToken cancellationToken = default);

    /// <summary>Each opening is logged (NFR-PRV-01).</summary>
    Task<FileDownload> OpenCertificateAsync(int id, CancellationToken cancellationToken = default);

    /// <summary>For the dashboard: null for a user who does not decide.</summary>
    Task<int?> CountWaitingAsync(CancellationToken cancellationToken = default);
}

/// <summary>The attendance marks scale of a department, in versions (FR-ACA-15, BR-12, SR-03).</summary>
public interface IAttendanceScaleService
{
    Task<IReadOnlyList<AttendanceScaleDto>> ListAsync(CancellationToken cancellationToken = default);

    /// <returns>The first day of the new version.</returns>
    Task<DateOnly> SaveAsync(int departmentId, int versionNo, decimal maximum, IReadOnlyCollection<ScaleBandDto> bands, string reason, CancellationToken cancellationToken = default);
}
