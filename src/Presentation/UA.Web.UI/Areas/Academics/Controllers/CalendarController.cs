using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using UA.Facade.DTO.Academics;
using UA.Facade.Interface.Academics;
using UA.Framework.Exceptions;
using UA.Framework.Security;
using UA.Web.UI.Areas.Academics.Models;
using UA.Web.UI.Models;

namespace UA.Web.UI.Areas.Academics.Controllers;

/// <summary>The academic calendar of each semester (FR-ACA-05, UR-30).</summary>
[Area("Academics")]
[Authorize(Policy = Permissions.CalendarManage)]
public class CalendarController(IAcademicCalendarService calendars) : Controller
{
    [HttpGet]
    public async Task<IActionResult> Index(CancellationToken cancellationToken) => View(await calendars.ListAsync(cancellationToken));

    [HttpGet]
    public async Task<IActionResult> Details(int id, CancellationToken cancellationToken) => View(await calendars.GetAsync(id, cancellationToken));

    [HttpGet]
    public IActionResult Create() => View(new CreateCalendarViewModel());

    [HttpPost]
    public async Task<IActionResult> Create(CreateCalendarViewModel model, CancellationToken cancellationToken)
    {
        if (!ModelState.IsValid)
            return View(model);

        var id = await calendars.CreateAsync(new CreateCalendarRequest(model.CalendarYear!.Value, model.SemesterNo!.Value), cancellationToken);
        TempData.SetMessage("The calendar is started. Add the holidays, then set the dates.");
        return RedirectToAction(nameof(Details), new { id });
    }

    [HttpGet]
    public async Task<IActionResult> Dates(int id, CancellationToken cancellationToken)
    {
        var calendar = await calendars.GetAsync(id, cancellationToken);
        return View(new CalendarDatesViewModel
        {
            CalendarId = id, RowVersion = calendar.RowVersion, Calendar = calendar,
            Dates = [.. calendar.Dates.Select(d => new CalendarDateRow { Type = d.Type, Start = d.Start, End = d.End })]
        });
    }

    [HttpPost]
    public async Task<IActionResult> Dates(CalendarDatesViewModel model, CancellationToken cancellationToken)
    {
        model.Calendar = await calendars.GetAsync(model.CalendarId, cancellationToken);
        if (!ModelState.IsValid)
            return View(model);

        await calendars.SaveDatesAsync(new SaveCalendarDatesRequest(
            model.CalendarId, model.RowVersion, [.. model.Dates.Select(d => new CalendarDateInput(d.Type, d.Start, d.End))]), cancellationToken);
        TempData.SetMessage("The dates are saved.");
        return RedirectToAction(nameof(Details), new { id = model.CalendarId });
    }

    [HttpGet]
    public async Task<IActionResult> Holiday(int id, int? holidayId, CancellationToken cancellationToken)
    {
        var calendar = await calendars.GetAsync(id, cancellationToken);
        var model = new HolidayViewModel { CalendarId = id, RowVersion = calendar.RowVersion, HolidayId = holidayId, Calendar = calendar };
        if (holidayId is not null)
        {
            var holiday = FindHoliday(calendar, holidayId.Value);
            if (!holiday.CanChange)
                return RedirectToAction(nameof(Details), new { id });
            model.Title = holiday.Title;
            model.Start = holiday.Start;
            model.End = holiday.End;
        }
        return View(model);
    }

    [HttpPost]
    public async Task<IActionResult> Holiday(HolidayViewModel model, CancellationToken cancellationToken)
    {
        model.Calendar = await calendars.GetAsync(model.CalendarId, cancellationToken);
        if (!ModelState.IsValid)
            return View(model);

        var start = model.Start!.Value;
        var end = model.End ?? start;
        if (model.HolidayId is { } holidayId)
            await calendars.ChangeHolidayAsync(new ChangeHolidayRequest(model.CalendarId, model.RowVersion, holidayId, model.Title, start, end), cancellationToken);
        else
            await calendars.AddHolidayAsync(new AddHolidayRequest(model.CalendarId, model.RowVersion, model.Title, start, end), cancellationToken);
        TempData.SetMessage($"{model.Title.Trim()} is {(model.HolidayId is null ? "added" : "saved")}. The registration dates and the make-up days follow the working days: check them below.");
        return RedirectToAction(nameof(Details), new { id = model.CalendarId });
    }

    [HttpGet]
    public async Task<IActionResult> CallOff(int id, int holidayId, CancellationToken cancellationToken)
    {
        var calendar = await calendars.GetAsync(id, cancellationToken);
        if (!FindHoliday(calendar, holidayId).CanCallOff)
            return RedirectToAction(nameof(Details), new { id });
        return View(new CallOffHolidayViewModel { CalendarId = id, RowVersion = calendar.RowVersion, HolidayId = holidayId, Calendar = calendar });
    }

    [HttpPost]
    public async Task<IActionResult> CallOff(CallOffHolidayViewModel model, CancellationToken cancellationToken)
    {
        model.Calendar = await calendars.GetAsync(model.CalendarId, cancellationToken);
        var title = FindHoliday(model.Calendar, model.HolidayId).Title;
        if (!ModelState.IsValid)
            return View(model);

        await calendars.CallOffHolidayAsync(new CallOffHolidayRequest(model.CalendarId, model.RowVersion, model.HolidayId, model.Reason), cancellationToken);
        TempData.SetMessage($"{title} is called off. The registration dates and the make-up days follow the working days: check them below.");
        return RedirectToAction(nameof(Details), new { id = model.CalendarId });
    }

    [HttpGet]
    public async Task<IActionResult> Publish(int id, CancellationToken cancellationToken)
    {
        var calendar = await calendars.GetAsync(id, cancellationToken);
        return View(new PublishCalendarViewModel { CalendarId = id, RowVersion = calendar.RowVersion, Calendar = calendar });
    }

    [HttpPost]
    public async Task<IActionResult> Publish(PublishCalendarViewModel model, CancellationToken cancellationToken)
    {
        model.Calendar = await calendars.GetAsync(model.CalendarId, cancellationToken);
        await calendars.PublishAsync(new PublishCalendarRequest(model.CalendarId, model.RowVersion), cancellationToken);
        TempData.SetMessage($"The calendar of {CalendarText.Semester(model.Calendar.CalendarYear, model.Calendar.SemesterNo)} is published.");
        return RedirectToAction(nameof(Details), new { id = model.CalendarId });
    }

    private static HolidayDto FindHoliday(AcademicCalendarDto calendar, int holidayId) =>
        calendar.Holidays.SingleOrDefault(h => h.Id == holidayId)
        ?? throw new NotFoundException("This holiday is not in the calendar. Open the calendar again.");
}
