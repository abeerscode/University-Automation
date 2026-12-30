using System.ComponentModel.DataAnnotations;
using System.Globalization;
using Microsoft.AspNetCore.Mvc.ModelBinding;
using Microsoft.AspNetCore.Mvc.Rendering;
using UA.Facade.DTO.Finance;
using UA.Web.UI.Infrastructure.Text;

namespace UA.Web.UI.Areas.Finance.Models;

/// <summary>The words of the finance pages.</summary>
public static class FinanceText
{
    public static string Unit(string code) => code switch
    {
        "PerSemester" => "Each semester",
        "PerCourse" => "Each course",
        "PerApplication" => "Each application",
        "PerRequest" => "Each request",
        _ => "Each time"
    };

    public static string CourseType(string? code) => code switch
    {
        null => "All courses",
        "ProjectThesis" => "Project or thesis",
        "VivaVoce" => "Viva voce",
        _ => code
    };

    public static string Channel(string code) => code == "Online" ? "Online" : "Bank booth";

    public static string Entry(string type) => type switch
    {
        "DueCancellation" => "Due cancelled",
        "PaymentReversal" => "Payment reversed",
        "Waiver" => "Free-studentship",
        "WaiverReversal" => "Free-studentship ended",
        "RefundReversal" => "Refund cancelled",
        _ => type
    };

    public static string Share(string share) => share == "Full" ? "Full" : "Half";

    /// <summary>"Owes ৳ 500.00", "Credit ৳ 500.00" or "Nothing owed".</summary>
    public static string Balance(decimal balance) => balance switch
    {
        > 0 => $"Owes {DisplayText.Money(balance)}",
        < 0 => $"Credit {DisplayText.Money(-balance)}",
        _ => "Nothing owed"
    };

    public static IReadOnlyList<SelectListItem> CourseTypes { get; } =
        [.. new[] { "Theory", "Sessional", "ProjectThesis", "Internship", "VivaVoce" }.Select(code => new SelectListItem(CourseType(code), code))];

    public static IReadOnlyList<SelectListItem> RefundMethods { get; } =
    [
        new("Bank transfer", "BankTransfer"), new("Mobile banking", "MobileBanking"), new("Cheque", "Cheque"), new("Back through the payment gateway", "Gateway")
    ];

    public static string Id(int id) => id.ToString(CultureInfo.InvariantCulture);
}

public sealed class FeeListViewModel
{
    [Display(Name = "Department")]
    public int? DepartmentId { get; set; }

    [BindNever]
    public FeeListDto? Fees { get; set; }
}

public sealed class SetFeeRateViewModel
{
    public int FeeTypeId { get; set; }

    public int? DepartmentId { get; set; }

    [Display(Name = "Type of course")]
    public string? CourseType { get; set; }

    [Required(ErrorMessage = "Enter the first batch, for example 2027.")]
    [Range(2000, 2100, ErrorMessage = "Enter a year from {1} to {2}.")]
    [Display(Name = "From the batch of (admission year)")]
    public int? FromAdmissionYear { get; set; }

    [Required(ErrorMessage = "Enter the year of the semester, for example 2027.")]
    [Range(2000, 2100, ErrorMessage = "Enter a year from {1} to {2}.")]
    [Display(Name = "Year")]
    public int? SemesterYear { get; set; }

    [Required(ErrorMessage = "Choose the semester.")]
    [Display(Name = "Semester")]
    public int? SemesterNo { get; set; }

    [Required(ErrorMessage = "Enter the amount in Taka. 0 means that there is no fee.")]
    [Range(typeof(decimal), "0", "10000000", ErrorMessage = "Enter an amount from 0 to 10,000,000 Taka.", ParseLimitsInInvariantCulture = true)]
    [Display(Name = "Amount in Taka")]
    public decimal? Amount { get; set; }

    [Required(ErrorMessage = "Enter the reference number of the approval.")]
    [StringLength(50)]
    [Display(Name = "Approval reference")]
    public string ApprovalReference { get; set; } = "";

    [BindNever]
    public FeeHistoryDto? Fee { get; set; }
}

public sealed class DueDaysViewModel
{
    public int FeeTypeId { get; set; }

    public int? DepartmentId { get; set; }

    public string RowVersion { get; set; } = "";

    [Required(ErrorMessage = "Enter the days to pay.")]
    [Range(0, 365, ErrorMessage = "Enter {1} to {2} days.")]
    [Display(Name = "Days to pay")]
    public int? Days { get; set; }

    [BindNever]
    public FeeHistoryDto? Fee { get; set; }
}
