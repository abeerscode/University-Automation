using UA.Entities.Academics.Enums;
using UA.Entities.Examinations.Enums;
using UA.Entities.Faculty.Enums;
using UA.Facade.Rules.Examinations;

namespace UA.Facade.Tests.Rules.Examinations;

public class ExamCommitteeRuleTests
{
    [Theory]
    [InlineData(CommitteeRole.Chairman, Designation.AssociateProfessor, true, false, false, null)]
    [InlineData(CommitteeRole.Chairman, Designation.AssistantProfessor, true, true, false, null)] // the Chairman of the department, of any rank
    [InlineData(CommitteeRole.Chairman, Designation.AssistantProfessor, true, false, false, "cannot chair")]
    [InlineData(CommitteeRole.Chairman, Designation.Professor, false, false, false, "does not teach in this department")]
    [InlineData(CommitteeRole.Internal, Designation.AssistantProfessor, true, false, false, null)]
    [InlineData(CommitteeRole.Internal, Designation.Lecturer, true, false, false, "is a lecturer")]
    [InlineData(CommitteeRole.Internal, Designation.Lecturer, true, false, true, null)] // lecturers if needed
    [InlineData(CommitteeRole.Internal, Designation.Professor, false, false, false, "only be the external member")]
    [InlineData(CommitteeRole.External, Designation.AssociateProfessor, false, false, false, null)]
    [InlineData(CommitteeRole.External, Designation.AssistantProfessor, false, false, true, "cannot be the external member")]
    [InlineData(CommitteeRole.External, Designation.Professor, true, false, false, "comes from another department")]
    public void BR30_Every_seat_has_its_rank_and_its_department(CommitteeRole role, Designation rank, bool isOwn, bool isHead, bool lecturers, string? problem)
    {
        var found = ExamCommitteeRule.FindSeatProblem(role, new CommitteeCandidate("Dr. Karim", rank, isOwn, isHead), lecturers);

        if (problem is null)
            Assert.Null(found);
        else
            Assert.Contains(problem, found, StringComparison.Ordinal);
    }

    [Fact]
    public void BR30_A_committee_has_a_chairman_three_internal_members_and_one_external_member()
    {
        CommitteeRole[] complete = [CommitteeRole.Internal, CommitteeRole.Chairman, CommitteeRole.Internal, CommitteeRole.External, CommitteeRole.Internal];

        Assert.True(ExamCommitteeRule.IsComplete(complete));
        for (var i = 0; i < complete.Length; i++)
            Assert.False(ExamCommitteeRule.IsComplete([.. complete.Where((_, j) => j != i)]));
        Assert.False(ExamCommitteeRule.IsComplete([.. complete, CommitteeRole.Internal]));
    }

    [Theory]
    [InlineData("Committee of the 2025 batch, Lecturers are needed", true)]
    [InlineData("Committee of the 2025 batch", false)]
    public void BR30_Lecturers_need_a_note_in_the_approval(string subject, bool allows) => Assert.Equal(allows, ExamCommitteeRule.AllowsLecturers(subject));

    [Fact]
    public void FREXM01_An_examination_needs_a_published_calendar_with_its_dates()
    {
        CalendarEventType[] final = [CalendarEventType.ExamEntryForm, CalendarEventType.ExaminationPeriod];
        CalendarEventType[] special = [CalendarEventType.SpecialExamEntryForm, CalendarEventType.SpecialExamination];

        Assert.Null(ExamEventRule.FindCreateProblem(ExamEventType.SemesterFinal, true, final, false));
        Assert.Contains("not published", ExamEventRule.FindCreateProblem(ExamEventType.SemesterFinal, false, final, false), StringComparison.Ordinal);
        Assert.Contains("no dates", ExamEventRule.FindCreateProblem(ExamEventType.SemesterFinal, true, special, false), StringComparison.Ordinal);
        Assert.Contains("no dates", ExamEventRule.FindCreateProblem(ExamEventType.SemesterFinal, true, final[..1], false), StringComparison.Ordinal);
        Assert.Null(ExamEventRule.FindCreateProblem(ExamEventType.Special, true, [.. final, .. special], true));
        Assert.Contains("no dates", ExamEventRule.FindCreateProblem(ExamEventType.Special, true, final, true), StringComparison.Ordinal);
    }

    [Fact]
    public void BR21_A_special_examination_follows_the_last_semester_of_a_batch() =>
        Assert.Contains("last semester", ExamEventRule.FindCreateProblem(ExamEventType.Special, true, [CalendarEventType.SpecialExamEntryForm, CalendarEventType.SpecialExamination], false),
            StringComparison.Ordinal);

    [Fact]
    public void FREXM01_An_examination_is_named_after_its_semester()
    {
        Assert.Equal("Semester final, July to December 2026", ExamEventRule.NameOf(ExamEventType.SemesterFinal, 2026, 2));
        Assert.Equal("Special examination, January to June 2027", ExamEventRule.NameOf(ExamEventType.Special, 2027, 1));
    }
}
