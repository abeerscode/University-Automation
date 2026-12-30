using System.ComponentModel.DataAnnotations;
using System.Globalization;
using Microsoft.AspNetCore.Mvc.ModelBinding;
using UA.Facade.DTO.Academics;
using UA.Web.UI.Infrastructure.Text;

namespace UA.Web.UI.Areas.Academics.Models;

/// <summary>The sections of a semester with the state of their routine.</summary>
public sealed class RoutineListViewModel
{
    [Display(Name = "Semester")]
    public int? TermId { get; set; }

    [Display(Name = "Department")]
    public int? DepartmentId { get; set; }

    public int Page { get; set; } = 1;

    [BindNever]
    public RoutineListDto? Result { get; set; }
}

/// <summary>A new or changed weekly class.</summary>
public sealed class RoutineSlotViewModel
{
    public int TermId { get; set; }

    public int SectionId { get; set; }

    public int OfferingId { get; set; }

    public int? SlotId { get; set; }

    public string? RowVersion { get; set; }

    [Required(ErrorMessage = "Choose the teacher.")]
    [Display(Name = "Teacher")]
    public int? FacultyId { get; set; }

    [Required(ErrorMessage = "Choose the room.")]
    [Display(Name = "Room")]
    public int? RoomId { get; set; }

    [Required(ErrorMessage = "Choose the day.")]
    [Display(Name = "Day")]
    public DayOfWeek? Day { get; set; }

    [Required(ErrorMessage = "Choose the period.")]
    [Display(Name = "Period")]
    public int? FirstPeriodId { get; set; }

    [Display(Name = "Last period")]
    public int? LastPeriodId { get; set; }

    [DataType(DataType.Date)]
    [Display(Name = "Holds from")]
    public DateOnly? From { get; set; }

    [Display(Name = "Keep the class in spite of these clashes")]
    public bool AcceptsClashes { get; set; }

    /// <summary>The clashes that the form showed.</summary>
    public List<string> Seen { get; set; } = [];

    [BindNever]
    public RoutineSlotFormDto? Form { get; set; }

    [BindNever]
    public IReadOnlyList<string> Clashes { get; set; } = [];

    public RoutineSlotValues ToValues() => new(FacultyId!.Value, RoomId!.Value, Day!.Value, FirstPeriodId!.Value, LastPeriodId, From);
}

public sealed class EndRoutineSlotViewModel
{
    public int Id { get; set; }

    public int TermId { get; set; }

    public int SectionId { get; set; }

    public string? RowVersion { get; set; }

    [DataType(DataType.Date)]
    [Display(Name = "First day without the class")]
    public DateOnly? From { get; set; }

    [BindNever]
    public RoutineSlotFormDto? Form { get; set; }

    [BindNever]
    public RoutineSlotDto? Slot { get; set; }
}

public sealed class PublishRoutineViewModel
{
    public int TermId { get; set; }

    public int SectionId { get; set; }

    public string? RowVersion { get; set; }

    [Display(Name = "Publish in spite of these clashes")]
    public bool AcceptsClashes { get; set; }

    /// <summary>The clashes that the form showed.</summary>
    public List<string> Seen { get; set; } = [];

    [BindNever]
    public SectionRoutineDetailsDto? Routine { get; set; }
}

public sealed class WeekViewModel
{
    [Display(Name = "Semester")]
    public int? TermId { get; set; }

    [Display(Name = "Week of a")]
    public string? By { get; set; }

    [Display(Name = "Name")]
    public int? Id { get; set; }

    /// <summary>What the list of names held; the name does not count when the user chose another kind.</summary>
    public string? Shown { get; set; }

    [BindNever]
    public WeekDto? Result { get; set; }
}

/// <param name="ShowsClass">For the week of a teacher or a room.</param>
/// <param name="Actions">The routine that the user may change; adds the buttons.</param>
public sealed record WeekTableViewModel(IReadOnlyList<RoutineSlotDto> Slots, bool ShowsClass, SectionRoutineDetailsDto? Actions = null);

public sealed class ClassPeriodsViewModel
{
    public int DepartmentId { get; set; }

    public int VersionNo { get; set; }

    [Display(Name = "Theory periods, 60 minutes each")]
    public List<TimeOnly?> Theory { get; set; } = [];

    [Display(Name = "Sessional periods, 90 minutes each")]
    public List<TimeOnly?> Sessional { get; set; } = [];

    [Required(ErrorMessage = "Say why the class periods change.")]
    [StringLength(500, ErrorMessage = "The reason is too long. Use at most {1} characters.")]
    [Display(Name = "Reason")]
    public string Reason { get; set; } = "";

    [BindNever]
    public ClassPeriodsDto? Department { get; set; }
}

public static class RoutineText
{
    /// <summary>The first day of the week is Sunday.</summary>
    public static IReadOnlyList<DayOfWeek> Days { get; } = Enum.GetValues<DayOfWeek>();

    public static string Times(RoutineSlotDto slot) => $"{DisplayText.Show(slot.Start)} to {DisplayText.Show(slot.End)}";

    /// <summary>"until 5 Mar 2027" or "from 8 Mar 2027"; empty for a class that runs for the whole time.</summary>
    /// <param name="first">The first day of the week that is shown: the start of the earliest class, or today.</param>
    public static string Validity(RoutineSlotDto slot, DateOnly first) => string.Join(", ", new[]
    {
        slot.StartsOn > first ? $"from {DisplayText.Show(slot.StartsOn)}" : null, slot.EndsOn is { } end ? $"until {DisplayText.Show(end)}" : null
    }.OfType<string>());

    public static string Starts(IEnumerable<TimeOnly> times) => string.Join(", ", times.Select(t => t.ToString("h:mm tt", CultureInfo.InvariantCulture)));
}
