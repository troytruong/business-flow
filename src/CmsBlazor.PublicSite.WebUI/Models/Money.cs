using System.Globalization;

namespace CmsBlazor.PublicSite.WebUI.Models;

// Plain @value interpolation and "C2"/"N2" format strings without an explicit culture use the
// server process's OS/culture settings, not a fixed one -- on a non-en-AU host that silently
// renders "$" as a different currency symbol and "," as the decimal separator instead of ".".
// NDIS pricing/quantities/dates should render the same way regardless of where this app happens
// to be hosted, so every numeric/date display in this project must go through here.
public static class AppFormat
{
    public static readonly CultureInfo Culture = CultureInfo.GetCultureInfo("en-AU");

    public static string Money(decimal value) => value.ToString("C2", Culture);

    public static string Quantity(decimal value) => value.ToString("0.##", Culture);

    // A price in a real currency, by its code: "1.00 AUD".
    public static string Price(decimal value, string currencyCode) => $"{value.ToString("N2", Culture)} {currencyCode}";

    public static string DateTime(DateTime value) => value.ToLocalTime().ToString("d MMM yyyy, h:mm tt", Culture);
}
