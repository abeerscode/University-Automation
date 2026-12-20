using UA.Entities.Administration;

namespace UA.Facade.Rules.Administration;

/// <summary>The second step at sign-in: a code that is sent to the person (FR-SEC-02).</summary>
public static class SignInCode
{
    public const int MaxAttempts = 5;

    public static readonly TimeSpan Lifetime = TimeSpan.FromMinutes(10);

    /// <summary>The code was sent, was not used, is not too old and was not guessed at too often.</summary>
    public static bool IsInForce(VerificationToken code, DateTimeOffset now) =>
        code.TokenHash is not null && code.UsedAt is null && code.ExpiresAt > now && code.AttemptCount < MaxAttempts;
}
