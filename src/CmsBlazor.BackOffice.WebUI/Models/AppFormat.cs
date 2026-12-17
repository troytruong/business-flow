using System.Globalization;

namespace CmsBlazor.BackOffice.WebUI.Models;

// Plain @value interpolation and "C2"/"N2" format strings without an explicit culture use the
// server process's OS/culture settings, not a fixed one -- on a non-en-AU host that silently
// renders "$" as a different currency symbol and "," as the decimal separator instead of ".".
// Every numeric/date display in this project must go through here (see CmsBlazor.PublicSite.WebUI
// for the live bug this was cut from).
public static class AppFormat
{
    public static readonly CultureInfo Culture = CultureInfo.GetCultureInfo("en-AU");

    public static string DateTime(DateTime value) => value.ToLocalTime().ToString("d MMM yyyy, h:mm tt", Culture);

    // For pure calendar dates (e.g. a support item's Start/End date) with no time-of-day meaning --
    // deliberately skips ToLocalTime(), since converting a UTC midnight value to local time can
    // roll it onto the previous/next day depending on the server's offset.
    public static string Date(DateTime value) => value.ToString("d MMM yyyy", Culture);

    public static string Money(decimal? value) => value.HasValue ? value.Value.ToString("C2", Culture) : "-";

    // A catalogue price in its currency: "10 CR" for the internal currency (credits, by symbol),
    // "1.00 AUD" for a real one, at the currency's own decimal places.
    public static string Price(decimal amount, CurrencyDto? currency, string currencyCode)
    {
        var decimals = currency?.DecimalPlaces ?? 2;
        var number = amount.ToString(currency?.IsInternal == true ? "0.##" : $"N{decimals}", Culture);
        var label = currency?.IsInternal == true && !string.IsNullOrEmpty(currency.Symbol) ? currency.Symbol : currencyCode;
        return $"{number} {label}";
    }
}
