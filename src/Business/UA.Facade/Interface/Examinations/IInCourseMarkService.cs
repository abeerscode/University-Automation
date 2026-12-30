using UA.Facade.DTO.Common;
using UA.Facade.DTO.Examinations;
using UA.Framework.Common;

namespace UA.Facade.Interface.Examinations;

/// <summary>FR-EXM-12, FR-FAC-08: a teacher enters the in-course marks of the own courses, on the screen or from a file.</summary>
public interface IInCourseMarkService
{
    Task<MyMarkingDto> GetMineAsync(int? termId, CancellationToken cancellationToken = default);

    /// <summary>The tests and the marks of the whole class.</summary>
    Task<MarkingCourseDto> GetCourseAsync(int offeringId, CancellationToken cancellationToken = default);

    Task<MarkSheetDto> GetSheetAsync(AssessmentKey key, CancellationToken cancellationToken = default);

    /// <summary>Every student of the class list needs a mark or "absent".</summary>
    Task SaveMarksAsync(SaveMarksRequest request, CancellationToken cancellationToken = default);

    /// <summary>Adds a class test, or changes its kind, day or highest marks.</summary>
    Task SaveTestAsync(SaveTestRequest request, CancellationToken cancellationToken = default);

    /// <summary>Takes out a test that was entered by mistake and has no mark.</summary>
    Task CancelTestAsync(int offeringId, int assessmentId, string rowVersion, CancellationToken cancellationToken = default);

    /// <summary>The class list as an Excel file, to be filled in and imported.</summary>
    Task<FileDownload> GetTemplateAsync(AssessmentKey key, CancellationToken cancellationToken = default);

    Task<MarkImportDto> ImportAsync(AssessmentKey key, string rowVersion, FileUpload file, CancellationToken cancellationToken = default);

    /// <summary>The marks of held tests that the signed-in teacher still has to enter; null for somebody who teaches nothing.</summary>
    Task<int?> CountMissingAsync(CancellationToken cancellationToken = default);
}

/// <summary>FR-EXM-12, UR-10: a student sees the own marks once they are entered.</summary>
public interface IMyMarksService
{
    /// <summary>Null for an account without a student.</summary>
    Task<MyMarksDto?> GetAsync(int? termId, CancellationToken cancellationToken = default);
}

/// <summary>BR-16, UR-20, UR-23: the Coordinator asks for a make-up test, the Chairman decides.</summary>
public interface IMakeUpTestService
{
    Task<PagedResult<MakeUpTestDto>> ListAsync(string? state, int pageNumber, CancellationToken cancellationToken = default);

    Task<MakeUpTestDto> GetAsync(int id, CancellationToken cancellationToken = default);

    /// <summary>The tests of the running semester that the student missed, without the courses that have a make-up test already.</summary>
    Task<MissedTestsDto> FindMissedAsync(string studentId, CancellationToken cancellationToken = default);

    Task<int> RequestAsync(RequestMakeUpRequest request, CancellationToken cancellationToken = default);

    Task ApproveAsync(int id, string rowVersion, string approvalNo, CancellationToken cancellationToken = default);

    Task RefuseAsync(int id, string rowVersion, string reason, CancellationToken cancellationToken = default);

    Task<FileDownload> OpenEvidenceAsync(int id, CancellationToken cancellationToken = default);

    /// <summary>The requests that wait for the signed-in Chairman; null for everybody else.</summary>
    Task<int?> CountWaitingAsync(CancellationToken cancellationToken = default);
}
