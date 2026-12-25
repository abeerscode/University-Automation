using System.ComponentModel.DataAnnotations;
using System.Globalization;
using Microsoft.AspNetCore.Mvc.ModelBinding;
using UA.Facade.DTO.Academics;
using UA.Framework.Common;

namespace UA.Web.UI.Areas.Academics.Models;

/// <summary>The filter line and one page of equivalence tables.</summary>
public sealed class EquivalenceListViewModel
{
    [Display(Name = "Department")]
    public int? DepartmentId { get; set; }

    [Display(Name = "Status")]
    public string? Status { get; set; }

    public int Page { get; set; } = 1;

    public PagedResult<EquivalenceListItemDto>? Result { get; set; }
}

public sealed class CreateEquivalenceViewModel
{
    /// <summary>The old and the new version as "12-15".</summary>
    [Required(ErrorMessage = "Choose the two curriculum versions.")]
    [RegularExpression(@"[0-9]{1,9}-[0-9]{1,9}", ErrorMessage = "Choose the two curriculum versions from the list.")]
    [Display(Name = "Curriculum versions")]
    public string Pair { get; set; } = "";

    [BindNever]
    public IReadOnlyList<EquivalencePairDto> Pairs { get; set; } = [];

    public static string Key(int oldVersionId, int newVersionId) => string.Create(CultureInfo.InvariantCulture, $"{oldVersionId}-{newVersionId}");
}

/// <summary>The choice for each course of the older version.</summary>
public sealed class EditEquivalenceViewModel
{
    /// <summary>The value of the choice "No equivalent"; an empty choice means not decided yet.</summary>
    public const string None = "none";

    public int TableId { get; set; }

    public string RowVersion { get; set; } = "";

    public List<EquivalenceRow> Rows { get; set; } = [];

    [BindNever]
    public EquivalenceDto? Table { get; set; }
}

public sealed class EquivalenceRow
{
    public int OldLineId { get; set; }

    /// <summary>Empty, "none", or the ID of the new course.</summary>
    [RegularExpression(@"none|[0-9]{1,9}", ErrorMessage = "Choose a course from the list.")]
    public string? Choice { get; set; }
}

public sealed class ApproveEquivalenceViewModel
{
    public int TableId { get; set; }

    public string RowVersion { get; set; } = "";

    [Required(ErrorMessage = "Enter the reference number of the decision.")]
    [StringLength(40, ErrorMessage = "The reference is too long. Use at most {1} characters.")]
    [Display(Name = "Reference number")]
    public string ReferenceNo { get; set; } = "";

    [BindNever]
    public EquivalenceDto? Table { get; set; }
}

public sealed class WithdrawEquivalenceViewModel
{
    public int TableId { get; set; }

    public string RowVersion { get; set; } = "";

    [Required(ErrorMessage = "Enter the reason.")]
    [StringLength(500, ErrorMessage = "The reason is too long. Use at most {1} characters.")]
    [Display(Name = "Reason")]
    public string Reason { get; set; } = "";

    [BindNever]
    public EquivalenceDto? Table { get; set; }
}
