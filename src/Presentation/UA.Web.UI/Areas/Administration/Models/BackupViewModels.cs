using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Mvc.ModelBinding;
using UA.Facade.DTO.Administration;
using UA.Framework.Common;

namespace UA.Web.UI.Areas.Administration.Models;

public sealed record BackupsViewModel(BackupStatusDto Status, PagedResult<BackupRunDto> Runs);

/// <summary>The facts of a recovery that was done on the server.</summary>
public sealed class RecordRecoveryViewModel
{
    [BindNever]
    public IReadOnlyList<BackupRunDto> Backups { get; set; } = [];

    [Required(ErrorMessage = "Choose the full backup that was restored.")]
    [Display(Name = "Full backup")]
    public int? BackupRunId { get; set; }

    [Required(ErrorMessage = "Enter when the recovery started.")]
    [Display(Name = "Recovery started")]
    public DateTime? StartedAt { get; set; }

    [Required(ErrorMessage = "Enter when the site worked again.")]
    [Display(Name = "Site worked again")]
    public DateTime? FinishedAt { get; set; }

    [Required(ErrorMessage = "Enter the time that the restored data reached.")]
    [Display(Name = "Data restored up to")]
    public DateTime? RestoredTo { get; set; }

    [Required(ErrorMessage = "Enter what happened.")]
    [StringLength(1000, ErrorMessage = "The text is too long. Use at most {1} characters.")]
    [Display(Name = "What happened")]
    public string Notes { get; set; } = "";
}
