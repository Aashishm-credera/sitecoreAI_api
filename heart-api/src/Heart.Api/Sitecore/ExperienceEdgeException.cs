namespace Heart.Api.Sitecore;

/// <summary>Raised when Experience Edge returns a non-success status or GraphQL errors.</summary>
public sealed class ExperienceEdgeException(string message) : Exception(message);
