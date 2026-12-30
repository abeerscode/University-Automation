using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Mvc.ModelBinding;
using UA.Facade.DTO.Finance;
using UA.Framework.Common;

namespace UA.Web.UI.Areas.Finance.Models;

public sealed class LedgerListViewModel
{
    [StringLength(100)]
    [Display(Name = "Student ID or name")]
    public string? Text { get; set; }

    [Display(Name = "Department")]
    public int? DepartmentId { get; set; }

    [Display(Name = "Only with a credit")]
    public bool OnlyWithCredit { get; set; }

    public int Page { get; set; } = 1;

    [BindNever]
    public PagedResult<LedgerListItemDto>? Result { get; set; }
}

/// <summary>What every form about one ledger sends back.</summary>
public abstract class LedgerForm
{
    public string StudentId { get; set; } = "";

    public string RowVersion { get; set; } = "";

    [BindNever]
    public LedgerDto? Ledger { get; set; }
}

public sealed class DepositViewModel : LedgerForm
{
    [Required(ErrorMessage = "Enter the number of the bank slip.")]
    [StringLength(50)]
    [Display(Name = "Bank slip number")]
    public string BankSlipNumber { get; set; } = "";

    [Required(ErrorMessage = "Enter the amount of the slip.")]
    [Range(typeof(decimal), "0.01", "10000000", ErrorMessage = "Enter an amount above 0.", ParseLimitsInInvariantCulture = true)]
    [Display(Name = "Amount in Taka")]
    public decimal? Amount { get; set; }

    [Required(ErrorMessage = "Enter the date on the slip.")]
    [DataType(DataType.Date)]
    [Display(Name = "Date on the slip")]
    public DateOnly? PaidOn { get; set; }

    [Display(Name = "Paid for")]
    public List<int> DueIds { get; set; } = [];
}

public sealed class UseCreditViewModel : LedgerForm
{
    public int PaymentId { get; set; }

    [Required(ErrorMessage = "Choose the due.")]
    [Display(Name = "Due to pay")]
    public int? DueId { get; set; }
}

public sealed class ReverseViewModel : LedgerForm
{
    public int PaymentId { get; set; }

    [Required(ErrorMessage = "Enter the reason.")]
    [StringLength(500, ErrorMessage = "The reason is too long. Use at most {1} characters.")]
    [Display(Name = "Reason")]
    public string Reason { get; set; } = "";

    [DataType(DataType.Date)]
    [Display(Name = "New due date")]
    public DateOnly? NewDueDate { get; set; }
}

public sealed class RefundFormViewModel : LedgerForm
{
    public int PaymentId { get; set; }

    /// <summary>The paid due that is cancelled first; empty to return the credit.</summary>
    [Display(Name = "What is returned")]
    public int? CancelDueId { get; set; }

    [Required(ErrorMessage = "Enter the amount to return.")]
    [Range(typeof(decimal), "0.01", "10000000", ErrorMessage = "Enter an amount above 0.", ParseLimitsInInvariantCulture = true)]
    [Display(Name = "Amount in Taka")]
    public decimal? Amount { get; set; }

    [Required(ErrorMessage = "Enter the reason.")]
    [StringLength(500, ErrorMessage = "The reason is too long. Use at most {1} characters.")]
    [Display(Name = "Reason")]
    public string Reason { get; set; } = "";

    [Required(ErrorMessage = "Choose how the money is returned.")]
    [Display(Name = "Way of returning")]
    public string Method { get; set; } = "";

    [Required(ErrorMessage = "Enter the account that receives the money.")]
    [StringLength(100)]
    [Display(Name = "Account that receives the money")]
    public string AccountReference { get; set; } = "";

    [Required(ErrorMessage = "Enter the reference number of the approval.")]
    [StringLength(50)]
    [Display(Name = "Approval reference")]
    public string ApprovalReference { get; set; } = "";
}

public sealed class WaiverViewModel : LedgerForm
{
    [Required(ErrorMessage = "Choose the semester.")]
    [Display(Name = "Semester")]
    public int? TermId { get; set; }

    [Required(ErrorMessage = "Choose full or half.")]
    [Display(Name = "Free-studentship")]
    public string Share { get; set; } = "";

    [Required(ErrorMessage = "Enter the reference number of the approval.")]
    [StringLength(50)]
    [Display(Name = "Approval reference")]
    public string ApprovalReference { get; set; } = "";

    [BindNever]
    public IReadOnlyList<WaiverTermDto> Terms { get; set; } = [];
}

public sealed class RevokeWaiverViewModel : LedgerForm
{
    public int WaiverId { get; set; }

    [Required(ErrorMessage = "Enter the reason.")]
    [StringLength(500, ErrorMessage = "The reason is too long. Use at most {1} characters.")]
    [Display(Name = "Reason")]
    public string Reason { get; set; } = "";

    [StringLength(50)]
    [Display(Name = "Approval reference of the new decision")]
    public string? ApprovalReference { get; set; }

    [DataType(DataType.Date)]
    [Display(Name = "New due date")]
    public DateOnly? NewDueDate { get; set; }
}

public sealed class RefundListViewModel
{
    [Display(Name = "Status")]
    public string? Status { get; set; }

    public int Page { get; set; } = 1;

    [BindNever]
    public RefundListDto? Result { get; set; }
}

public sealed class CompleteRefundViewModel
{
    public int Id { get; set; }

    [Required(ErrorMessage = "Enter the reference of the transfer.")]
    [StringLength(100)]
    [Display(Name = "Transfer reference")]
    public string TransferReference { get; set; } = "";

    [Required(ErrorMessage = "Enter the day of the transfer.")]
    [DataType(DataType.Date)]
    [Display(Name = "Day of the transfer")]
    public DateOnly? RefundedOn { get; set; }

    [BindNever]
    public RefundDto? Refund { get; set; }
}

public sealed class CancelRefundViewModel
{
    public int Id { get; set; }

    [Required(ErrorMessage = "Enter the reason.")]
    [StringLength(500, ErrorMessage = "The reason is too long. Use at most {1} characters.")]
    [Display(Name = "Reason")]
    public string Reason { get; set; } = "";

    [BindNever]
    public RefundDto? Refund { get; set; }
}
