namespace UA.Facade.DTO.Common;

/// <param name="FileName">The name on the computer of the user; kept for display only.</param>
/// <param name="Content">The file itself. Its type is read from here, not from the name.</param>
public sealed record FileUpload(string FileName, byte[] Content);

public sealed record FileDownload(string FileName, string ContentType, byte[] Content);
