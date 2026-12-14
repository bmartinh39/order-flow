namespace OrderFlow.Api.Domain;

/// <summary>A business rule was violated, e.g. paying for a cancelled order.</summary>
public sealed class DomainException(string message) : Exception(message);
