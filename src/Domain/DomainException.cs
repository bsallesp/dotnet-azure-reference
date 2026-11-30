namespace Domain;

/// <summary>
/// Raised when a domain invariant is violated. The API translates it into a 400 ProblemDetails.
/// </summary>
public sealed class DomainException(string message) : Exception(message);
