using System.ComponentModel.DataAnnotations;
using System.Globalization;
using Microsoft.AspNetCore.Mvc.ModelBinding;
using UA.Facade.DTO.Academics;
using UA.Framework.Common;
using UA.Web.UI.Infrastructure.Text;

namespace UA.Web.UI.Areas.Academics.Models;

/// <summary>Which class a form is about.</summary>
public abstract class ClassFormViewModel
{
    public int OfferingId { get; set; }

    public int? SessionId { get; set; }

    public int? SlotId { get; set; }

    public DateOnly? Date { get; set; }

    public string? RowVersion { get; set; }

    [BindNever]
    public ClassSheetDto? Sheet { get; set; }

    public ClassKey Key => new(OfferingId, SessionId, SlotId, Date);
}

public sealed class ClassSheetViewModel : ClassFormViewModel
{
    /// <summary>By the line of the class list.</summary>
    public Dictionary<int, string> Statuses { get; set; } = [];

    [StringLength(500, ErrorMessage = "The reason is too long. Use at most {1} characters.")]
    [Display(Name = "Reason for the change")]
    public string? Reason { get; set; }
}

public sealed class CancelClassViewModel : ClassFormViewModel
{
    [Required(ErrorMessage = "Say why the class is cancelled.")]
    [StringLength(500, ErrorMessage = "The reason is too long. Use at most {1} characters.")]
    [Display(Name = "Reason")]
    public string Reason { get; set; } = "";
}

public sealed class MakeUpViewModel
{
    public int OfferingId { get; set; }

    [Required(ErrorMessage = "Choose the day.")]
    [DataType(DataType.Date)]
    [Display(Name = "Day")]
    public DateOnly? Date { get; set; }

    [Required(ErrorMessage = "Enter when the class starts.")]
    [Display(Name = "Starts at")]
    public TimeOnly? Start { get; set; }

    [Required(ErrorMessage = "Enter when the class ends.")]
    [Display(Name = "Ends at")]
    public TimeOnly? End { get; set; }

    [Required(ErrorMessage = "Choose the room.")]
    [Display(Name = "Room")]
    public int? RoomId { get; set; }

    [Display(Name = "Makes up for")]
    public int? MakesUpForId { get; set; }

    [Display(Name = "Keep the class in spite of these clashes")]
    public bool AcceptsClashes { get; set; }

    /// <summary>The clashes that the form showed.</summary>
    public List<string> Seen { get; set; } = [];

    [BindNever]
    public MakeUpFormDto? Form { get; set; }

    [BindNever]
    public IReadOnlyList<string> Clashes { get; set; } = [];
}

public sealed class AttendanceViewModel
{
    [Display(Name = "Semester")]
    public int? TermId { get; set; }

    [Display(Name = "Section")]
    public int? SectionId { get; set; }

    [Display(Name = "Standing")]
    public string? Standing { get; set; }

    public int Page { get; set; } = 1;

    [BindNever]
    public AttendancePageDto? Result { get; set; }

    public AttendanceRequest ToRequest() => new(TermId, SectionId, Standing, Page);
}

public sealed class ExcusedAbsencesViewModel
{
    [Display(Name = "Status")]
    public string? State { get; set; }

    public int Page { get; set; } = 1;

    [BindNever]
    public PagedResult<ExcusedAbsenceDto>? Result { get; set; }
}

public sealed class RequestExcuseViewModel
{
    public int? CorrectsId { get; set; }

    [Required(ErrorMessage = "Enter the student ID.")]
    [Display(Name = "Student ID")]
    public string StudentId { get; set; } = "";

    [Required(ErrorMessage = "Enter the first day.")]
    [DataType(DataType.Date)]
    [Display(Name = "First day")]
    public DateOnly? From { get; set; }

    [Required(ErrorMessage = "Enter the last day.")]
    [DataType(DataType.Date)]
    [Display(Name = "Last day")]
    public DateOnly? To { get; set; }

    [Required(ErrorMessage = "Enter who endorsed the certificate.")]
    [StringLength(200, ErrorMessage = "The name is too long. Use at most {1} characters.")]
    [Display(Name = "Endorsed by (university medical officer)")]
    public string EndorsedBy { get; set; } = "";

    [Required(ErrorMessage = "Enter the day of the endorsement.")]
    [DataType(DataType.Date)]
    [Display(Name = "Endorsed on")]
    public DateOnly? EndorsedOn { get; set; }

    [Required(ErrorMessage = "Choose the scanned certificate.")]
    [Display(Name = "Medical certificate")]
    public IFormFile? Certificate { get; set; }
}

public sealed class DecideExcuseViewModel
{
    public int Id { get; set; }

    public string RowVersion { get; set; } = "";

    [Display(Name = "Reference number of the approval")]
    public string? ApprovalNo { get; set; }

    [StringLength(500, ErrorMessage = "The reason is too long. Use at most {1} characters.")]
    [Display(Name = "Reason")]
    public string? Reason { get; set; }

    [BindNever]
    public ExcusedAbsenceDto? Request { get; set; }
}

public sealed class AttendanceScaleViewModel
{
    public int DepartmentId { get; set; }

    public int VersionNo { get; set; }

    [Required(ErrorMessage = "Enter the highest marks.")]
    [Display(Name = "Highest marks")]
    public decimal? MaximumMarks { get; set; }

    public List<ScaleBandViewModel> Bands { get; set; } = [];

    [Required(ErrorMessage = "Say why the scale changes.")]
    [StringLength(500, ErrorMessage = "The reason is too long. Use at most {1} characters.")]
    [Display(Name = "Reason")]
    public string Reason { get; set; } = "";

    [BindNever]
    public AttendanceScaleDto? Department { get; set; }
}

public sealed class ScaleBandViewModel
{
    public decimal? LowerBound { get; set; }

    public decimal? Marks { get; set; }
}

/// <param name="LinksClasses">The heading of a course opens its classes.</param>
public sealed record StudentsAttendanceViewModel(AttendancePageDto Page, bool LinksClasses);

public static class ClassText
{
    public static Dictionary<string, string> Route(ClassKey key)
    {
        var route = new Dictionary<string, string> { ["offeringId"] = Text(key.OfferingId) };
        if (key.SessionId is { } session)
            route["sessionId"] = Text(session);
        if (key.SlotId is { } slot)
            route["slotId"] = Text(slot);
        if (key.Date is { } date)
            route["date"] = date.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture);
        return route;
    }

    public static string State(string state) => state == "ToRecord" ? "Not recorded" : state;

    public static IReadOnlyList<string> Standings { get; } = ["Collegiate", "NonCollegiate", "DisCollegiate", "NotApplicable"];

    public static string Standing(string standing) => standing switch
    {
        "NonCollegiate" => "Non-collegiate", "DisCollegiate" => "Dis-collegiate", "NotApplicable" => "No class counted", _ => standing
    };

    public static string Percent(decimal? percent) => percent is null ? "–" : DisplayText.Marks(percent) + "%";

    private static string Text(int value) => value.ToString(CultureInfo.InvariantCulture);
}
