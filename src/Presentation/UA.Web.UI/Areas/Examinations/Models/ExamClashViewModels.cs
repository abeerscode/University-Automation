using System.ComponentModel.DataAnnotations;
using UA.Facade.DTO.Examinations;

namespace UA.Web.UI.Areas.Examinations.Models;

/// <summary>FR-EXM-07: puts a paper on a make-up day, or moves it there.</summary>
public sealed class MakeUpPaperViewModel
{
    public int Id { get; set; }

    public int CourseId { get; set; }

    /// <summary>The make-up paper that moves; empty for the first one of the clashing students.</summary>
    public int? SittingId { get; set; }

    public string RowVersion { get; set; } = "";

    [Display(Name = "Make-up day")]
    [Required(ErrorMessage = "Choose the make-up day.")]
    public DateOnly? Date { get; set; }

    [Display(Name = "Starts at")]
    [Required(ErrorMessage = "Enter when the paper starts.")]
    public TimeOnly? Start { get; set; }

    [Display(Name = "Ends at")]
    [Required(ErrorMessage = "Enter when the paper ends.")]
    public TimeOnly? End { get; set; }

    public ExamClashesDto? Clashes { get; set; }

    public MakeUpPaperDto? MakeUp => Clashes?.MakeUps.SingleOrDefault(m => m.SittingId == SittingId);

    public IReadOnlyList<PaperClashDto> Open => SittingId is null ? [.. Clashes?.Clashes.Where(c => c.ExamCourseId == CourseId) ?? []] : [];

    /// <summary>"CSE-2101, Algorithms"; null when the paper is not in the list any more.</summary>
    public string? Paper => MakeUp is { } makeUp ? $"{makeUp.Code}, {makeUp.Title}" : Open.Count > 0 ? $"{Open[0].Code}, {Open[0].Title}" : null;

    public IReadOnlyList<ClashStudentDto> Students => MakeUp?.Students ?? [.. Open.SelectMany(c => c.Students).DistinctBy(s => s.StudentId)];
}
