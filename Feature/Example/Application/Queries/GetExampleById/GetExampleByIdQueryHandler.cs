using ServiceTemplate.Common;
using ServiceTemplate.Database;
using ServiceTemplate.Feature.Example.Application.Dtos;
using MediatR;
using Microsoft.EntityFrameworkCore;

namespace ServiceTemplate.Feature.Example.Application.Queries.GetExampleById;

public sealed class GetExampleByIdQueryHandler(AppDbContext db)
    : IRequestHandler<GetExampleByIdQuery, RequestResponse<ExampleResponse>>
{
    public async Task<RequestResponse<ExampleResponse>> Handle(
        GetExampleByIdQuery query, CancellationToken cancellationToken)
    {
        ExampleResponse? example = await db.Examples
            .AsNoTracking()
            .Where(e => e.Id == query.ExampleId)
            .Select(e => new ExampleResponse(e.Id, e.Name, e.Description, e.CreatedAt))
            .FirstOrDefaultAsync(cancellationToken);

        if (example is null)
            return new RequestResponse<ExampleResponse>
            {
                ResponseCode = 404,
                ResponseMessage = ResponseMessages.Example.NotFound,
            };

        return new RequestResponse<ExampleResponse>
        {
            ResponseCode = 200,
            ResponseMessage = ResponseMessages.Success,
            ResponseData = example,
        };
    }
}
