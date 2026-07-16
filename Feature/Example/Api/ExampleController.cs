using ServiceTemplate.Common;
using ServiceTemplate.Feature.Example.Application.Commands.CreateExample;
using ServiceTemplate.Feature.Example.Application.Commands.DeleteExample;
using ServiceTemplate.Feature.Example.Application.Commands.UpdateExample;
using ServiceTemplate.Feature.Example.Application.Dtos;
using ServiceTemplate.Feature.Example.Application.Queries.GetExamples;
using ServiceTemplate.Feature.Example.Application.Queries.GetExampleById;
using MediatR;
using Microsoft.AspNetCore.Mvc;
using Swashbuckle.AspNetCore.Annotations;

namespace ServiceTemplate.Feature.Example.Api;

/// <summary>
/// Reference implementation of a vertical slice: one controller, one command/query
/// per action, one handler each, talking straight to <c>AppDbContext</c>. Copy this
/// folder as the starting point for a new feature and rename throughout.
/// </summary>
[Route("api/v{version:apiVersion}/[controller]")]
public sealed class ExampleController(ISender sender) : BaseController
{
    [SwaggerOperation(Summary = "List examples", Description = "Returns all examples.")]
    [HttpGet]
    [ProducesResponseType<RequestResponse<IReadOnlyList<ExampleResponse>>>(StatusCodes.Status200OK)]
    public async Task<IActionResult> GetAll(CancellationToken cancellationToken)
    {
        RequestResponse<IReadOnlyList<ExampleResponse>> result =
            await sender.Send(new GetExamplesQuery(), cancellationToken);
        return StatusCode(result.ResponseCode, result);
    }

    [SwaggerOperation(Summary = "Get an example", Description = "Returns a single example by ID.")]
    [HttpGet("{id}")]
    [ProducesResponseType<RequestResponse<ExampleResponse>>(StatusCodes.Status200OK)]
    [ProducesResponseType<RequestResponse<string>>(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> GetById(string id, CancellationToken cancellationToken)
    {
        RequestResponse<ExampleResponse> result =
            await sender.Send(new GetExampleByIdQuery(id), cancellationToken);
        return StatusCode(result.ResponseCode, result);
    }

    [SwaggerOperation(Summary = "Create an example", Description = "Creates a new example. Name must be unique.")]
    [HttpPost]
    [ProducesResponseType<RequestResponse<ExampleResponse>>(StatusCodes.Status201Created)]
    [ProducesResponseType<RequestResponse<string>>(StatusCodes.Status409Conflict)]
    [ProducesResponseType<RequestResponse<string>>(StatusCodes.Status422UnprocessableEntity)]
    public async Task<IActionResult> Create([FromBody] CreateExampleRequest request, CancellationToken cancellationToken)
    {
        RequestResponse<ExampleResponse> result = await sender.Send(
            new CreateExampleCommand(request.Name, request.Description), cancellationToken);
        return StatusCode(result.ResponseCode, result);
    }

    [SwaggerOperation(Summary = "Update an example", Description = "Updates the name and description of an existing example.")]
    [HttpPut("{id}")]
    [ProducesResponseType<RequestResponse<ExampleResponse>>(StatusCodes.Status200OK)]
    [ProducesResponseType<RequestResponse<string>>(StatusCodes.Status404NotFound)]
    [ProducesResponseType<RequestResponse<string>>(StatusCodes.Status409Conflict)]
    [ProducesResponseType<RequestResponse<string>>(StatusCodes.Status422UnprocessableEntity)]
    public async Task<IActionResult> Update(
        string id, [FromBody] UpdateExampleRequest request, CancellationToken cancellationToken)
    {
        RequestResponse<ExampleResponse> result = await sender.Send(
            new UpdateExampleCommand(id, request.Name, request.Description), cancellationToken);
        return StatusCode(result.ResponseCode, result);
    }

    [SwaggerOperation(Summary = "Delete an example", Description = "Permanently deletes an example by ID.")]
    [HttpDelete("{id}")]
    [ProducesResponseType<RequestResponse<string>>(StatusCodes.Status200OK)]
    [ProducesResponseType<RequestResponse<string>>(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> Delete(string id, CancellationToken cancellationToken)
    {
        RequestResponse<string> result = await sender.Send(
            new DeleteExampleCommand(id), cancellationToken);
        return StatusCode(result.ResponseCode, result);
    }
}
