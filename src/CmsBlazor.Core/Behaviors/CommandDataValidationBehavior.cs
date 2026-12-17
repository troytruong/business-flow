using System.Collections.Concurrent;
using CmsBlazor.Core.Abstracts;
using CmsBlazor.Core.Interfaces;
using MediatR;
using Microsoft.Extensions.DependencyInjection;

namespace CmsBlazor.Core.Behaviors;

// Runs a request's data validation before its handler: the BaseCommandHandlerDataValidation
// subclass for that request, if it has one -- the checks that need the database (does it exist, is
// the code taken, ...). The first failing check answers instead of the handler, with the feature's
// own response and error code. Request-shape checks (annotations) already ran at the API boundary.
//
// Registered on each host's MediatR pipeline (AddOpenBehavior), so a handler never calls it.
public sealed class CommandDataValidationBehavior<TRequest, TResponse> : IPipelineBehavior<TRequest, TResponse>
    where TRequest : notnull
{
    // Per request type: its validator, or null when it has none. Found once, by scanning the
    // request's own assembly.
    private static readonly ConcurrentDictionary<Type, Type> Validators = new();

    private readonly IServiceProvider _serviceProvider;

    public CommandDataValidationBehavior(IServiceProvider serviceProvider)
    {
        _serviceProvider = serviceProvider;
    }

    public async Task<TResponse> Handle(TRequest request, RequestHandlerDelegate<TResponse> next, CancellationToken cancellationToken)
    {
        var validatorType = Validators.GetOrAdd(typeof(TRequest), _ => FindValidator());
        if (validatorType == null)
        {
            return await next(cancellationToken);
        }

        var validator = ActivatorUtilities.CreateInstance(_serviceProvider, validatorType, request);
        var validate = validatorType.GetMethod("ValidateCommandHandlerDataAsync", [typeof(CancellationToken)]);
        var result = await (Task<TResponse>)validate!.Invoke(validator, [cancellationToken])!;

        return result is IApiResponse { Success: false } ? result : await next(cancellationToken);
    }

    private static Type FindValidator()
    {
        var validators = typeof(TRequest).Assembly.GetTypes()
            .Where(t => t is { IsClass: true, IsAbstract: false } && ValidatesThisRequest(t))
            .ToList();

        return validators.Count switch
        {
            0 => null,
            1 => validators[0],
            _ => throw new InvalidOperationException(
                $"More than one data validation is defined for {typeof(TRequest).Name}: {string.Join(", ", validators.Select(v => v.Name))}.")
        };
    }

    private static bool ValidatesThisRequest(Type type)
    {
        for (var baseType = type.BaseType; baseType != null; baseType = baseType.BaseType)
        {
            if (baseType.IsGenericType
                && baseType.GetGenericTypeDefinition() == typeof(BaseCommandHandlerDataValidation<,>))
            {
                var arguments = baseType.GetGenericArguments();
                return arguments[0] == typeof(TRequest) && arguments[1] == typeof(TResponse);
            }
        }

        return false;
    }
}
