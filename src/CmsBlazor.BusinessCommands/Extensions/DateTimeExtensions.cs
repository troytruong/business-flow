namespace CmsBlazor.BusinessCommands.Extensions;

public static class DateTimeExtensions
{
    // Npgsql writes timestamptz from UTC only: a value without a zone is taken to BE UTC.
    public static DateTime AsUtc(this DateTime value) => value.Kind switch
    {
        DateTimeKind.Utc => value,
        DateTimeKind.Local => value.ToUniversalTime(),
        _ => DateTime.SpecifyKind(value, DateTimeKind.Utc)
    };
}
