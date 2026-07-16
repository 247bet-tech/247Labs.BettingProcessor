using ServiceTemplate.Common;
using MediatR;

namespace ServiceTemplate.Feature.Example.Application.Commands.DeleteExample;

public sealed record DeleteExampleCommand(string ExampleId)
    : IRequest<RequestResponse<string>>;
