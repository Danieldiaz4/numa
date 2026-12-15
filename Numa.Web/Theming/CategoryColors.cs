namespace Numa.Web.Theming;

/// <summary>
/// Colores ofrecidos para las categorías. Todos tienen contraste suficiente con un icono blanco encima.
/// </summary>
public static class CategoryColors
{
    public const string Fallback = "#757575";

    public static readonly IReadOnlyList<(string Hex, string Name)> Palette =
    [
        ("#E53935", "Rojo"),
        ("#D81B60", "Rosa"),
        ("#8E24AA", "Morado"),
        ("#5E35B1", "Violeta"),
        ("#3949AB", "Índigo"),
        ("#1E88E5", "Azul"),
        ("#0277BD", "Azul océano"),
        ("#00838F", "Cian"),
        ("#00897B", "Verde azulado"),
        ("#43A047", "Verde"),
        ("#558B2F", "Verde oliva"),
        ("#EF6C00", "Naranja"),
        ("#F4511E", "Teja"),
        ("#6D4C41", "Marrón"),
        ("#546E7A", "Gris azulado"),
        ("#757575", "Gris"),
    ];
}
