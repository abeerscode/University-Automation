namespace UA.Web.UI.Tests.DemoData;

/// <summary>The rooms, holidays and semester dates of the demo university.</summary>
internal static class DemoCampus
{
    /// <summary>Building, name, type, capacity, seat rows and seat columns.</summary>
    public static (string Building, string Name, string Type, int Capacity, int? Rows, int? Columns)[] Rooms { get; } =
    [
        ("Academic Building 1", "101", "Classroom", 50, null, null),
        ("Academic Building 1", "102", "Classroom", 50, null, null),
        ("Academic Building 1", "103", "Classroom", 45, null, null),
        ("Academic Building 1", "201", "Classroom", 60, 10, 6),
        ("Academic Building 1", "202", "Classroom", 60, 10, 6),
        ("Academic Building 1", "Software Laboratory", "Laboratory", 40, null, null),
        ("Academic Building 1", "Networking Laboratory", "Laboratory", 40, null, null),
        ("Academic Building 2", "301", "Classroom", 50, null, null),
        ("Academic Building 2", "302", "Classroom", 50, null, null),
        ("Academic Building 2", "303", "Classroom", 45, null, null),
        ("Academic Building 2", "Language Laboratory", "Laboratory", 40, null, null),
        ("Engineering Workshop", "Materials Laboratory", "Laboratory", 30, null, null),
        ("Engineering Workshop", "Fluid Mechanics Laboratory", "Laboratory", 30, null, null),
        ("Central Auditorium", "Hall A", "ExaminationHall", 200, 20, 10),
        ("Central Auditorium", "Hall B", "ExaminationHall", 120, 15, 8)
    ];

    /// <summary>The holidays of a semester. The Eid and Puja days follow the moon, so they are known only for these years.</summary>
    public static IEnumerable<(string Title, DateOnly Start, DateOnly End)> HolidaysOf(int year, int semesterNo)
    {
        (string Title, DateOnly Start, DateOnly End)[] all =
        [
            Day("Shaheed Day and International Mother Language Day", year, 2, 21),
            Day("Independence Day", year, 3, 26),
            Day("Pohela Boishakh", year, 4, 14),
            Day("May Day", year, 5, 1),
            Day("Victory Day", year, 12, 16),
            Day("Christmas Day", year, 12, 25),
            Day("Eid-e-Miladunnabi", 2026, 8, 26),
            ("Durga Puja", new(2026, 10, 20), new(2026, 10, 21)),
            ("Eid-ul-Fitr", new(2027, 3, 9), new(2027, 3, 13)),
            ("Eid-ul-Adha", new(2027, 5, 16), new(2027, 5, 19))
        ];
        return all.Where(holiday => holiday.Start.Year == year && holiday.Start.Month > 6 == (semesterNo == 2)).OrderBy(holiday => holiday.Start);
    }

    /// <summary>
    /// The dates that the Registrar sets: 15 weeks of teaching from the first Sunday after the first days of the semester,
    /// one week of leave, four weeks of examinations and three make-up days.
    /// </summary>
    public static IReadOnlyList<(string Type, DateOnly Start, DateOnly End)> DatesOf(DateOnly semesterStart)
    {
        var sunday = semesterStart.AddDays(4);
        while (sunday.DayOfWeek != DayOfWeek.Sunday)
            sunday = sunday.AddDays(1);
        return
        [
            ("Teaching", Week(0), Week(14, 4)),
            ("SemesterFeeDue", Week(4), Week(4)),
            ("AttendanceLock", Week(14, 4), Week(14, 4)),
            ("ExamEntryForm", Week(12), Week(12, 4)),
            ("LateExamEntryForm", Week(13), Week(13, 4)),
            ("ExaminationFeeDue", Week(13, 4), Week(13, 4)),
            ("PreparatoryLeave", Week(15), Week(15, 6)),
            ("ExaminationPeriod", Week(16), Week(19, 4)),
            ("MakeUpDays", Week(20), Week(20, 2)),
            ("ResultDue", Week(24), Week(24))
        ];

        DateOnly Week(int number, int day = 0) => sunday.AddDays(7 * number + day);
    }

    private static (string, DateOnly, DateOnly) Day(string title, int year, int month, int day) =>
        (title, new(year, month, day), new(year, month, day));
}
