using NSubstitute;
using NSubstitute.ExceptionExtensions;
using UA.DataAccess.Interface.Common;
using UA.Entities.Faculty;
using UA.Entities.Faculty.Enums;
using UA.Facade.DTO.Faculty;
using UA.Facade.Implementation.Faculty;
using UA.Facade.Interface.Administration;
using UA.Facade.Tests.Fakes;
using UA.Framework.Exceptions;
using UA.Framework.Security;

namespace UA.Facade.Tests.Services.Faculty;

public class OfficeServiceTests
{
    private static readonly string Stamp = Convert.ToBase64String([1]);
    private readonly List<Office> _offices =
        [new() { Id = 1, Code = "REG", Name = "Registrar's Office", RowVersion = [1] }, new() { Id = 2, Code = "LIB", Name = "Library", RowVersion = [1] }];
    private readonly List<Staff> _staff = [];
    private readonly IAccessService _access = Substitute.For<IAccessService>();
    private readonly IUnitOfWork _unitOfWork = Substitute.For<IUnitOfWork>();
    private readonly OfficeService _service;

    public OfficeServiceTests() => _service = new OfficeService(_offices.AsRepository(), _staff.AsRepository(), _access, _unitOfWork);

    private static CancellationToken Token => TestContext.Current.CancellationToken;

    [Fact]
    public async Task FRFAC04_Adds_and_changes_an_office()
    {
        var id = await _service.SaveAsync(new SaveOfficeRequest(null, null, " tr ", " Transport Office ", true), Token);
        await _service.SaveAsync(new SaveOfficeRequest(2, Stamp, "LIB", "Central Library", true), Token);

        Assert.Equal(("TR", "Transport Office"), (_offices.Single(o => o.Id == id).Code, _offices.Single(o => o.Id == id).Name));
        Assert.Equal(["Central Library", "Registrar's Office", "Transport Office"], (await _service.GetAllAsync(Token)).Select(o => o.Name));
        await _unitOfWork.Received(2).SaveChangesAsync(Arg.Any<CancellationToken>());
    }

    [Theory]
    [InlineData("REG", "Other")]
    [InlineData("NEW", "Library")]
    [InlineData(" ", "Other")]
    [InlineData("TOOLONGCODE", "Other")]
    [InlineData("NEW", " ")]
    public async Task FRFAC04_Refuses_a_missing_or_taken_code_or_name(string code, string name) =>
        await Assert.ThrowsAsync<BusinessRuleException>(() => _service.SaveAsync(new SaveOfficeRequest(null, null, code, name, true), Token));

    [Theory]
    [InlineData(EmployeeStatus.Active, false)]
    [InlineData(EmployeeStatus.Left, true)]
    public async Task FRFAC04_An_office_with_staff_stays_in_use(EmployeeStatus status, bool allowed)
    {
        _staff.Add(new Staff { Id = 1, OfficeId = 2, Employee = new Employee { Status = status } });
        var save = () => _service.SaveAsync(new SaveOfficeRequest(2, Stamp, "LIB", "Library", false), Token);

        if (allowed)
            await save();
        else
            await Assert.ThrowsAsync<BusinessRuleException>(save);
        Assert.Equal(!allowed, _offices[1].IsActive);
    }

    [Fact]
    public async Task SR12_SR04_Refuses_an_outdated_change_and_other_users()
    {
        await Assert.ThrowsAsync<ConcurrencyException>(() => _service.SaveAsync(new SaveOfficeRequest(2, "old", "LIB", "Library", true), Token));

        _access.RequireForAsync(Permissions.OfficeManage, null, Arg.Any<CancellationToken>()).ThrowsAsync(new AccessDeniedException("No."));
        await Assert.ThrowsAsync<AccessDeniedException>(() => _service.GetAllAsync(Token));
        await Assert.ThrowsAsync<AccessDeniedException>(() => _service.GetAsync(1, Token));
        await Assert.ThrowsAsync<AccessDeniedException>(() => _service.SaveAsync(new SaveOfficeRequest(null, null, "NEW", "New", true), Token));
    }
}
