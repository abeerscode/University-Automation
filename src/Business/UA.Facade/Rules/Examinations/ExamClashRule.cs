namespace UA.Facade.Rules.Examinations;

/// <summary>A paper that a student sits on a day.</summary>
/// <param name="EntryId">The line of the entry form.</param>
/// <param name="ExamCourseId">The paper.</param>
/// <param name="IsRegular">A course of the running semester, not a retake, an improvement or a special examination.</param>
/// <param name="IsMakeUp">It is on a make-up day already.</param>
public sealed record StudentSitting(int EntryId, string StudentId, int ExamCourseId, string Code, bool IsRegular, bool IsMakeUp, DateOnly Date, SittingTime Time);

/// <summary>Two papers of a student at the same time.</summary>
/// <param name="Stays">The paper that the student sits at its ordinary time.</param>
/// <param name="Moves">The second paper, for a make-up day.</param>
public sealed record ExamClash(StudentSitting Stays, StudentSitting Moves);

/// <summary>FR-EXM-07, BR-34: a student cannot sit two papers at the same time; the second one is sat on a make-up day after the examination period.</summary>
public static class ExamClashRule
{
    public const string RuleId = "BR-34";

    /// <summary>
    /// The clashes of each student. The regular paper stays where the batch sits it, and the retake, improvement or special paper moves. Of two papers of the same
    /// kind the one that is on a make-up day already moves, otherwise the later code. A paper that moves is named once, also when it clashes twice.
    /// </summary>
    public static IReadOnlyList<ExamClash> FindClashes(IEnumerable<StudentSitting> sittings)
    {
        var clashes = new List<ExamClash>();
        foreach (var day in sittings.GroupBy(s => (s.StudentId, s.Date)).Where(g => g.Count() > 1).OrderBy(g => g.Key.Date).ThenBy(g => g.Key.StudentId, StringComparer.Ordinal))
        {
            var staying = new List<StudentSitting>();
            // Two old courses can lead to one paper of a newer curriculum, which is sat once.
            foreach (var paper in day.OrderBy(s => !s.IsRegular).ThenBy(s => s.IsMakeUp).ThenBy(s => s.Code, StringComparer.Ordinal).ThenBy(s => s.EntryId).DistinctBy(s => s.ExamCourseId))
                if (staying.Find(s => s.Time.Overlaps(paper.Time)) is { } other)
                    clashes.Add(new ExamClash(other, paper));
                else
                    staying.Add(paper);
        }

        return clashes;
    }

    /// <summary>Whether these students can sit a paper then on a make-up day. Returns the reason to refuse, or null.</summary>
    /// <param name="students">Those who are to sit it.</param>
    /// <param name="examCourseId">The paper; where its students sit it now does not count.</param>
    /// <param name="day">The make-up day.</param>
    /// <param name="time">From when to when.</param>
    /// <param name="all">What these students and all others sit.</param>
    /// <param name="seats">The seats of all halls together.</param>
    public static string? FindMakeUpProblem(IReadOnlyCollection<string> students, int examCourseId, DateOnly day, SittingTime time, IReadOnlyCollection<StudentSitting> all, int seats)
    {
        var then = all.Where(s => s.Date == day && s.Time.Overlaps(time) && !(s.ExamCourseId == examCourseId && students.Contains(s.StudentId))).ToList();
        List<StudentSitting> busy = [.. then.Where(s => students.Contains(s.StudentId)).DistinctBy(s => s.StudentId)];
        if (busy.Count > 0)
            return $"{string.Join(", ", busy.Select(s => $"{s.StudentId} sits {s.Code}"))} at this time. Choose another time.";
        var needed = then.Select(s => s.StudentId).Distinct().Count() + students.Count;
        return needed > seats ? $"The halls have {seats} seats, and {needed} students would sit at this time. Choose another time." : null;
    }
}
