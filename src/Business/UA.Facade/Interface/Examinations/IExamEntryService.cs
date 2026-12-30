using UA.Facade.DTO.Examinations;

namespace UA.Facade.Interface.Examinations;

/// <summary>The exam entry form of the signed-in student (FR-EXM-04, BR-33). Nobody submits it for somebody else.</summary>
public interface IMyExamEntryService
{
    /// <summary>The examinations that are still to come, and those that the student entered for; the latest first. Empty for a user without a student record.</summary>
    Task<IReadOnlyList<MyExamEntryDto>> GetAsync(CancellationToken cancellationToken = default);

    /// <summary>Submits the form, or changes the courses to sit again on a submitted one.</summary>
    /// <param name="examEventId">The examination.</param>
    /// <param name="chosen">The offered courses that the student wants, by ExamCourseId; the regular ones are always on the form.</param>
    /// <param name="shownLateFine">What the page said, so that nobody is charged a fine that was not shown.</param>
    /// <param name="cancellationToken">Ends the request.</param>
    /// <exception cref="UA.Framework.Exceptions.BusinessRuleException">The window is closed, the student is not registered, or a course is not offered.</exception>
    Task SubmitAsync(int examEventId, IReadOnlyCollection<int> chosen, decimal? shownLateFine, CancellationToken cancellationToken = default);
}

/// <summary>The forms of all students, for the examination office and the departments.</summary>
public interface IExamEntryService
{
    Task<ExamEntryPageDto> SearchAsync(ExamEntrySearchRequest request, CancellationToken cancellationToken = default);
}

/// <summary>Tells the students that the exam entry form is open (Section 12.2).</summary>
public interface IExamEntryOpeningService
{
    /// <returns>How many students were told; a second run tells nobody again.</returns>
    Task<int> TellAsync(CancellationToken cancellationToken = default);
}
