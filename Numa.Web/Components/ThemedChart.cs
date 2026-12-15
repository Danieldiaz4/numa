using ApexCharts;
using Microsoft.AspNetCore.Components;
using Numa.Web.Theming;

namespace Numa.Web.Components;

/// <summary>
/// Base de los gráficos de ApexCharts. El gráfico se recrea (por @key con <see cref="Version"/>) al cambiar
/// los datos o el tema: más simple y fiable que actualizar las opciones de ApexCharts en caliente.
/// </summary>
public abstract class ThemedChart<TItem> : ComponentBase, IDisposable where TItem : class
{
    /// <summary>Formatea un importe en euros; deja vacíos los puntos sin valor.</summary>
    protected const string EuroFormatter =
        "function (value) { return value == null ? '' : new Intl.NumberFormat('es-ES', { style: 'currency', currency: 'EUR' }).format(value); }";

    /// <summary>Euros sin decimales, para los ejes.</summary>
    protected const string CompactEuroFormatter =
        "function (value) { return new Intl.NumberFormat('es-ES', { style: 'currency', currency: 'EUR', maximumFractionDigits: 0 }).format(value); }";

    [Inject] private ThemeService ThemeService { get; set; } = default!;

    /// <summary>Datos a dibujar. Una lista nueva provoca que el gráfico se redibuje.</summary>
    [Parameter, EditorRequired] public IReadOnlyList<TItem> Items { get; set; } = [];

    /// <summary>Alto en píxeles; si no se indica, el propio de cada gráfico.</summary>
    [Parameter] public int? Height { get; set; }

    protected virtual int DefaultHeight => 240;
    protected int ChartHeight => Height ?? DefaultHeight;

    protected ApexChartOptions<TItem> Options { get; private set; } = new();
    protected Guid Version { get; private set; }
    protected bool IsDarkMode => ThemeService.IsDarkMode;

    private IReadOnlyList<TItem>? _renderedItems;

    protected override void OnInitialized() => ThemeService.Changed += OnThemeChanged;

    protected override void OnParametersSet()
    {
        if (!ReferenceEquals(Items, _renderedItems))
            Rebuild();
    }

    protected abstract ApexChartOptions<TItem> BuildOptions();

    /// <summary>Opciones comunes: fondo transparente, sin barra de herramientas ni zoom y con el tema de la app.</summary>
    protected ApexChartOptions<TItem> BaseOptions() => new()
    {
        Chart = new Chart
        {
            Background = "transparent",
            FontFamily = "inherit",
            Toolbar = new Toolbar { Show = false },
            Zoom = new Zoom { Enabled = false },
        },
        Theme = new Theme { Mode = IsDarkMode ? Mode.Dark : Mode.Light },
        Grid = new Grid { BorderColor = IsDarkMode ? "#2C374D" : "#D3DBE8", StrokeDashArray = 3 },
        DataLabels = new DataLabels { Enabled = false },
        Tooltip = new Tooltip { Y = new TooltipY { Formatter = EuroFormatter } },
    };

    private void OnThemeChanged() => InvokeAsync(() =>
    {
        Rebuild();
        StateHasChanged();
    });

    private void Rebuild()
    {
        _renderedItems = Items;
        Options = BuildOptions();
        Version = Guid.NewGuid();
    }

    public void Dispose()
    {
        ThemeService.Changed -= OnThemeChanged;
        GC.SuppressFinalize(this);
    }
}
