using FluentValidation;
using MediatR;

namespace LogisticsHub.Application.Behaviors;

/// <summary>
/// Corre los validadores de FluentValidation registrados para el mensaje antes de
/// que llegue al handler. Así ningún handler necesita validar entrada: cuando se
/// ejecuta, el comando ya es válido.
/// </summary>
public sealed class ValidationBehavior<TRequest, TResponse> : IPipelineBehavior<TRequest, TResponse>
    where TRequest : notnull
{
    private readonly IEnumerable<IValidator<TRequest>> _validators;

    public ValidationBehavior(IEnumerable<IValidator<TRequest>> validators) => _validators = validators;

    public async Task<TResponse> Handle(
        TRequest request,
        RequestHandlerDelegate<TResponse> next,
        CancellationToken cancellationToken)
    {
        // Las queries no tienen validador; en ese caso se saltea el pipeline.
        if (!_validators.Any())
            return await next();

        var contexto = new ValidationContext<TRequest>(request);

        var errores = (await Task.WhenAll(_validators.Select(v => v.ValidateAsync(contexto, cancellationToken))))
            .SelectMany(resultado => resultado.Errors)
            .Where(error => error is not null)
            .ToList();

        if (errores.Count > 0)
            throw new ValidationException(errores);

        return await next();
    }
}
