using System.ComponentModel.DataAnnotations;
using UA.Facade.DTO.Administration;
using UA.Framework.Common;

namespace UA.Web.UI.Areas.Administration.Models;

public sealed class NoticeListViewModel
{
    [Display(Name = "Status")]
    public string? Status { get; set; }

    public int Page { get; set; } = 1;

    public PagedResult<NoticeListItemDto>? Result { get; set; }
}

public sealed class EditNoticeViewModel
{
    /// <summary>Null for a new notice.</summary>
    public int? NoticeId { get; set; }

    /// <summary>The version the user saw, with the next one, so that two people do not overwrite each other.</summary>
    public int? LatestVersionId { get; set; }

    public string? RowVersion { get; set; }

    [Required(ErrorMessage = "Enter the title.")]
    [StringLength(300, ErrorMessage = "The title is too long. Use at most {1} characters.")]
    [Display(Name = "Title")]
    public string Title { get; set; } = "";

    [Required(ErrorMessage = "Enter the text of the notice.")]
    [StringLength(20000, ErrorMessage = "The text is too long. Use at most {1} characters.")]
    [Display(Name = "Text")]
    public string Body { get; set; } = "";

    /// <summary>Null for the whole university.</summary>
    [Display(Name = "For")]
    public int? DepartmentId { get; set; }

    [Display(Name = "Show it on the public website as well")]
    public bool IsPublic { get; set; }

    [DataType(DataType.Date)]
    [Display(Name = "Last day shown (optional)")]
    public DateOnly? ExpiresOn { get; set; }

    /// <summary>The button pressed: false keeps a draft.</summary>
    public bool Submit { get; set; }
}

public sealed class DecideNoticeViewModel
{
    public int NoticeId { get; set; }

    public int VersionId { get; set; }

    /// <summary>Shown only, like the text and the audience: the Facade reads the version again.</summary>
    public string? Title { get; set; }

    public string? Body { get; set; }

    public string? Audience { get; set; }

    [StringLength(500, ErrorMessage = "The note is too long. Use at most {1} characters.")]
    [Display(Name = "Note to the author (required to reject)")]
    public string? Note { get; set; }

    /// <summary>The button pressed.</summary>
    public bool Approve { get; set; }
}

public sealed class WithdrawNoticeViewModel
{
    public int Id { get; set; }

    /// <summary>Shown only.</summary>
    public string? Title { get; set; }

    [Required(ErrorMessage = "Enter the reason. It is kept in the audit log.")]
    [StringLength(500, ErrorMessage = "The reason is too long. Use at most {1} characters.")]
    [Display(Name = "Reason")]
    public string Reason { get; set; } = "";
}
