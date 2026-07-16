using ServiceTemplate.Common;
using ServiceTemplate.Common.Exceptions;
using ServiceTemplate.Database;
using MediatR;
using Microsoft.EntityFrameworkCore;

namespace ServiceTemplate.Feature.Example.Application.Commands.DeleteExample;

public sealed class DeleteExampleCommandHandler(AppDbContext db)
    : IRequestHandler<DeleteExampleCommand, RequestResponse<string>>
{
    public async Task<RequestResponse<string>> Handle(
        DeleteExampleCommand command, CancellationToken cancellationToken)
    {
        Entities.Example? example = await db.Examples
            .FirstOrDefaultAsync(e => e.Id == command.ExampleId, cancellationToken);

        if (example is null) throw NotFoundException.For("Example", command.ExampleId).DumpLocation();

        db.Examples.Remove(example);
        await db.SaveChangesAsync(cancellationToken);

        return new RequestResponse<string>
        {
            ResponseCode = 200,
            ResponseMessage = ResponseMessages.Example.Deleted,
            ResponseData = example.Id,
        };
    }
}
