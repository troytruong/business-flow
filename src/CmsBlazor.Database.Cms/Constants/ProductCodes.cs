namespace CmsBlazor.Database.Cms.Constants;

// The fixed codes code finds catalogue rows by -- never by Name, which admins may reword. Each one
// is seeded by a migration (SeedProductCatalogue), so it always exists.
public static class ProductCodes
{
    // Bought every time a consumer creates an estimation.
    public const string Estimation = "ESTIMATION";

    // Sold to consumers for money: by an admin (a deposit) or by the consumer themselves.
    public const string Credit = "CREDIT";
}

public static class ProductTypeCodes
{
    public const string Estimation = "ESTIMATION";
    public const string Credit = "CREDIT";
}

public static class UnitTypeCodes
{
    // The Estimation type's unit: one estimation.
    public const string Each = "EACH";

    // The Credit type's unit: one point, worth one credit.
    public const string Point = "POINT";
}

public static class CurrencyCodes
{
    // The internal currency the Credits and Funds ledgers are held in.
    public const string Credit = "CREDIT";
    public const string Aud = "AUD";
    public const string Usd = "USD";
}

public static class VariantCodes
{
    // Every seeded product's default variant.
    public const string Standard = "STANDARD";
}
