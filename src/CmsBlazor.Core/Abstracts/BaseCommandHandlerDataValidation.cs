using System.Reflection;
using CmsBlazor.Core.Attributes;
using MediatR;

namespace CmsBlazor.Core.Abstracts;
public abstract class BaseCommandHandlerDataValidation<TCommand,TSealedResponse>
where TCommand : IRequest<TSealedResponse>
where TSealedResponse : BaseApiResponse<TSealedResponse>, new()
{
    protected TSealedResponse Response { get; } = new TSealedResponse();
    protected readonly TCommand _command;

    protected BaseCommandHandlerDataValidation(TCommand command)
    {
        _command = command;
    }

    public virtual async Task<TSealedResponse> ValidateCommandHandlerDataAsync(
        CancellationToken cancellationToken = default)
    {
        // GetMethods() with no BindingFlags only returns public methods, so "m.IsPrivate" here was
        // always filtering an empty set -- every [CommandDataValidationMethod]-decorated private
        // method (e.g. PageCreateCommandValidationHandler's duplicate-title check) was dead code,
        // silently never invoked; ValidateCommandHandlerDataAsync always fell through to
        // Response.Ok() regardless of what the concrete validator actually checked.
        var methods = GetType().GetMethods(BindingFlags.Instance | BindingFlags.NonPublic)
            .Where(m =>
            m.IsPrivate
            && m.ReturnType == typeof(Task<TSealedResponse>)
            && m.GetCustomAttribute(typeof(CommandDataValidationMethodAttribute), false) != null)
            .OrderBy(m => m.GetCustomAttribute<CommandDataValidationMethodAttribute>().Order)
        .ToList();

        foreach (var method in methods)
        {
            var result = await (Task<TSealedResponse>)method.Invoke(this, [cancellationToken]);
            if (!result.Success)
            {
                return result;
            }
        }

        return Response.Ok();
    }
}