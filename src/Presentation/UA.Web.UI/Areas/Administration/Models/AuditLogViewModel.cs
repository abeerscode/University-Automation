using System.ComponentModel.DataAnnotations;
using UA.Facade.DTO.Administration;
using UA.Framework.Common;

namespace UA.Web.UI.Areas.Administration.Models;

/// <summary>The filters in the query string and the page they give.</summary>
public sealed class AuditLogViewModel
{
    [DataType(DataType.Date)]
    [Display(Name = "From")]
    public DateOnly? From { get; set; }

    [DataType(DataType.Date)]
    [Display(Name = "To")]
    public DateOnly? To { get; set; }

    [Display(Name = "Module")]
    public string? Module { get; set; }

    [StringLength(100)]
    [Display(Name = "Person")]
    public string? Person { get; set; }

    [Display(Name = "Record type")]
    public string? Entity { get; set; }

    [StringLength(50)]
    [Display(Name = "Record ID")]
    public string? Key { get; set; }

    public int Page { get; set; } = 1;

    public IReadOnlyList<string> EntityNames { get; set; } = [];

    public PagedResult<AuditListItemDto>? Result { get; set; }
}
