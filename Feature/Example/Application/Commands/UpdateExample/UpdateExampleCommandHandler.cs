using ServiceTemplate.Common;
using ServiceTemplate.Common.Exceptions;
using ServiceTemplate.Database;
using ServiceTemplate.Feature.Example.Application.Dtos;
using MediatR;
using Microsoft.EntityFrameworkCore;

namespace ServiceTemplate.Feature.Example.Application.Commands.UpdateExample;

public sealed class UpdateExampleCommandHandler(AppDbContext db)
    : IRequestHandler<UpdateExampleCommand, RequestResponse<ExampleResponse>>
{
    public async Task<RequestResponse<ExampleResponse>> Handle(
        UpdateExampleCommand command, CancellationToken cancellationToken)
    {
        Entities.Example? example = await db.Examples
            .FirstOrDefaultAsync(e => e.Id == command.ExampleId, cancellationToken);

        if (example is null) throw NotFoundException.For("Example", command.ExampleId).DumpLocation();

        string trimmedName = command.Name.Trim();
        bool nameConflict = await db.Examples.AnyAsync(
            e => e.Id != command.ExampleId && e.Name.ToLower() == trimmedName.ToLower(),
            cancellationToken);

        if (nameConflict)
            throw ConflictException.For(ResponseMessages.Example.AlreadyExists(trimmedName)).DumpLocation();

        example.Name = trimmedName;
        example.Description = command.Description?.Trim();
        example.UpdatedAt = DateTimeOffset.UtcNow;

        await db.SaveChangesAsync(cancellationToken);

        return new RequestResponse<ExampleResponse>
        {
            ResponseCode = 200,
            ResponseMessage = ResponseMessages.Example.Updated,
            ResponseData = new ExampleResponse(example.Id, example.Name, example.Description, example.CreatedAt),
        };
    }
}
