using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc.ModelBinding;
using UA.Facade.DTO.Finance;

namespace UA.Web.UI.Areas.Finance.Models;

public sealed record MyFeesViewModel(LedgerDto Ledger, bool CanPayOnline);

public sealed class PayOnlineViewModel
{
    public List<int> DueIds { get; set; } = [];

    /// <summary>What the page showed, so that nobody pays an amount that changed in the meantime.</summary>
    public decimal Total { get; set; }

    [BindNever]
    public OnlinePaymentPlanDto? Plan { get; set; }
}

public sealed record TestGatewayViewModel(string OrderNo, decimal Amount, decimal ServiceCharge);

public sealed class ReconciliationViewModel
{
    [DataType(DataType.Date)]
    [Display(Name = "From")]
    public DateOnly? From { get; set; }

    [DataType(DataType.Date)]
    [Display(Name = "To")]
    public DateOnly? To { get; set; }

    [BindNever]
    public ReconciliationReportDto? Report { get; set; }
}

public sealed class SettlementImportViewModel
{
    [Required(ErrorMessage = "Choose the file.")]
    [Display(Name = "Settlement file")]
    public IFormFile? File { get; set; }

    [BindNever]
    public SettlementImportDto? Result { get; set; }
}

public sealed class FindAttemptViewModel
{
    public string TransactionId { get; set; } = "";

    [Display(Name = "Student ID, name or order")]
    public string? Text { get; set; }

    [BindNever]
    public SettledMoneyDto? Result { get; set; }
}

public sealed class AttemptViewModel
{
    public int Id { get; set; }

    public string RowVersion { get; set; } = "";

    [StringLength(100)]
    [Display(Name = "Transaction ID of the settlement")]
    public string? TransactionId { get; set; }

    [Display(Name = "Paid for")]
    public List<int> DueIds { get; set; } = [];

    [Required(ErrorMessage = "Say what you did.")]
    [StringLength(500, ErrorMessage = "The note is too long. Use at most {1} characters.")]
    [Display(Name = "What you found out")]
    public string Note { get; set; } = "";

    [BindNever]
    public AttemptDetailsDto? Details { get; set; }
}
