using MudBlazor;

namespace Numa.Web.Theming;

/// <summary>
/// Tema de la app. Los colores de texto y de estado están elegidos para un contraste de al menos 4.5:1
/// (WCAG AA) sobre la superficie y el fondo de cada modo, también con texto blanco encima en los botones y avisos rellenos.
/// </summary>
public static class NumaTheme
{
    /// <summary>Fuente del sistema: no depende de la red (la app funciona offline) y se ve nativa en iOS y Android.</summary>
    private static readonly string[] Font =
        ["system-ui", "-apple-system", "BlinkMacSystemFont", "Segoe UI", "Roboto", "Helvetica Neue", "Arial", "sans-serif"];

    public static readonly MudTheme Theme = new()
    {
        // Azul tinta: neutros levemente azulados y un único acento. El verde queda solo para lo positivo (Success).
        PaletteLight = new PaletteLight
        {
            Primary = "#2453A6",
            Secondary = "#805300",
            // La barra superior se funde con el fondo; el título de cada página hace de cabecera.
            AppbarBackground = "#EAEFF7",
            AppbarText = "#1B3260",
            Background = "#EAEFF7",
            BackgroundGray = "#DFE6F1",
            Surface = "#FCFDFF",
            TextPrimary = "#1A2333",
            // Los valores por defecto de MudBlazor (verde, naranja y rojo vivos) no llegan a 4.5:1 sobre blanco.
            Success = "#26733F",
            Warning = "#9A4F00",
            Error = "#B3261E",
            Info = "#1F5F7A",
            TextSecondary = "#4D586B",
            ActionDefault = "#4D586B",
            LinesDefault = "#D3DBE8",
            LinesInputs = "#79859A",
            Dark = "#1A2333",
        },
        PaletteDark = new PaletteDark
        {
            Primary = "#9DBDF5",
            // Texto oscuro sobre el azul claro: con blanco no se leería.
            PrimaryContrastText = "#0F1E38",
            Secondary = "#E5BC62",
            // Estados claros sobre fondo oscuro, con texto oscuro encima cuando van rellenos (avisos).
            Success = "#8FCB9B",
            SuccessContrastText = "#10240F",
            Warning = "#EDB445",
            WarningContrastText = "#2B1D00",
            Error = "#FF8D78",
            ErrorContrastText = "#3A0D05",
            Info = "#8CC3D9",
            InfoContrastText = "#0B2430",
            // Fondos azul noche, poco saturados para que destaquen el acento y la tarjeta principal. Sustituyen a los grises violáceos de MudBlazor.
            AppbarBackground = "#0F1522",
            AppbarText = "#EAEEF6",
            Background = "#0F1522",
            BackgroundGray = "#141B2A",
            Surface = "#1A2233",
            TextPrimary = "#EAEEF6",
            TextSecondary = "#A8B2C5",
            ActionDefault = "#A8B2C5",
            LinesDefault = "#2C374D",
            LinesInputs = "#6F7D99",
            Dark = "#263048",
        },
        LayoutProperties = new LayoutProperties
        {
            DefaultBorderRadius = "14px",
        },
        Typography = new Typography
        {
            Default = new DefaultTypography { FontFamily = Font },
            H4 = new H4Typography { FontFamily = Font, FontWeight = "800", LetterSpacing = "-0.02em" },
            H5 = new H5Typography { FontFamily = Font, FontWeight = "750", LetterSpacing = "-0.02em" },
            H6 = new H6Typography { FontFamily = Font, FontWeight = "700" },
            Subtitle1 = new Subtitle1Typography { FontFamily = Font, FontWeight = "600" },
            Subtitle2 = new Subtitle2Typography { FontFamily = Font, FontWeight = "600" },
            Body1 = new Body1Typography { FontFamily = Font },
            Body2 = new Body2Typography { FontFamily = Font },
            Button = new ButtonTypography { FontFamily = Font, FontWeight = "600", TextTransform = "none" },
            Caption = new CaptionTypography { FontFamily = Font },
            Overline = new OverlineTypography { FontFamily = Font },
        },
    };
}
