using System.Globalization;
using Microsoft.EntityFrameworkCore;
using UA.DataAccess.Interface.Common;
using UA.Entities.Administration;
using UA.Entities.Administration.Enums;
using UA.Entities.Finance;
using UA.Entities.Finance.Enums;
using UA.Facade.DTO.Administration;
using UA.Facade.Implementation.Administration;
using UA.Facade.Rules.Administration;

namespace UA.Facade.Implementation.Finance;

/// <summary>
/// IMPORT-2 (FR-SEC-14): what the students of the running batches still owe from the time before the system, one row and one due for each student.
/// An overdue one stops the next registration as every other due does (BR-39). No message is sent.
/// </summary>
internal sealed class OpeningBalanceImport(IRepository<LedgerAccount> accounts, IRepository<Due> dues, LedgerBook book) : IImportHandler
{
    private const string Id = "Student ID";
    private const string Amount = "Amount";
    private const string PayUntil = "Due date";
    private const string For = "What it is for";
    private const string Prefix = "Opening balance";
    private const int MaxFor = 150;

    /// <summary>The limit of the page of a bank deposit is far below this; a higher number is a typing mistake.</summary>
    private const decimal MaxAmount = 10_000_000m;

    public ImportType Type => ImportType.OpeningBalance;

    public string Name => "Outstanding dues";

    public string Description => "One row for each student who still owes something from before the system: the sum of it. Import the students before. A student without dues has no row.";

    public IReadOnlyList<ImportColumn> Columns { get; } =
    [
        new(Id, "The student ID with 8 digits.", "24101041"),
        new(Amount, "All that is still to pay, in Taka.", "12500.00"),
        new(PayUntil, "Year-month-day: the last day to pay. After it the student cannot register.", "2026-12-31"),
        new(For, "What the student reads.", "Semester fee of 2026, Semester 1", false)
    ];

    public async Task<Func<ImportBatch, Task>> CheckAsync(IReadOnlyList<ImportRow> rows, CancellationToken cancellationToken)
    {
        var ids = rows.ToDictionary(r => r.RowNo, r => r.Text(Id) ?? "");
        var named = ids.Values.Distinct().ToList();
        var known = await accounts.Query().Include(a => a.Student).Where(a => a.StudentId != null && named.Contains(a.StudentId)).ToDictionaryAsync(a => a.StudentId!, cancellationToken);
        var having = (await dues.Query().Where(d => d.ImportBatchId != null && d.Status != DueStatus.Cancelled && d.LedgerAccount.StudentId != null && named.Contains(d.LedgerAccount.StudentId))
            .Select(d => d.LedgerAccount.StudentId!).ToListAsync(cancellationToken)).ToHashSet();
        var inFile = new Dictionary<string, int>();
        var made = new List<(LedgerAccount Account, decimal Amount, DateOnly PayUntil, string Text)>();

        foreach (var row in rows)
        {
            var (id, amount, day, text) = (ids[row.RowNo], row.Number(Amount), row.Date(PayUntil), row.Text(For));
            if (amount is { } value)
                row.Check(Amount, value <= 0 ? "The amount must be more than 0. Remove the row of a student who owes nothing."
                    : value > MaxAmount ? "The amount is too high for one student. Correct it."
                    : decimal.Round(value, 2) != value ? "Money has at most 2 decimals. Correct the amount."
                    : null);
            if (text?.Length > MaxFor)
                row.Refuse(For, $"Use at most {MaxFor} characters.");
            if (id.Length == 0) // reported while the text was read
                continue;
            var account = known.GetValueOrDefault(id);
            var isRight = row.Check(Id,
                account is null ? "There is no student with this ID. Correct it, or import the student first."
                : having.Contains(id) ? "This student has an opening balance already. Leave the row out."
                : inFile.TryGetValue(id, out var other) ? $"Row {other} has the same student. Add the amounts up in one row."
                : null);
            inFile.TryAdd(id, row.RowNo);
            if (isRight && amount is not null && day is not null)
                made.Add((account!, amount.Value, day.Value, text is null ? Prefix : $"{Prefix}: {text}"));
        }

        return async import =>
        {
            foreach (var (account, amount, payUntil, text) in made)
                await book.AddOpeningBalanceAsync(account, amount, payUntil, text, import, cancellationToken);
        };
    }

    public async Task<IReadOnlyList<ImportedGroupDto>> FindImportedAsync(int importBatchId, CancellationToken cancellationToken)
    {
        var found = await dues.Query().Where(d => d.ImportBatchId == importBatchId && d.Status != DueStatus.Cancelled)
            .GroupBy(d => new { d.LedgerAccount.Student!.Section.Batch.Program.Code, d.LedgerAccount.Student.Section.Batch.AdmissionYear })
            .Select(g => new { g.Key.Code, g.Key.AdmissionYear, Count = g.Count(), Sum = g.Sum(d => d.Amount) }).ToListAsync(cancellationToken);
        return
        [
            .. found.OrderBy(g => g.Code, StringComparer.Ordinal).ThenBy(g => g.AdmissionYear).Select(g => new ImportedGroupDto($"{g.Code}, batch of {g.AdmissionYear}", g.Count,
                string.Create(CultureInfo.InvariantCulture, $"Together ৳ {g.Sum:#,##0.00}")))
        ];
    }
}
