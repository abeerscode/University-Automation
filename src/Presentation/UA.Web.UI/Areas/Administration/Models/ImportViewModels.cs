using System.ComponentModel.DataAnnotations;
using UA.Facade.DTO.Administration;
using UA.Facade.DTO.Common;
using UA.Framework.Common;

namespace UA.Web.UI.Areas.Administration.Models;

/// <summary>The filter in the query string and the page it gives.</summary>
public sealed class ImportListViewModel
{
    [Display(Name = "Kind")]
    public string? Type { get; set; }

    public int Page { get; set; } = 1;

    public PagedResult<ImportListItemDto>? Result { get; set; }
}

/// <summary>A new import file.</summary>
public sealed class ImportFileViewModel
{
    [Required(ErrorMessage = "Choose what the file holds.")]
    [Display(Name = "What the file holds")]
    public string Type { get; set; } = "";

    [Required(ErrorMessage = "Choose the file.")]
    [Display(Name = "File")]
    public IFormFile? File { get; set; }

    internal async Task<ImportFileRequest> ToRequestAsync(CancellationToken cancellationToken)
    {
        using var content = new MemoryStream();
        await File!.CopyToAsync(content, cancellationToken);
        return new ImportFileRequest(Type, new FileUpload(File.FileName, content.ToArray()));
    }
}
