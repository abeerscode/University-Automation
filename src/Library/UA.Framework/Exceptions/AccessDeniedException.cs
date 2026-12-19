namespace UA.Framework.Exceptions;

/// <summary>The current user is outside the role, department, assignment or ownership scope of the action (SR-04).</summary>
public class AccessDeniedException(string message) : Exception(message);
