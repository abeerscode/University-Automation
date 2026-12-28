using UA.Entities.Students.Enums;
using UA.Facade.Rules.Common;
using UA.Facade.Rules.Students;

namespace UA.Facade.Tests.Rules.Students;

public class StudentImportRuleTests
{
    private static readonly DateOnly Today = new(2027, 1, 10);
    private static readonly DateOnly Admitted = new(2024, 1, 8);

    [Theory]
    [InlineData(2024, null, 0, null)]
    [InlineData(2024, null, 1, null)]
    [InlineData(2025, "2025-01-05", 1, null)]
    [InlineData(2025, "2025-01-05", 2, null)]
    [InlineData(2025, "2025-01-05", 3, "At most 2")]
    [InlineData(2025, "2025-01-05", 0, "at least one readmission")]
    [InlineData(2023, "2025-01-05", 1, "too early")]
    [InlineData(2025, null, 1, "Enter the day")]
    [InlineData(2024, "2025-01-05", 1, "still in the batch")]
    [InlineData(2025, "2024-01-07", 1, "between the admission and today")]
    [InlineData(2025, "2027-01-11", 1, "between the admission and today")]
    [InlineData(2025, "2024-12-31", 1, "did not exist yet")]
    [InlineData(2025, "2025-01-01", 1, null)]
    public void BR24_A_migrated_student_in_a_later_batch_was_readmitted_at_most_twice(int currentYear, string? joined, int readmissions, string? expected) =>
        Check(expected, StudentImportRule.FindBatchProblem(
            new MigratedStudent(2024, currentYear, Admitted, Date(joined), readmissions), 2, Today));

    [Fact]
    public void FRSEC14_An_admission_in_the_future_is_refused() =>
        Check("in the future", StudentImportRule.FindBatchProblem(new MigratedStudent(2027, 2027, Today.AddDays(1), null, 0), 2, Today));

    [Theory]
    [InlineData("2022-12-31", "must lie in 2023 or 2024")]
    [InlineData("2023-01-01", null)]
    [InlineData("2024-12-31", null)]
    [InlineData("2025-01-01", "must lie in 2023 or 2024")]
    [InlineData("2014-01-08", "must lie in 2023 or 2024")]
    public void BR04_The_admission_fits_the_year_in_the_student_ID(string admitted, string? expected) =>
        Check(expected, StudentImportRule.FindBatchProblem(new MigratedStudent(2024, 2024, Date(admitted)!.Value, null, 0), 2, Today));

    [Theory]
    [InlineData("01712345678", true)]
    [InlineData("+8801712345678", true)]
    [InlineData("8801712345678", true)]
    [InlineData("1712345678", false)]
    public void SR18_A_mobile_number_that_lost_its_zero_in_Excel_is_refused(string mobile, bool fits) =>
        Assert.Equal(fits, StudentImportRule.FindLostZeroProblem(mobile) is null);

    [Theory]
    [InlineData(StudentStatus.Active, null, null, null, null, null, null)]
    [InlineData(StudentStatus.Active, "2026-07-01", null, null, null, null, "active student")]
    [InlineData(StudentStatus.Withdrawn, "2026-07-01", "R", null, null, null, null)]
    [InlineData(StudentStatus.Withdrawn, null, "R", null, null, null, "approval reference")]
    [InlineData(StudentStatus.Withdrawn, "2026-07-01", null, null, null, null, "approval reference")]
    [InlineData(StudentStatus.Withdrawn, "2024-01-07", "R", null, null, null, "joined the present batch and today")]
    [InlineData(StudentStatus.Withdrawn, "2027-01-11", "R", null, null, null, "joined the present batch and today")]
    [InlineData(StudentStatus.Withdrawn, "2026-07-01", "R", null, 2027, 1, "Only a student who awaits")]
    [InlineData(StudentStatus.Expelled, "2026-07-01", "R", "2027-06-30", null, null, "Only a suspended student")]
    [InlineData(StudentStatus.AwaitingReadmission, "2026-07-01", "R", null, 2027, 1, null)]
    [InlineData(StudentStatus.AwaitingReadmission, "2026-07-01", "R", null, 2027, null, "expected back")]
    [InlineData(StudentStatus.AwaitingReadmission, "2026-07-01", "R", null, null, 1, "expected back")]
    [InlineData(StudentStatus.Suspended, "2026-07-01", "R", "2027-06-30", 2027, 2, null)]
    [InlineData(StudentStatus.Suspended, "2026-07-01", "R", null, 2027, 2, "last day of the suspension")]
    [InlineData(StudentStatus.Suspended, "2026-07-01", "R", "2026-07-01", 2027, 2, "last day of the suspension")]
    public void BR44_A_migrated_status_other_than_Active_has_its_date_approval_and_return(
        StudentStatus status, string? since, string? reference, string? until, int? year, int? semester, string? expected) =>
        Check(expected, StudentImportRule.FindStatusProblem(new MigratedStatus(status, Date(since), reference, Date(until), year, semester), Admitted, Today));

    [Theory]
    [InlineData("tahsin@example.com", true)]
    [InlineData("tahsin", false)]
    [InlineData("tahsin @example.com", false)]
    [InlineData("Tahsin <tahsin@example.com>", false)]
    public void SR18_An_email_address_can_receive_a_message(string email, bool fits) => Assert.Equal(fits, ContactFormat.FindEmailProblem(email) is null);

    [Theory]
    [InlineData("01712345678", true)]
    [InlineData("+8801712345678", true)]
    [InlineData("0171234", false)]
    [InlineData("01712-345678", false)]
    public void SR18_A_mobile_number_has_digits_only(string mobile, bool fits) => Assert.Equal(fits, ContactFormat.FindMobileProblem(mobile) is null);

    [Fact]
    public void FRSTU01_The_blood_groups_are_the_eight_of_Section_11_2()
    {
        Assert.Equal(8, BloodGroups.All.Count);
        Assert.All(BloodGroups.All, group => Assert.Null(BloodGroups.FindProblem(group)));
        Assert.NotNull(BloodGroups.FindProblem("C+"));
    }

    private static DateOnly? Date(string? text) => text is null ? null : DateOnly.ParseExact(text, "yyyy-MM-dd", System.Globalization.CultureInfo.InvariantCulture);

    private static void Check(string? expected, string? problem)
    {
        if (expected is null)
            Assert.Null(problem);
        else
            Assert.Contains(expected, problem);
    }
}
