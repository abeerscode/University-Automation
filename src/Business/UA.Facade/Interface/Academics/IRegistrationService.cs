using UA.Facade.DTO.Academics;
using UA.Facade.DTO.Common;

namespace UA.Facade.Interface.Academics;

/// <summary>The registrations of a semester for the offices (FR-ACA-08, FR-ACA-09).</summary>
/// <remarks>Every method throws <see cref="Framework.Exceptions.AccessDeniedException"/> outside the user's departments.</remarks>
public interface IRegistrationService
{
    /// <summary>In the present semester also the Active students without a registration.</summary>
    Task<RegistrationPageDto> SearchAsync(RegistrationSearchRequest request, CancellationToken cancellationToken = default);

    /// <exception cref="Framework.Exceptions.NotFoundException">There is no such registration.</exception>
    Task<RegistrationDto> GetAsync(int id, CancellationToken cancellationToken = default);

    /// <summary>Asks for the opening by hand, when a run had problems. It adds only what is missing, and runs in the background (SR-15).</summary>
    /// <exception cref="Framework.Exceptions.BusinessRuleException">The registration is not open or is over, or the work waits or runs already.</exception>
    Task RequestOpeningAsync(CancellationToken cancellationToken = default);

    Task<FileDownload> ExportAsync(RegistrationSearchRequest request, ExportFormat format, CancellationToken cancellationToken = default);
}

/// <summary>For the background job: opens the registrations on the first registration day (SR-07, SR-15).</summary>
public interface IRegistrationOpeningService
{
    /// <summary>Safe to repeat: who has a registration keeps it as it is.</summary>
    /// <param name="isScheduled">Also when nobody asked for it, as long as a student has no registration.</param>
    /// <param name="cancellationToken">Ends the work; the next run goes on.</param>
    /// <returns>Null when there was nothing to do.</returns>
    Task<RegistrationOpeningResult?> RunAsync(bool isScheduled, CancellationToken cancellationToken = default);
}

/// <param name="Problems">The sections that got nothing, with the reason.</param>
public sealed record RegistrationOpeningResult(int Made, IReadOnlyList<string> Problems);

/// <summary>The own registration of a student (UR-07, UR-08, UR-11).</summary>
public interface IMyRegistrationService
{
    /// <summary>Null when the account has no student record.</summary>
    Task<MyRegistrationDto?> GetAsync(CancellationToken cancellationToken = default);

    /// <param name="shownLateFine">What the page said about the late fine; null when it said nothing.</param>
    /// <param name="cancellationToken">Ends the queries.</param>
    /// <returns>The state after it: Submitted, or Confirmed when nothing is to be paid.</returns>
    /// <exception cref="Framework.Exceptions.BusinessRuleException">It is too late, or overdue dues block it.</exception>
    Task<string> SubmitAsync(decimal? shownLateFine, CancellationToken cancellationToken = default);
}
