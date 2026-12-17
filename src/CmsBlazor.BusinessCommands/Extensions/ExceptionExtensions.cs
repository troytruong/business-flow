namespace CmsBlazor.BusinessCommands.Extensions;

// The units of work wrap what they throw -- SaveChangesAsync in a plain Exception, and
// ExecuteInTransactionAsync in a RepositoryException -- so a handler expecting a particular failure
// (a unique-index DbUpdateException, or its own abort exception thrown to roll a transaction back)
// must look through the wrappers: catch (Exception ex) when (ex.Has<DbUpdateException>()).
public static class ExceptionExtensions
{
    // The first exception of type T in the chain (the exception itself, then its inner ones); null
    // when there's none.
    public static T Find<T>(this Exception exception)
        where T : Exception
    {
        for (var current = exception; current != null; current = current.InnerException)
        {
            if (current is T match)
            {
                return match;
            }
        }

        return null;
    }

    public static bool Has<T>(this Exception exception)
        where T : Exception
        => exception.Find<T>() != null;
}
