using System.ComponentModel.DataAnnotations;
using UA.Facade.DTO.Examinations;

namespace UA.Web.UI.Areas.Examinations.Models;

/// <summary>FR-EXM-06: gives the papers their days. The sittings hold for each day.</summary>
public sealed class PlanRoutineViewModel
{
    public const int Sittings = PlanRoutineRequest.MaxSittings;

    public int Id { get; set; }

    public string RowVersion { get; set; } = "";

    public List<TimeOnly?> Starts { get; set; } = [];

    public List<TimeOnly?> Ends { get; set; } = [];

    [Display(Name = "Papers that have a day already")]
    public bool KeepsPlaced { get; set; } = true;

    public ExamRoutineDto? Routine { get; set; }

    /// <summary>The filled lines; null when a line has only one of its two times.</summary>
    public IReadOnlyList<ExamTimeDto>? FindTimes()
    {
        List<ExamTimeDto> times = [];
        for (var i = 0; i < Sittings; i++)
            switch (Starts.ElementAtOrDefault(i), Ends.ElementAtOrDefault(i))
            {
                case ({ } start, { } end): times.Add(new ExamTimeDto(start, end)); break;
                case (null, null): break;
                default: return null;
            }

        return times;
    }
}

/// <summary>Moves one paper, or lets it change places with another one.</summary>
public sealed class MovePaperViewModel
{
    public int Id { get; set; }

    public int CourseId { get; set; }

    public string RowVersion { get; set; } = "";

    [Display(Name = "Day")]
    [Required(ErrorMessage = "Choose the day.")]
    public DateOnly? Date { get; set; }

    [Display(Name = "Starts at")]
    [Required(ErrorMessage = "Enter when the paper starts.")]
    public TimeOnly? Start { get; set; }

    [Display(Name = "Ends at")]
    [Required(ErrorMessage = "Enter when the paper ends.")]
    public TimeOnly? End { get; set; }

    [Display(Name = "Change places with")]
    public int? OtherId { get; set; }

    public ExamRoutineDto? Routine { get; set; }

    public RoutinePaperDto? Paper => Routine?.Papers.SingleOrDefault(p => p.ExamCourseId == CourseId);
}

public sealed class PublishExamRoutineViewModel
{
    public int Id { get; set; }

    public string RowVersion { get; set; } = "";

    public ExamRoutineDto? Routine { get; set; }
}
