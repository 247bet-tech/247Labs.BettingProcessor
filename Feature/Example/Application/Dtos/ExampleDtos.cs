namespace ServiceTemplate.Feature.Example.Application.Dtos;

public sealed record ExampleResponse(
    string Id,
    string Name,
    string? Description,
    DateTimeOffset CreatedAt
);

public sealed class CreateExampleRequest
{
    public string Name { get; init; } = string.Empty;
    public string? Description { get; init; }
}

public sealed class UpdateExampleRequest
{
    public string Name { get; init; } = string.Empty;
    public string? Description { get; init; }
}
