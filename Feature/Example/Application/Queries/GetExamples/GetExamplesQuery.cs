using ServiceTemplate.Common;
using ServiceTemplate.Feature.Example.Application.Dtos;
using MediatR;

namespace ServiceTemplate.Feature.Example.Application.Queries.GetExamples;

public sealed record GetExamplesQuery : IRequest<RequestResponse<IReadOnlyList<ExampleResponse>>>;
