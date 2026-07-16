using ServiceTemplate.Common;
using ServiceTemplate.Feature.Example.Application.Dtos;
using MediatR;

namespace ServiceTemplate.Feature.Example.Application.Queries.GetExampleById;

public sealed record GetExampleByIdQuery(string ExampleId)
    : IRequest<RequestResponse<ExampleResponse>>;
