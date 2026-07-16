using ServiceTemplate.Common;
using ServiceTemplate.Database;
using ServiceTemplate.Feature.Example.Application.Dtos;
using MediatR;
using Microsoft.EntityFrameworkCore;

namespace ServiceTemplate.Feature.Example.Application.Queries.GetExamples;

public sealed class GetExamplesQueryHandler(AppDbContext db)
    : IRequestHandler<GetExamplesQuery, RequestResponse<IReadOnlyList<ExampleResponse>>>
{
    public async Task<RequestResponse<IReadOnlyList<ExampleResponse>>> Handle(
        GetExamplesQuery query, CancellationToken cancellationToken)
    {
        IReadOnlyList<ExampleResponse> examples = await db.Examples
            .AsNoTracking()
            .OrderBy(e => e.Name)
            .Select(e => new ExampleResponse(e.Id, e.Name, e.Description, e.CreatedAt))
            .ToListAsync(cancellationToken);

        return new RequestResponse<IReadOnlyList<ExampleResponse>>
        {
            ResponseCode = 200,
            ResponseMessage = ResponseMessages.Success,
            ResponseData = examples,
        };
    }
}
