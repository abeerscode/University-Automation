using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Mvc.Rendering;
using UA.Facade.DTO.Academics;
using UA.Framework.Common;

namespace UA.Web.UI.Areas.Academics.Models;

/// <summary>The filter line and one page of rooms.</summary>
public sealed class RoomListViewModel
{
    [Display(Name = "Name or building")]
    public string? Text { get; set; }

    [Display(Name = "Type")]
    public string? RoomType { get; set; }

    [Display(Name = "Status")]
    public bool? IsActive { get; set; }

    public int Page { get; set; } = 1;

    public PagedResult<RoomDto>? Result { get; set; }

    /// <summary>The room types of FR-ACA-10, for the filter and the form.</summary>
    public static IReadOnlyList<SelectListItem> Types =>
        [new("Classroom", "Classroom"), new("Laboratory", "Laboratory"), new("Examination hall", "ExaminationHall")];
}

/// <summary>A room: added or changed.</summary>
public sealed class EditRoomViewModel
{
    /// <summary>Null for a new room.</summary>
    public int? Id { get; set; }

    public string? RowVersion { get; set; }

    [Required(ErrorMessage = "Enter the building.")]
    [StringLength(100, ErrorMessage = "The building is too long. Use at most {1} characters.")]
    [Display(Name = "Building")]
    public string Building { get; set; } = "";

    [Required(ErrorMessage = "Enter the name or number of the room, for example 301.")]
    [StringLength(50, ErrorMessage = "The name is too long. Use at most {1} characters.")]
    [Display(Name = "Room name or number")]
    public string Name { get; set; } = "";

    [Required(ErrorMessage = "Choose the type of the room.")]
    [Display(Name = "Type")]
    public string RoomType { get; set; } = "";

    [Required(ErrorMessage = "Enter how many people the room holds.")]
    [Range(1, 32767, ErrorMessage = "Enter a capacity from {1} to {2}.")]
    [Display(Name = "Capacity")]
    public int? Capacity { get; set; }

    [Range(1, 255, ErrorMessage = "Enter a number of rows from {1} to {2}.")]
    [Display(Name = "Seat rows")]
    public int? SeatRows { get; set; }

    [Range(1, 255, ErrorMessage = "Enter a number of columns from {1} to {2}.")]
    [Display(Name = "Seat columns")]
    public int? SeatColumns { get; set; }

    [Display(Name = "The room is in use")]
    public bool IsActive { get; set; } = true;
}
