using NSubstitute;
using NSubstitute.ExceptionExtensions;
using UA.DataAccess.Interface.Common;
using UA.Entities.Administration;
using UA.Entities.Administration.Enums;
using UA.Facade.DTO.Administration;
using UA.Facade.Implementation.Administration;
using UA.Facade.Interface.Administration;
using UA.Facade.Tests.Fakes;
using UA.Framework.Exceptions;
using UA.Framework.Security;

namespace UA.Facade.Tests.Services.Administration;

public class TemplateServiceTests
{
    private readonly IUnitOfWork _unitOfWork = Substitute.For<IUnitOfWork>();
    private readonly IAccessService _access = Substitute.For<IAccessService>();
    private readonly NotificationTemplate _email = NewTemplate(1, NotificationChannel.Email, "Result");
    private readonly NotificationTemplate _sms = NewTemplate(2, NotificationChannel.Sms, null);
    private readonly TemplateService _service;

    public TemplateServiceTests() =>
        _service = new TemplateService(new List<NotificationTemplate> { _email, _sms }.AsRepository(), _unitOfWork, _access);

    private static CancellationToken Token => TestContext.Current.CancellationToken;

    private static NotificationTemplate NewTemplate(int id, NotificationChannel channel, string? subject) => new()
    {
        Id = id, NotificationEventId = 5, NotificationEvent = new NotificationEvent { Id = 5, Code = "EXM.ResultPublished", Name = "Result published" },
        Channel = channel, Subject = subject, Body = "{{Examination}}", IsEnabled = true, RowVersion = [1]
    };

    private static SaveTemplateRequest Request(int id, byte version = 1, string body = " New\r\ntext {{Examination}} ") =>
        new(id, Convert.ToBase64String([version]), " Title ", body, false);

    [Fact]
    public async Task FRSEC15_The_list_and_the_form_show_the_channels_and_placeholders()
    {
        var item = Assert.Single(await _service.ListAsync(Token));
        Assert.Equal(("EXM", "Result published"), (item.ModuleCode, item.Name));
        Assert.Equal(["Email", "Sms"], item.Templates.Select(t => t.Channel));
        Assert.Equal(["Examination", "RecipientName"], (await _service.GetAsync(1, Token)).Placeholders);
    }

    [Fact]
    public async Task FRSEC15_A_change_is_saved_and_an_SMS_keeps_no_title()
    {
        await _service.SaveAsync(Request(1), Token);
        await _service.SaveAsync(Request(2), Token);

        Assert.Equal(("Title", "New\ntext {{Examination}}", false), (_email.Subject, _email.Body, _email.IsEnabled));
        Assert.Null(_sms.Subject);
        await _unitOfWork.Received(2).SaveChangesAsync(Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task FRSEC15_A_wrong_or_outdated_change_is_refused()
    {
        await Assert.ThrowsAsync<BusinessRuleException>(() => _service.SaveAsync(Request(1, body: "{{Wrong}}"), Token));
        await Assert.ThrowsAsync<ConcurrencyException>(() => _service.SaveAsync(Request(1, version: 2), Token));
        await Assert.ThrowsAsync<NotFoundException>(() => _service.SaveAsync(Request(9), Token));
        Assert.Equal("{{Examination}}", _email.Body);
    }

    [Fact]
    public async Task SR04_Every_action_needs_the_permission()
    {
        _access.RequireAsync(Permissions.TemplateManage, Arg.Any<CancellationToken>()).ThrowsAsync(new AccessDeniedException("no"));

        await Assert.ThrowsAsync<AccessDeniedException>(() => _service.ListAsync(Token));
        await Assert.ThrowsAsync<AccessDeniedException>(() => _service.GetAsync(1, Token));
        await Assert.ThrowsAsync<AccessDeniedException>(() => _service.SaveAsync(Request(1), Token));
    }
}
