using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using UA.Facade.DTO.Academics;
using UA.Facade.Interface.Academics;
using UA.Framework.Security;
using UA.Web.UI.Areas.Academics.Models;
using UA.Web.UI.Models;

namespace UA.Web.UI.Areas.Academics.Controllers;

/// <summary>The room master (FR-ACA-10).</summary>
[Area("Academics")]
[Authorize(Policy = Permissions.RoomManage)]
public class RoomsController(IRoomService rooms) : Controller
{
    [HttpGet]
    public async Task<IActionResult> Index(RoomListViewModel model, CancellationToken cancellationToken)
    {
        model.Result = await rooms.SearchAsync(new RoomSearchRequest(model.Text, model.RoomType, model.IsActive, model.Page), cancellationToken);
        return View(model);
    }

    [HttpGet]
    public IActionResult Create() => View("Edit", new EditRoomViewModel());

    [HttpGet]
    public async Task<IActionResult> Edit(int id, CancellationToken cancellationToken)
    {
        var room = await rooms.GetAsync(id, cancellationToken);
        return View(new EditRoomViewModel
        {
            Id = room.Id, RowVersion = room.RowVersion, Building = room.Building, Name = room.Name, RoomType = room.RoomType,
            Capacity = room.Capacity, SeatRows = room.SeatRows, SeatColumns = room.SeatColumns, IsActive = room.IsActive
        });
    }

    [HttpPost]
    public async Task<IActionResult> Edit(EditRoomViewModel model, CancellationToken cancellationToken)
    {
        if (!ModelState.IsValid)
            return View(model);

        await rooms.SaveAsync(new SaveRoomRequest(
            model.Id, model.RowVersion, model.Building, model.Name, model.RoomType, model.Capacity!.Value, model.SeatRows,
            model.SeatColumns, model.IsActive), cancellationToken);
        TempData.SetMessage($"Room {model.Name.Trim()} in {model.Building.Trim()} is {(model.Id is null ? "added" : "saved")}.");
        return RedirectToAction(nameof(Index));
    }
}
