using ServiceTemplate.Common;
using ServiceTemplate.Common.Exceptions;
using ServiceTemplate.Database;
using ServiceTemplate.Feature.Example.Application.Dtos;
using MediatR;
using Microsoft.EntityFrameworkCore;

namespace ServiceTemplate.Feature.Example.Application.Commands.CreateExample;

public sealed class CreateExampleCommandHandler(AppDbContext db)
    : IRequestHandler<CreateExampleCommand, RequestResponse<ExampleResponse>>
{
    public async Task<RequestResponse<ExampleResponse>> Handle(CreateExampleCommand command, CancellationToken cancellationToken)
    {
        string trimmedName = command.Name.Trim();
        bool exists = await db.Examples.AnyAsync(
            e => e.Name.ToLower() == trimmedName.ToLower(), cancellationToken);

        if (exists)
            throw ConflictException.For(ResponseMessages.Example.AlreadyExists(trimmedName)).DumpLocation();

        Entities.Example example = new()
        {
            Name = trimmedName,
            Description = command.Description?.Trim(),
        };

        db.Examples.Add(example);
        await db.SaveChangesAsync(cancellationToken);

        return new RequestResponse<ExampleResponse>
        {
            ResponseCode = 201,
            ResponseMessage = ResponseMessages.Example.Created,
            ResponseData = new ExampleResponse(example.Id, example.Name, example.Description, example.CreatedAt),
        };
    }
}
