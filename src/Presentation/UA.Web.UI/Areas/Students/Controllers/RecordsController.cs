using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using UA.Facade.DTO.Common;
using UA.Facade.DTO.Students;
using UA.Facade.Interface.Students;
using UA.Framework.Exceptions;
using UA.Framework.Security;
using UA.Web.UI.Areas.Students.Models;
using UA.Web.UI.Models;

namespace UA.Web.UI.Areas.Students.Controllers;

/// <summary>
/// The student records (FR-STU-01, FR-STU-02, FR-STU-17). The pages hold personal data, so no browser or proxy keeps them. The long
/// form of the profile has the steps Person, Addresses and Contacts, each saved on its own (UI-55).
/// </summary>
[Area("Students")]
[Authorize(Policy = Permissions.StudentView)]
[ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
public class RecordsController(IStudentRecordService records) : Controller
{
    [HttpGet]
    public async Task<IActionResult> Index(StudentListViewModel model, CancellationToken cancellationToken)
    {
        model.Choices = await records.GetChoicesAsync(cancellationToken);
        model.OnlyWithGaps &= model.Choices.MayFindGaps;
        model.Result = await records.SearchAsync(model.ToRequest(), cancellationToken);
        return View(model);
    }

    /// <summary>The students of the filters as Excel or CSV (FR-SEC-12).</summary>
    [HttpPost]
    [Authorize(Policy = Permissions.StudentExport)]
    public async Task<IActionResult> Export(
        string? text, int? departmentId, int? batch, string? section, string? yearSemester, string? status, bool onlyWithGaps, ExportFormat format,
        CancellationToken cancellationToken)
    {
        var file = await records.ExportAsync(
            new StudentSearchRequest(text, departmentId, batch, section, yearSemester, status, onlyWithGaps), format, cancellationToken);
        return File(file.Content, file.ContentType, file.FileName);
    }

    [HttpGet]
    public async Task<IActionResult> Details(string id, string? tab, CancellationToken cancellationToken) =>
        View(StudentDetailsViewModel.For(await records.GetAsync(id, cancellationToken), tab));

    /// <summary>A POST, because each view of the number is logged (NFR-PRV-01).</summary>
    [HttpPost]
    [Authorize(Policy = Permissions.StudentIdentityNumberView)]
    public async Task<IActionResult> ShowIdentityNumber(string id, CancellationToken cancellationToken)
    {
        var number = await records.ShowIdentityNumberAsync(id, cancellationToken);
        return View("Details", new StudentDetailsViewModel(await records.GetAsync(id, cancellationToken), StudentDetailsViewModel.Profile, number));
    }

    [HttpGet]
    public async Task<IActionResult> Picture(string id, StudentPicture picture, CancellationToken cancellationToken)
    {
        var file = await records.OpenPictureAsync(id, picture, cancellationToken);
        return File(file.Content, file.ContentType);
    }

    [HttpGet]
    [Authorize(Policy = Permissions.StudentPersonalDataView)]
    public async Task<IActionResult> Document(string id, int documentId, CancellationToken cancellationToken)
    {
        var file = await records.OpenDocumentAsync(id, documentId, cancellationToken);
        return File(file.Content, file.ContentType, file.FileName);
    }

    [HttpGet]
    [Authorize(Policy = Permissions.StudentEdit)]
    public async Task<IActionResult> Edit(string id, CancellationToken cancellationToken)
    {
        var (student, personal) = await GetForEditAsync(id, cancellationToken);
        return View(RecordChangeViewModel.For(new EditPersonViewModel
        {
            NameEnglish = student.NameEnglish, NameBangla = personal.NameBangla, FatherName = personal.FatherName, MotherName = personal.MotherName,
            DateOfBirth = personal.DateOfBirth, Gender = personal.Gender, Nationality = personal.Nationality, BloodGroup = personal.BloodGroup
        }, student));
    }

    [HttpPost]
    [Authorize(Policy = Permissions.StudentEdit)]
    public async Task<IActionResult> Edit(EditPersonViewModel model, CancellationToken cancellationToken)
    {
        if (!ModelState.IsValid)
            return View(model);

        await records.UpdatePersonAsync(new UpdatePersonRequest(model.ToChange(), model.NameEnglish, model.NameBangla, model.FatherName, model.MotherName,
            model.DateOfBirth!.Value, model.Gender, model.Nationality, model.BloodGroup), cancellationToken);
        return Done(model.Id, "The personal data is saved.");
    }

    [HttpGet]
    [Authorize(Policy = Permissions.StudentEdit)]
    public async Task<IActionResult> Addresses(string id, CancellationToken cancellationToken)
    {
        var (student, personal) = await GetForEditAsync(id, cancellationToken);
        return View(RecordChangeViewModel.For(
            new EditAddressesViewModel { PresentAddress = personal.PresentAddress, PermanentAddress = personal.PermanentAddress }, student));
    }

    [HttpPost]
    [Authorize(Policy = Permissions.StudentEdit)]
    public async Task<IActionResult> Addresses(EditAddressesViewModel model, CancellationToken cancellationToken)
    {
        if (!ModelState.IsValid)
            return View(model);

        await records.UpdateAddressesAsync(new UpdateAddressesRequest(model.ToChange(), model.PresentAddress, model.PermanentAddress), cancellationToken);
        return Done(model.Id, "The addresses are saved.");
    }

    [HttpGet]
    [Authorize(Policy = Permissions.StudentEdit)]
    public async Task<IActionResult> Contacts(string id, CancellationToken cancellationToken)
    {
        var (student, personal) = await GetForEditAsync(id, cancellationToken);
        return View(RecordChangeViewModel.For(new EditContactsViewModel
        {
            Guardian = ContactPersonViewModel.From(personal.Guardian), EmergencyContact = ContactPersonViewModel.From(personal.EmergencyContact)
        }, student));
    }

    [HttpPost]
    [Authorize(Policy = Permissions.StudentEdit)]
    public async Task<IActionResult> Contacts(EditContactsViewModel model, CancellationToken cancellationToken)
    {
        if (!ModelState.IsValid)
            return View(model);

        await records.UpdateContactsAsync(new UpdateContactsRequest(model.ToChange(), model.Guardian.ToDto(), model.EmergencyContact.ToDto()), cancellationToken);
        return Done(model.Id, "The contacts are saved.");
    }

    [HttpGet]
    [Authorize(Policy = Permissions.StudentIdentityNumberView)]
    public async Task<IActionResult> IdentityNumber(string id, CancellationToken cancellationToken)
    {
        var (student, personal) = await GetForEditAsync(id, cancellationToken);
        return View(RecordChangeViewModel.For(new IdentityNumberViewModel { Type = personal.IdentityNumberType ?? "" }, student));
    }

    [HttpPost]
    [Authorize(Policy = Permissions.StudentIdentityNumberView)]
    public async Task<IActionResult> IdentityNumber(IdentityNumberViewModel model, CancellationToken cancellationToken)
    {
        if (!ModelState.IsValid)
            return View(model);

        await records.SetIdentityNumberAsync(new SetIdentityNumberRequest(model.ToChange(), model.Type, model.Number), cancellationToken);
        return Done(model.Id, "The number is saved. It is stored encrypted.");
    }

    [HttpGet]
    [Authorize(Policy = Permissions.StudentEdit)]
    public async Task<IActionResult> Exam(string id, string level, CancellationToken cancellationToken)
    {
        var (student, personal) = await GetForEditAsync(id, cancellationToken);
        var isHsc = level == "HSC";
        var model = RecordChangeViewModel.For(new PriorExamViewModel { Level = isHsc ? "HSC" : "SSC" }, student);
        if (personal.PriorExams.SingleOrDefault(e => e.Level == model.Level) is { } exam)
        {
            (model.Name, model.Board, model.RollNo, model.RegistrationNo) = (exam.Name, exam.Board, exam.RollNo, exam.RegistrationNo);
            (model.PassingYear, model.GroupName, model.Gpa, model.Subjects) = (exam.PassingYear, exam.GroupName, exam.Gpa, exam.Subjects);
        }
        return View(model);
    }

    [HttpPost]
    [Authorize(Policy = Permissions.StudentEdit)]
    public async Task<IActionResult> Exam(PriorExamViewModel model, CancellationToken cancellationToken)
    {
        if (!ModelState.IsValid)
            return View(model);

        await records.SavePriorExamAsync(new SavePriorExamRequest(model.ToChange(), model.ToDto()), cancellationToken);
        return Done(model.Id, $"The {model.Level} result is saved.", StudentDetailsViewModel.Exams);
    }

    [HttpGet]
    [Authorize(Policy = Permissions.StudentEdit)]
    public async Task<IActionResult> ChangePicture(string id, StudentPicture picture, CancellationToken cancellationToken)
    {
        var (student, _) = await GetForEditAsync(id, cancellationToken);
        return View(RecordChangeViewModel.For(new StudentPictureViewModel { Picture = picture }, student));
    }

    [HttpPost]
    [Authorize(Policy = Permissions.StudentEdit)]
    public async Task<IActionResult> ChangePicture(StudentPictureViewModel model, CancellationToken cancellationToken)
    {
        if (!ModelState.IsValid)
            return View(model);

        await records.SavePictureAsync(model.ToChange(), model.Picture, await ReadAsync(model.File!, cancellationToken), cancellationToken);
        return Done(model.Id, model.Picture == StudentPicture.Photo ? "The photo is saved." : "The signature is saved.");
    }

    [HttpGet]
    [Authorize(Policy = Permissions.StudentEdit)]
    public async Task<IActionResult> AddDocument(string id, CancellationToken cancellationToken)
    {
        var (student, _) = await GetForEditAsync(id, cancellationToken);
        return View(RecordChangeViewModel.For(new AddDocumentViewModel(), student));
    }

    [HttpPost]
    [Authorize(Policy = Permissions.StudentEdit)]
    public async Task<IActionResult> AddDocument(AddDocumentViewModel model, CancellationToken cancellationToken)
    {
        if (!ModelState.IsValid)
            return View(model);

        await records.AddDocumentAsync(model.ToChange(), model.Title, await ReadAsync(model.File!, cancellationToken), cancellationToken);
        return Done(model.Id, "The document is added.", StudentDetailsViewModel.Files);
    }

    [HttpGet]
    [Authorize(Policy = Permissions.StudentEdit)]
    public async Task<IActionResult> HideDocument(string id, int documentId, CancellationToken cancellationToken)
    {
        var (student, personal) = await GetForEditAsync(id, cancellationToken);
        var document = personal.Documents.SingleOrDefault(d => d.Id == documentId)
            ?? throw new NotFoundException("This document is not on the record. Open the student again.");
        return View(RecordChangeViewModel.For(new HideDocumentViewModel { DocumentId = documentId, Title = document.Title }, student));
    }

    [HttpPost]
    [Authorize(Policy = Permissions.StudentEdit)]
    public async Task<IActionResult> HideDocument(HideDocumentViewModel model, CancellationToken cancellationToken)
    {
        if (!ModelState.IsValid)
            return View(model);

        await records.HideDocumentAsync(model.ToChange(), model.DocumentId, cancellationToken);
        return Done(model.Id, "The document is taken off the record.", StudentDetailsViewModel.Files);
    }

    private async Task<(StudentDto Student, StudentPersonalDto Personal)> GetForEditAsync(string id, CancellationToken cancellationToken)
    {
        var student = await records.GetAsync(id, cancellationToken);
        return student is { Rights.MayEdit: true, Personal: { } personal }
            ? (student, personal)
            : throw new AccessDeniedException("Only the Registrar's office changes a student record.");
    }

    private static async Task<FileUpload> ReadAsync(IFormFile file, CancellationToken cancellationToken)
    {
        using var content = new MemoryStream();
        await file.CopyToAsync(content, cancellationToken);
        return new FileUpload(file.FileName, content.ToArray());
    }

    private RedirectToActionResult Done(string id, string message, string? tab = null)
    {
        TempData.SetMessage(message);
        return RedirectToAction(nameof(Details), new { id, tab });
    }
}
