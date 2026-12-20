using System.Security.Cryptography;
using NSubstitute;
using UA.DataAccess.Interface.Common;
using UA.Entities.Administration;
using UA.Entities.Administration.Enums;
using UA.Facade.DTO.Common;
using UA.Facade.Implementation.Common;
using UA.Facade.Interface.Common;
using UA.Facade.Interface.Integration;
using UA.Facade.Tests.Fakes;
using UA.Framework.Constants;
using UA.Framework.Exceptions;

namespace UA.Facade.Tests.Services.Common;

public class DocumentServiceTests
{
    private static readonly byte[] Pdf = "%PDF-1.7"u8.ToArray();

    private readonly IFileStore _fileStore = Substitute.For<IFileStore>();
    private readonly IAuditLogWriter _auditLog = Substitute.For<IAuditLogWriter>();
    private readonly IUnitOfWork _unitOfWork = Substitute.For<IUnitOfWork>();
    private readonly DocumentCategory _category = new() { Id = 3, Code = DocumentCategoryCodes.ApprovalScan, MaxSizeKb = 1, IsPersonalData = true };
    private readonly List<UploadedDocument> _documents = [];
    private readonly DocumentService _service;

    public DocumentServiceTests()
    {
        _category.FileTypes.Add(new DocumentCategoryFileType { ContentType = "application/pdf", IsAllowed = true });
        _category.FileTypes.Add(new DocumentCategoryFileType { ContentType = "image/png", IsAllowed = false });
        _fileStore.SaveAsync(Arg.Any<byte[]>(), Arg.Any<CancellationToken>()).Returns("ab/key");
        _service = new DocumentService(new List<DocumentCategory> { _category }.AsRepository(), _documents.AsRepository(), _unitOfWork, _fileStore, _auditLog);
    }

    private static CancellationToken Token => TestContext.Current.CancellationToken;

    private async Task<UploadedDocument> AddAsync(byte[] content, string name = "order.pdf", Exception? failure = null)
    {
        await _service.SaveWithAsync(new FileUpload(name, content), DocumentCategoryCodes.ApprovalScan, document =>
        {
            if (failure is not null)
                throw failure;
            document.Id = 1;
            _documents.Add(document);
            return Task.CompletedTask;
        }, Token);
        return _documents.Last();
    }

    private async Task<string> RefusalAsync(byte[] content) =>
        (await Assert.ThrowsAsync<BusinessRuleException>(() => AddAsync(content))).Message;

    [Fact]
    public async Task SR20_An_allowed_file_is_stored_without_the_folders_of_its_name()
    {
        var document = await AddAsync(Pdf, @"C:\Users\x\আদেশ.pdf");

        Assert.Equal((3, "application/pdf", "আদেশ.pdf", "ab/key", 8L, Convert.ToHexString(SHA256.HashData(Pdf))),
            (document.DocumentCategoryId, document.ContentType, document.FileName, document.StorageKey, document.SizeBytes, document.Sha256));
        await _fileStore.Received(1).SaveAsync(Pdf, Token);
    }

    [Fact]
    public async Task SR20_Size_and_type_are_limited_whatever_the_name_says()
    {
        Assert.Contains("larger than 1 KB", await RefusalAsync([.. Pdf, .. new byte[1017]]), StringComparison.Ordinal);
        Assert.Contains("empty", await RefusalAsync([]), StringComparison.Ordinal);
        Assert.EndsWith("one of these: PDF.", await RefusalAsync("<html>"u8.ToArray()), StringComparison.Ordinal);
        Assert.Contains("not accepted", await RefusalAsync([0x89, 0x50, 0x4E, 0x47, 0x0D, 0x0A, 0x1A, 0x0A]), StringComparison.Ordinal);
        await _fileStore.DidNotReceiveWithAnyArgs().SaveAsync([], Token);

        Assert.Equal(1024, (await AddAsync([.. Pdf, .. new byte[1016]])).SizeBytes);
    }

    [Fact]
    public async Task SR20_The_file_is_removed_when_its_record_is_refused()
    {
        await Assert.ThrowsAsync<BusinessRuleException>(() => AddAsync(Pdf, failure: new BusinessRuleException("X", "refused")));
        await _fileStore.Received(1).DeleteAsync("ab/key", Arg.Any<CancellationToken>());

        // After a lost connection the row may have been saved, so the file stays.
        await Assert.ThrowsAsync<TimeoutException>(() => AddAsync(Pdf, failure: new TimeoutException()));
        await _fileStore.Received(1).DeleteAsync("ab/key", Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task NFRPRV01_Opening_personal_data_is_logged()
    {
        var document = await AddAsync(Pdf);
        document.FileType = new DocumentCategoryFileType { DocumentCategory = _category };
        _fileStore.ReadAsync("ab/key", Token).Returns(Pdf);

        var file = await _service.OpenAsync(document.Id, "Scanned copy of REG-ACT-2027-0001", Token);

        Assert.Equal(("order.pdf", "application/pdf", Pdf), (file.FileName, file.ContentType, file.Content));
        await _auditLog.Received(1).AddAsync(AuditAction.Viewed, ModuleCodes.Administration, "sec.UploadedDocument", "1",
            "Scanned copy of REG-ACT-2027-0001", Token);
        await _unitOfWork.Received(1).SaveChangesAsync(Token);
    }

    [Fact]
    public async Task SR20_A_file_that_is_not_the_uploaded_one_is_not_given_out()
    {
        var document = await AddAsync(Pdf);
        document.FileType = new DocumentCategoryFileType { DocumentCategory = _category };
        _fileStore.ReadAsync("ab/key", Token).Returns([1, 2]);

        await Assert.ThrowsAsync<InvalidOperationException>(() => _service.OpenAsync(document.Id, "x", Token));
    }
}
