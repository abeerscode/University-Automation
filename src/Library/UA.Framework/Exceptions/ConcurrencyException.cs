namespace UA.Framework.Exceptions;

/// <summary>Someone else changed the record after it was read (SR-12).</summary>
public class ConcurrencyException(Exception? innerException = null) : Exception(DefaultMessage, innerException)
{
    public const string DefaultMessage =
        "Someone else changed this record while you were working on it. Open the record again and repeat your change.";
}
