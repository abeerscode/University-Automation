using UA.Entities.Academics;
using UA.Entities.Students;
using UA.Entities.Students.Enums;
using UA.Facade.Rules.Students;

namespace UA.Facade.Tests.Rules.Students;

public class AdmissionCorrectionRuleTests
{
    private static readonly DateOnly Imported = new(2024, 1, 8);

    private static DateOnly Date(string text) => DateOnly.Parse(text, null);

    private static StudentPlacement Placement(int id, int batchYear, string start, PlacementCause cause) => new()
    {
        Id = id, StartDate = Date(start), Cause = cause, Section = new Section { Batch = new Batch { AdmissionYear = (short)batchYear } }
    };

    private static string? Find(string admittedOn, int readmissions, StudentPlacement[] placements, params StudentStatusHistory[] statuses) =>
        AdmissionCorrectionRule.FindProblem(2024, Date(admittedOn), readmissions, placements, statuses, 2, new DateOnly(2027, 1, 10));

    private static void Check(string? expected, string? problem)
    {
        if (expected is null)
            Assert.Null(problem);
        else
            Assert.Contains(expected, problem, StringComparison.Ordinal);
    }

    [Theory]
    [InlineData("2024-01-15", 0, null)] // later than the first entries, which began on the old date
    [InlineData("2023-12-20", 2, null)]
    [InlineData("2022-12-31", 0, "must lie in 2023 or 2024")]
    [InlineData("2024-01-15", 3, "At most 2")]
    [InlineData("2024-01-15", -1, "below 0")]
    public void FRSTU16_The_admission_still_fits_the_student_ID_and_the_limit(string admittedOn, int readmissions, string? expected) =>
        Check(expected, Find(admittedOn, readmissions, [Placement(1, 2024, "2024-01-08", PlacementCause.Migration)],
            new StudentStatusHistory { Id = 1, NewStatus = StudentStatus.Active, EffectiveDate = Imported }));

    [Theory]
    [InlineData("2024-06-30", null)]
    [InlineData("2024-07-02", "1 Jul 2024")]
    public void FRSTU16_The_admission_comes_before_every_later_entry_of_the_history(string admittedOn, string? expected) =>
        Check(expected, Find(admittedOn, 0,
            [Placement(1, 2024, "2024-01-08", PlacementCause.Migration), Placement(2, 2024, "2024-07-01", PlacementCause.SectionChange)],
            new StudentStatusHistory { Id = 1, NewStatus = StudentStatus.Active, EffectiveDate = Imported }));

    /// <summary>The entries of the import keep 8 January, whatever an earlier correction made of the date on the record.</summary>
    [Theory]
    [InlineData("2024-01-03")]
    [InlineData("2024-01-08")]
    [InlineData("2024-01-10")]
    public void FRSTU16_A_corrected_date_can_be_corrected_again(string admittedOn) =>
        Assert.Null(Find(admittedOn, 1, [Placement(1, 2024, "2024-01-08", PlacementCause.Migration)],
            new StudentStatusHistory { Id = 1, NewStatus = StudentStatus.Active, EffectiveDate = Imported }));

    [Theory]
    [InlineData("2024-01-15", 1, null)]
    [InlineData("2024-01-15", 0, "at least one readmission")]
    public void BR24_A_student_of_a_later_batch_was_readmitted_at_least_once(string admittedOn, int readmissions, string? expected) =>
        Check(expected, Find(admittedOn, readmissions, [Placement(1, 2025, "2025-01-05", PlacementCause.Migration)]));

    [Fact]
    public void FRSTU16_A_corrected_entry_no_longer_counts() =>
        Assert.Null(Find("2024-03-01", 0, [Placement(1, 2024, "2024-01-08", PlacementCause.Migration)],
            new StudentStatusHistory { Id = 1, NewStatus = StudentStatus.Suspended, EffectiveDate = Date("2024-02-01") },
            new StudentStatusHistory { Id = 2, NewStatus = StudentStatus.Suspended, EffectiveDate = Date("2024-04-01"), CorrectsId = 1 }));
}
