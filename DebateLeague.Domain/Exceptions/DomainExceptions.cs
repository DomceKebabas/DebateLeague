namespace DebateLeague.Domain.Exceptions;

/// <summary>
/// A business rule was violated (e.g. "not your turn", "word limit exceeded").
/// Phase 4 maps these to HTTP status codes in one exception handler:
/// DomainException → 400, NotFoundException → 404, ForbiddenException → 403, ConflictException → 409.
/// </summary>
public class DomainException : Exception
{
    public DomainException(string message) : base(message) { }
}

/// <summary>The requested resource does not exist.</summary>
public class NotFoundException : DomainException
{
    public NotFoundException(string message) : base(message) { }
}

/// <summary>The caller is authenticated but not allowed to perform the action.</summary>
public class ForbiddenException : DomainException
{
    public ForbiddenException(string message) : base(message) { }
}

/// <summary>The action conflicts with the current state (e.g. an invalid status transition).</summary>
public class ConflictException : DomainException
{
    public ConflictException(string message) : base(message) { }
}
