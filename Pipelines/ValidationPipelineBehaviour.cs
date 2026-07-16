using System.Net;
using ServiceTemplate.Common;
using FluentValidation;
using MediatR;

namespace ServiceTemplate.Pipelines;

public sealed class ValidationPipelineBehaviour<TRequest, TResponse> : IPipelineBehavior<TRequest, TResponse>
    where TRequest : IRequest<TResponse>
    where TResponse : IRequestResponse, new()
{
    private readonly IEnumerable<IValidator<TRequest>> _validators;

    public ValidationPipelineBehaviour(IEnumerable<IValidator<TRequest>> validators)
    {
        _validators = validators;
    }

    public async Task<TResponse> Handle(TRequest request, RequestHandlerDelegate<TResponse> next, CancellationToken cancellationToken)
    {
        if (_validators.Any())
        {
            ValidationContext<TRequest> context = new(request);

            FluentValidation.Results.ValidationResult[] validationResults = await Task.WhenAll(
                _validators.Select(v => v.ValidateAsync(context, cancellationToken)));

            List<FluentValidation.Results.ValidationFailure> failures = validationResults
                .SelectMany(result => result.Errors)
                .Where(f => f != null)
                .ToList();

            if (failures.Count != 0)
            {
                TResponse response = new()
                {
                    Errors = failures.Select(x => x.ErrorMessage).ToList(),
                    ResponseMessage = ResponseMessages.ValidationFailed,
                    ResponseCode = (int)HttpStatusCode.UnprocessableEntity,
                };
                return response;
            }
        }

        return await next();
    }
}
