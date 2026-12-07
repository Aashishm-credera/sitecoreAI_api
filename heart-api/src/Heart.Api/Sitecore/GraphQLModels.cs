namespace Heart.Api.Sitecore;

internal sealed record GraphQLRequest(string Query, object? Variables);

internal sealed record GraphQLResponse<T>(T? Data, IReadOnlyList<GraphQLError>? Errors);

internal sealed record GraphQLError(string Message);

internal sealed record PageInfo(bool HasNext, string? EndCursor);

internal sealed record Page<T>(PageInfo PageInfo, IReadOnlyList<T> Results);
