using Numa.Core.Models;

namespace Numa.Core.Data;

/// <summary>
/// Categorías precargadas en el primer arranque. Los Id son fijos para que una copia de
/// seguridad importada en otro dispositivo apunte a las mismas categorías.
/// <see cref="Category.Icon"/> es una clave de icono que la UI traduce a su propio set.
/// </summary>
public static class DefaultCategories
{
    public static IReadOnlyList<Category> Create() =>
    [
        New("6f1c2a10-0001-4000-8000-000000000001", "Comida", "restaurant", "#EF6C00"),
        New("6f1c2a10-0002-4000-8000-000000000002", "Transporte", "directions_car", "#1E88E5"),
        New("6f1c2a10-0003-4000-8000-000000000003", "Ocio", "sports_esports", "#8E24AA"),
        New("6f1c2a10-0004-4000-8000-000000000004", "Hogar", "home", "#43A047"),
        New("6f1c2a10-0005-4000-8000-000000000005", "Salud", "local_hospital", "#E53935"),
        New("6f1c2a10-0006-4000-8000-000000000006", "Compras", "shopping_bag", "#D81B60"),
        New("6f1c2a10-0007-4000-8000-000000000007", "Suscripciones", "subscriptions", "#3949AB"),
        New("6f1c2a10-0008-4000-8000-000000000008", "Educación", "school", "#00897B"),
        New("6f1c2a10-0009-4000-8000-000000000009", "Otros", "more_horiz", "#757575"),
    ];

    private static Category New(string id, string name, string icon, string color) =>
        new() { Id = Guid.Parse(id), Name = name, Icon = icon, Color = color };
}
