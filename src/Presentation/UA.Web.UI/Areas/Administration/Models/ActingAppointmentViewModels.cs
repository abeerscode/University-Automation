using System.ComponentModel.DataAnnotations;

namespace UA.Web.UI.Areas.Administration.Models;

public sealed class ActingAppointmentViewModel
{
    [Required(ErrorMessage = "Enter the user name of the person.")]
    [StringLength(256, ErrorMessage = "The user name is too long. Use at most {1} characters.")]
    [Display(Name = "User name of the person")]
    public string UserName { get; set; } = "";

    [Required(ErrorMessage = "Choose the role.")]
    [Display(Name = "Acting as")]
    public string RoleCode { get; set; } = "";

    [Display(Name = "Department")]
    public int? DepartmentId { get; set; }

    [Required(ErrorMessage = "Enter the first day.")]
    [DataType(DataType.Date)]
    [Display(Name = "First day")]
    public DateOnly? StartDate { get; set; }

    [Required(ErrorMessage = "Enter the last day.")]
    [DataType(DataType.Date)]
    [Display(Name = "Last day")]
    public DateOnly? EndDate { get; set; }

    [Required(ErrorMessage = "Enter the reference number of the written order.")]
    [StringLength(40, ErrorMessage = "The reference number is too long. Use at most {1} characters.")]
    [Display(Name = "Reference number of the order")]
    public string ReferenceNo { get; set; } = "";
}
