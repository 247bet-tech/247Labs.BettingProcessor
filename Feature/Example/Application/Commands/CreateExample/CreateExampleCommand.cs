using ServiceTemplate.Common;
using ServiceTemplate.Feature.Example.Application.Dtos;
using MediatR;

namespace ServiceTemplate.Feature.Example.Application.Commands.CreateExample;

public sealed record CreateExampleCommand(
    string Name,
    string? Description
) : IRequest<RequestResponse<ExampleResponse>>;
