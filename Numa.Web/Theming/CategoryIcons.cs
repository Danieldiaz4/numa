using MudBlazor;

namespace Numa.Web.Theming;

/// <summary>
/// Traduce las claves de icono guardadas en <see cref="Numa.Core.Models.Category.Icon"/> a iconos de MudBlazor.
/// Un mapa explícito (sin reflexión) para que el trimming no elimine los iconos. El orden es el del selector.
/// </summary>
public static class CategoryIcons
{
    public sealed record Entry(string Key, string Icon, string Label);

    public static readonly IReadOnlyList<Entry> Ordered =
    [
        new("restaurant", Icons.Material.Rounded.Restaurant, "Restaurante"),
        new("local_cafe", Icons.Material.Rounded.LocalCafe, "Café"),
        new("local_bar", Icons.Material.Rounded.LocalBar, "Bar"),
        new("local_grocery_store", Icons.Material.Rounded.LocalGroceryStore, "Supermercado"),
        new("shopping_bag", Icons.Material.Rounded.ShoppingBag, "Compras"),
        new("checkroom", Icons.Material.Rounded.Checkroom, "Ropa"),
        new("directions_car", Icons.Material.Rounded.DirectionsCar, "Coche"),
        new("local_gas_station", Icons.Material.Rounded.LocalGasStation, "Gasolina"),
        new("directions_bus", Icons.Material.Rounded.DirectionsBus, "Autobús"),
        new("directions_bike", Icons.Material.Rounded.DirectionsBike, "Bicicleta"),
        new("flight", Icons.Material.Rounded.Flight, "Avión"),
        new("beach_access", Icons.Material.Rounded.BeachAccess, "Vacaciones"),
        new("home", Icons.Material.Rounded.Home, "Casa"),
        new("bolt", Icons.Material.Rounded.Bolt, "Electricidad"),
        new("water_drop", Icons.Material.Rounded.WaterDrop, "Agua"),
        new("wifi", Icons.Material.Rounded.Wifi, "Internet"),
        new("phone_iphone", Icons.Material.Rounded.PhoneIphone, "Móvil"),
        new("build", Icons.Material.Rounded.Build, "Reparaciones"),
        new("local_hospital", Icons.Material.Rounded.LocalHospital, "Hospital"),
        new("medication", Icons.Material.Rounded.Medication, "Medicinas"),
        new("fitness_center", Icons.Material.Rounded.FitnessCenter, "Gimnasio"),
        new("spa", Icons.Material.Rounded.Spa, "Cuidado personal"),
        new("content_cut", Icons.Material.Rounded.ContentCut, "Peluquería"),
        new("sports_esports", Icons.Material.Rounded.SportsEsports, "Videojuegos"),
        new("movie", Icons.Material.Rounded.Movie, "Cine"),
        new("music_note", Icons.Material.Rounded.MusicNote, "Música"),
        new("menu_book", Icons.Material.Rounded.MenuBook, "Libros"),
        new("school", Icons.Material.Rounded.School, "Educación"),
        new("child_care", Icons.Material.Rounded.ChildCare, "Niños"),
        new("pets", Icons.Material.Rounded.Pets, "Mascotas"),
        new("card_giftcard", Icons.Material.Rounded.CardGiftcard, "Regalos"),
        new("celebration", Icons.Material.Rounded.Celebration, "Celebraciones"),
        new("subscriptions", Icons.Material.Rounded.Subscriptions, "Suscripciones"),
        new("work", Icons.Material.Rounded.Work, "Trabajo"),
        new("account_balance", Icons.Material.Rounded.AccountBalance, "Banco"),
        new("savings", Icons.Material.Rounded.Savings, "Ahorro"),
        new("volunteer_activism", Icons.Material.Rounded.VolunteerActivism, "Donaciones"),
        new("more_horiz", Icons.Material.Rounded.MoreHoriz, "Otros"),
    ];

    public static readonly IReadOnlyDictionary<string, string> All = Ordered.ToDictionary(e => e.Key, e => e.Icon);

    public static string Get(string? key) =>
        key is not null && All.TryGetValue(key, out var icon) ? icon : Icons.Material.Rounded.Category;
}
