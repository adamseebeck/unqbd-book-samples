public record ErrorResponse(
    string Type,
    string Title,
    int Status,
    string Detail,
    string Instance,
    string CorrelationId,
    Dictionary<string, string[]>? Errors = null
);
