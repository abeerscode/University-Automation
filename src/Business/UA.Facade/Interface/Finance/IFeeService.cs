using UA.Facade.DTO.Finance;

namespace UA.Facade.Interface.Finance;

/// <summary>The fees and their amounts per department (FR-FIN-01, FR-FIN-02, BR-37). An amount is never overwritten: a new row follows it.</summary>
public interface IFeeService
{
    Task<FeeListDto> ListAsync(int departmentId, CancellationToken cancellationToken = default);

    Task<FeeHistoryDto> GetAsync(int feeTypeId, int? departmentId, CancellationToken cancellationToken = default);

    /// <summary>Sets an amount on the approval of the Syndicate, from a semester on.</summary>
    Task SetRateAsync(SetFeeRateRequest request, CancellationToken cancellationToken = default);

    /// <summary>Changes the days to pay of a fee whose date does not come from the calendar.</summary>
    Task SetDueDaysAsync(int feeTypeId, string rowVersion, int days, CancellationToken cancellationToken = default);
}
