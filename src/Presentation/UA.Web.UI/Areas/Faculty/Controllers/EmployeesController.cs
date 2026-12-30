using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using UA.Facade.DTO.Common;
using UA.Facade.DTO.Faculty;
using UA.Facade.Interface.Faculty;
using UA.Framework.Common;
using UA.Framework.Security;
using UA.Framework.Time;
using UA.Web.UI.Areas.Faculty.Models;
using UA.Web.UI.Models;

namespace UA.Web.UI.Areas.Faculty.Controllers;

/// <summary>
/// The profiles of faculty and staff members (FR-FAC-01 to FR-FAC-04). What belongs to the person and not to one post (names,
/// photo, status) depends on every post the person holds, so there the Facade decides alone who may change it.
/// </summary>
[Area("Faculty")]
[Authorize(Policy = Permissions.ProfileView)]
public class EmployeesController(IEmployeeService employees, IClock clock) : Controller
{
    [HttpGet]
    public async Task<IActionResult> Index(EmployeeListViewModel model, CancellationToken cancellationToken)
    {
        model.Result = await employees.SearchAsync(new EmployeeSearchRequest(
            model.Text, model.Post, model.DepartmentId, model.FacultyType, model.Status, model.Page, SortOrder.From(model.Sort, model.Dir)), cancellationToken);
        return View(model);
    }

    [HttpGet]
    public async Task<IActionResult> Details(int id, CancellationToken cancellationToken) => View(await employees.GetAsync(id, cancellationToken));

    [HttpGet]
    [ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
    public async Task<IActionResult> Photo(int id, CancellationToken cancellationToken)
    {
        var photo = await employees.OpenPhotoAsync(id, cancellationToken);
        return File(photo.Content, photo.ContentType);
    }

    /// <summary>First step of a new profile: the account of the person.</summary>
    [HttpGet]
    public async Task<IActionResult> FindAccount(FindAccountViewModel model, CancellationToken cancellationToken)
    {
        model.Accounts = await employees.FindAccountsAsync(model.Text, cancellationToken);
        return View(model);
    }

    [HttpGet]
    [Authorize(Policy = Permissions.FacultyManage)]
    public async Task<IActionResult> CreateTeacher(int accountId, CancellationToken cancellationToken)
    {
        var account = await employees.GetAccountAsync(accountId, cancellationToken);
        return View(new CreateTeacherViewModel { AccountId = account.Id, UserName = account.UserName, NameEnglish = account.DisplayName });
    }

    [HttpPost]
    [Authorize(Policy = Permissions.FacultyManage)]
    public async Task<IActionResult> CreateTeacher(CreateTeacherViewModel model, CancellationToken cancellationToken)
    {
        if (!ModelState.IsValid)
            return View(model);

        var id = await employees.CreateAsync(new CreateEmployeeRequest(
            model.AccountId, model.EmployeeReference, model.NameEnglish, model.NameBangla, model.Post.ToRequest(), null), cancellationToken);
        return Done(id, "The profile is added. Add the qualifications and the photo here. The System Administrator gives the role Teacher.");
    }

    [HttpGet]
    [Authorize(Policy = Permissions.StaffManage)]
    public async Task<IActionResult> CreateStaff(int accountId, CancellationToken cancellationToken)
    {
        var account = await employees.GetAccountAsync(accountId, cancellationToken);
        return View(new CreateStaffViewModel { AccountId = account.Id, UserName = account.UserName, NameEnglish = account.DisplayName });
    }

    [HttpPost]
    [Authorize(Policy = Permissions.StaffManage)]
    public async Task<IActionResult> CreateStaff(CreateStaffViewModel model, CancellationToken cancellationToken)
    {
        if (!ModelState.IsValid)
            return View(model);

        var id = await employees.CreateAsync(new CreateEmployeeRequest(
            model.AccountId, model.EmployeeReference, model.NameEnglish, model.NameBangla, null, model.Post.ToRequest()), cancellationToken);
        return Done(id, "The profile is added. Add the photo here.");
    }

    [HttpGet]
    public async Task<IActionResult> Edit(int id, CancellationToken cancellationToken)
    {
        var person = await employees.GetAsync(id, cancellationToken);
        return View(new EditEmployeeViewModel
        {
            Id = id, RowVersion = person.RowVersion, EmployeeReference = person.EmployeeReference, NameEnglish = person.NameEnglish,
            NameBangla = person.NameBangla, IsTeacher = person.Teacher is { IsActive: true }
        });
    }

    [HttpPost]
    public async Task<IActionResult> Edit(EditEmployeeViewModel model, CancellationToken cancellationToken)
    {
        if (!ModelState.IsValid)
            return View(model);

        await employees.UpdateAsync(new UpdateEmployeeRequest(
            model.Id, model.RowVersion, model.EmployeeReference, model.NameEnglish, model.NameBangla), cancellationToken);
        return Done(model.Id, "The profile is saved.");
    }

    [HttpGet]
    [Authorize(Policy = Permissions.FacultyManage)]
    public async Task<IActionResult> TeacherPost(int id, CancellationToken cancellationToken)
    {
        var person = await employees.GetAsync(id, cancellationToken);
        return View(new TeacherPostViewModel
        {
            Id = id, RowVersion = person.RowVersion, PersonName = person.NameEnglish, IsNew = person.Teacher is null,
            IsActive = person.Teacher?.IsActive ?? true,
            Post = person.Teacher is not { } post ? new TeacherFieldsViewModel() : new TeacherFieldsViewModel
            {
                DepartmentId = post.DepartmentId, Designation = post.Designation, FacultyType = post.FacultyType, Specialisation = post.Specialisation
            }
        });
    }

    [HttpPost]
    [Authorize(Policy = Permissions.FacultyManage)]
    public async Task<IActionResult> TeacherPost(TeacherPostViewModel model, CancellationToken cancellationToken)
    {
        if (!ModelState.IsValid)
            return View(model);

        await employees.SaveTeacherPostAsync(model.Id, model.RowVersion, model.Post.ToRequest(model.IsActive), cancellationToken);
        return Done(model.Id, "The post as a teacher is saved.");
    }

    [HttpGet]
    [Authorize(Policy = Permissions.StaffManage)]
    public async Task<IActionResult> StaffPost(int id, CancellationToken cancellationToken)
    {
        var person = await employees.GetAsync(id, cancellationToken);
        return View(new StaffPostViewModel
        {
            Id = id, RowVersion = person.RowVersion, PersonName = person.NameEnglish, IsNew = person.Staff is null,
            IsActive = person.Staff?.IsActive ?? true,
            Post = person.Staff is not { } post ? new StaffFieldsViewModel() : new StaffFieldsViewModel
            {
                Designation = post.Designation, Place = StaffFieldsViewModel.PlaceOf(post.DepartmentId, post.OfficeId)
            }
        });
    }

    [HttpPost]
    [Authorize(Policy = Permissions.StaffManage)]
    public async Task<IActionResult> StaffPost(StaffPostViewModel model, CancellationToken cancellationToken)
    {
        if (!ModelState.IsValid)
            return View(model);

        await employees.SaveStaffPostAsync(model.Id, model.RowVersion, model.Post.ToRequest(model.IsActive), cancellationToken);
        return Done(model.Id, "The post in the office or department is saved.");
    }

    [HttpGet]
    [Authorize(Policy = Permissions.FacultyManage)]
    public async Task<IActionResult> Qualification(int id, int? lineId, CancellationToken cancellationToken)
    {
        var person = await employees.GetAsync(id, cancellationToken);
        var model = new QualificationViewModel { Id = id, RowVersion = person.RowVersion, PersonName = person.NameEnglish };
        if (person.Teacher?.Qualifications.SingleOrDefault(q => q.Id == lineId) is { } line)
        {
            model.QualificationId = line.Id;
            model.Degree = line.Degree;
            model.Subject = line.Subject;
            model.Institution = line.Institution;
            model.AwardedYear = line.AwardedYear;
            model.IsActive = line.IsActive;
        }
        return View(model);
    }

    [HttpPost]
    [Authorize(Policy = Permissions.FacultyManage)]
    public async Task<IActionResult> Qualification(QualificationViewModel model, CancellationToken cancellationToken)
    {
        if (!ModelState.IsValid)
            return View(model);

        await employees.SaveQualificationAsync(new SaveQualificationRequest(model.Id, model.RowVersion, model.QualificationId, model.Degree,
            model.Subject, model.Institution, model.AwardedYear, model.IsActive), cancellationToken);
        return Done(model.Id, "The qualification is saved.");
    }

    [HttpGet]
    public async Task<IActionResult> Status(int id, CancellationToken cancellationToken)
    {
        var person = await employees.GetAsync(id, cancellationToken);
        return View(new ChangeStatusViewModel
        {
            Id = id, RowVersion = person.RowVersion, PersonName = person.NameEnglish, EffectiveDate = clock.Today
        });
    }

    [HttpPost]
    public async Task<IActionResult> Status(ChangeStatusViewModel model, CancellationToken cancellationToken)
    {
        if (!ModelState.IsValid)
            return View(model);

        await employees.ChangeStatusAsync(new ChangeStatusRequest(
            model.Id, model.RowVersion, model.Status, model.EffectiveDate!.Value, model.Reason, model.OrderReferenceNo), cancellationToken);
        return Done(model.Id, "The status is changed." + (model.Status == "Left"
            ? " The account still works: ask the System Administrator to end the roles or deactivate it." : ""));
    }

    [HttpGet]
    public async Task<IActionResult> CorrectStatus(int id, CancellationToken cancellationToken)
    {
        var person = await employees.GetAsync(id, cancellationToken);
        return View(new CorrectStatusViewModel { Id = id, RowVersion = person.RowVersion, PersonName = person.NameEnglish });
    }

    [HttpPost]
    public async Task<IActionResult> CorrectStatus(CorrectStatusViewModel model, CancellationToken cancellationToken)
    {
        if (!ModelState.IsValid)
            return View(model);

        await employees.CorrectStatusDateAsync(new CorrectStatusDateRequest(
            model.Id, model.RowVersion, model.EntryId!.Value, model.EffectiveDate!.Value, model.Reason), cancellationToken);
        return Done(model.Id, "The date is corrected. The wrong entry stays in the history.");
    }

    [HttpGet]
    public async Task<IActionResult> ChangePhoto(int id, CancellationToken cancellationToken)
    {
        var person = await employees.GetAsync(id, cancellationToken);
        return View(new PhotoViewModel { Id = id, RowVersion = person.RowVersion, PersonName = person.NameEnglish });
    }

    [HttpPost]
    public async Task<IActionResult> ChangePhoto(PhotoViewModel model, CancellationToken cancellationToken)
    {
        if (!ModelState.IsValid)
            return View(model);

        using var content = new MemoryStream();
        await model.Photo!.CopyToAsync(content, cancellationToken);
        await employees.SavePhotoAsync(model.Id, model.RowVersion, new FileUpload(model.Photo.FileName, content.ToArray()), cancellationToken);
        return Done(model.Id, "The photo is saved.");
    }

    private RedirectToActionResult Done(int id, string message)
    {
        TempData.SetMessage(message);
        return RedirectToAction(nameof(Details), new { id });
    }
}
