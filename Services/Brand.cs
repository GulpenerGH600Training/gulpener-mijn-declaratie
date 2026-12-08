namespace gulpener_mijn_declaratie.Services;

public sealed record Brand(string Slug, string Name, string LogoPath)
{
    public static readonly Brand CentraalBeheer = new("centraal-beheer", "Centraal Beheer", "images/cb-logo-darkgreen.svg");
    public static readonly Brand Avero = new("avero", "Avéro Achmea", "images/avero-logo.jfif");
    public static readonly Brand Interpolis = new("interpolis", "Interpolis", "images/interpolis-logo.png");

    public static IReadOnlyList<Brand> All { get; } = [CentraalBeheer, Avero, Interpolis];

    public static Brand Current(HttpContext context) =>
        context.Items[typeof(Brand)] as Brand
        ?? throw new InvalidOperationException("No brand is associated with the current request.");
}
