using ServiceTemplate.Common;
using ServiceTemplate.Feature.Example.Application.Dtos;
using MediatR;

namespace ServiceTemplate.Feature.Example.Application.Commands.UpdateExample;

public sealed record UpdateExampleCommand(
    string ExampleId,
    string Name,
    string? Description
) : IRequest<RequestResponse<ExampleResponse>>;
