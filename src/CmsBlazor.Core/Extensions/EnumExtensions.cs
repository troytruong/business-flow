using System.ComponentModel;
using System.Reflection;

namespace CmsBlazor.Core.Extensions;

public static class EnumExtensions
{
    // Falls back to the member's own name when it carries no [Description] -- callers never have
    // to special-case an undecorated member.
    public static string GetDescription(this Enum value)
    {
        var name = value.ToString();
        var field = value.GetType().GetField(name);
        var description = field?.GetCustomAttribute<DescriptionAttribute>()?.Description;
        return description ?? name;
    }
}
