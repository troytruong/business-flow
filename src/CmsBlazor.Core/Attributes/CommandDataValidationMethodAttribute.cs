namespace CmsBlazor.Core.Attributes;

[AttributeUsage(AttributeTargets.Method, Inherited = false, AllowMultiple = false)]
public sealed class CommandDataValidationMethodAttribute : Attribute
{
    public string MethodName { get; }
    public int Order { get; }
    public CommandDataValidationMethodAttribute(int order)
    {
        Order = order;
    }

    public CommandDataValidationMethodAttribute(int order, string methodName) : this(order)
    {
        MethodName = methodName;
    }
}