using System.ComponentModel.DataAnnotations;
using UA.Facade.DTO.Common;
using UA.Framework.Common;

namespace UA.Web.UI.Areas.Administration.Models;

/// <summary>The filters in the query string and the page they give.</summary>
public sealed class ApprovalListViewModel
{
    [StringLength(100)]
    [Display(Name = "Reference number, subject or approver")]
    public string? Text { get; set; }

    [Display(Name = "Type")]
    public string? Type { get; set; }

    public int Page { get; set; } = 1;

    public PagedResult<ApprovalListItemDto>? Result { get; set; }
}

/// <summary>A new record of a paper decision.</summary>
public class ApprovalViewModel
{
    [Required(ErrorMessage = "Enter the reference number on the paper.")]
    [StringLength(40, ErrorMessage = "The reference number is too long. Use at most {1} characters.")]
    [Display(Name = "Reference number")]
    public string ReferenceNo { get; set; } = "";

    [Required(ErrorMessage = "Choose the type of decision.")]
    [Display(Name = "Type of decision")]
    public string TypeCode { get; set; } = "";

    [Required(ErrorMessage = "Choose who decided.")]
    [Display(Name = "Decided by")]
    public string BodyCode { get; set; } = "";

    [Display(Name = "Department")]
    public int? DepartmentId { get; set; }

    [StringLength(200, ErrorMessage = "The name is too long. Use at most {1} characters.")]
    [Display(Name = "Signed by")]
    public string? ApproverName { get; set; }

    [Required(ErrorMessage = "Enter the date on the paper.")]
    [DataType(DataType.Date)]
    [Display(Name = "Date of the decision")]
    public DateOnly? DecisionDate { get; set; }

    [Required(ErrorMessage = "Enter what was decided.")]
    [StringLength(500, ErrorMessage = "The subject is too long. Use at most {1} characters.")]
    [Display(Name = "What was decided")]
    public string Subject { get; set; } = "";

    [Display(Name = "Scanned copy")]
    public IFormFile? Scan { get; set; }

    /// <summary>University or SelectedDepartments, for a body of the whole university (Q-11).</summary>
    [Display(Name = "For whom the decision counts")]
    public string? Scope { get; set; }

    [Display(Name = "Departments named in the decision")]
    public List<int> DepartmentIds { get; set; } = [];

    /// <summary>For an order of the type ROLE or ACT: who receives which role (Q-10). Empty rows are ignored.</summary>
    public List<ApprovalLineViewModel> Lines { get; set; } = [];

    /// <summary>Enough empty rows for an order.</summary>
    internal ApprovalViewModel WithEmptyLines()
    {
        Lines.RemoveAll(l => string.IsNullOrWhiteSpace(l.UserName) && string.IsNullOrWhiteSpace(l.RoleCode));
        while (Lines.Count < LineRows)
            Lines.Add(new ApprovalLineViewModel());
        return this;
    }

    internal const int LineRows = 5;

    internal async Task<ApprovalRequest> ToRequestAsync(CancellationToken cancellationToken)
    {
        FileUpload? upload = null;
        if (Scan is not null)
        {
            using var content = new MemoryStream();
            await Scan.CopyToAsync(content, cancellationToken);
            upload = new FileUpload(Scan.FileName, content.ToArray());
        }

        return new ApprovalRequest(ReferenceNo, TypeCode, BodyCode, DepartmentId, ApproverName, DecisionDate!.Value, Subject, upload,
            Scope, DepartmentIds, [.. Lines.Select(l => new ApprovalLineRequest(l.UserName ?? "", l.RoleCode ?? "", l.DepartmentId))]);
    }
}

/// <summary>One person and role named by an order.</summary>
public sealed class ApprovalLineViewModel
{
    [StringLength(100, ErrorMessage = "The user name is too long. Use at most {1} characters.")]
    [Display(Name = "User name")]
    public string? UserName { get; set; }

    [Display(Name = "Role")]
    public string? RoleCode { get; set; }

    [Display(Name = "Department")]
    public int? DepartmentId { get; set; }
}

/// <summary>The right data of a record that was entered wrongly.</summary>
public sealed class CorrectApprovalViewModel : ApprovalViewModel
{
    public int Id { get; set; }

    /// <summary>Shown only; the record is found by its ID.</summary>
    public string? WrongReferenceNo { get; set; }

    [Required(ErrorMessage = "Enter what was wrong.")]
    [StringLength(500, ErrorMessage = "The reason is too long. Use at most {1} characters.")]
    [Display(Name = "What was wrong")]
    public string Reason { get; set; } = "";
}
