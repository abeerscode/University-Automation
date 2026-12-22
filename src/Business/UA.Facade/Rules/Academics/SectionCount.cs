namespace UA.Facade.Rules.Academics;

/// <summary>
/// BR-03: a department admits its seats per intake in sections of the section size, by roll ranges (1–40, 41–80,
/// 81–120 at the defaults). Both values are configuration parameters. When the seats are not a multiple of the
/// section size, the last section takes the rest (Q-31).
/// </summary>
public static class SectionCount
{
    /// <summary>The number of sections of an intake.</summary>
    /// <exception cref="ArgumentOutOfRangeException">The seats are negative or the section size is not positive.</exception>
    public static int For(int seats, int sectionSize)
    {
        ArgumentOutOfRangeException.ThrowIfNegative(seats);
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(sectionSize);
        return (seats + sectionSize - 1) / sectionSize;
    }
}
