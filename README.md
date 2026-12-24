# Numa

Control de gastos mensuales que funciona en el móvil y en el ordenador, sin tiendas de apps, sin cuentas y sin conexión.

**[Abrir Numa](https://danieldiaz4.github.io/numa/)**

<picture>
  <source media="(prefers-color-scheme: dark)" srcset=".github/images/capturas-oscuro.png">
  <img src=".github/images/capturas-claro.png" alt="Numa en el móvil: resumen del mes, lista de gastos, estadísticas y resumen anual" width="100%">
</picture>

*Capturas reales de la app con datos de ejemplo.*

## Qué hace

- **Gastos y presupuesto:** alta rápida, presupuesto mensual y límites por categoría, con avisos al 80 % y al 100 %.
- **Estadísticas:** proyección del mes, gasto acumulado, comparativa con el mes anterior y resumen anual.
- **Gastos recurrentes:** semanales, mensuales o anuales, generados al abrir la app, con recordatorio del día anterior.
- **Ingresos y ahorro:** ahorro del mes y del año, y objetivos de ahorro.
- **Copias de seguridad:** exportación e importación en JSON, y exportación a CSV.
- **Además:** tema claro y oscuro, y PIN opcional.

## Privacidad

Los datos se guardan solo en tu dispositivo (IndexedDB) y no se envían a ningún servidor. Dos cosas a tener en cuenta:

- El PIN evita miradas ajenas, pero no cifra los datos.
- El navegador puede borrar los datos de las apps poco usadas, sobre todo en iOS. Exporta una copia JSON de vez en cuando.

## Instalar en el móvil

- **iPhone:** Safari → Compartir → Añadir a pantalla de inicio.
- **Android:** Chrome → menú → Instalar aplicación.

## Tecnología

Blazor WebAssembly (.NET 10) como PWA, con [MudBlazor](https://mudblazor.com) y [Blazor-ApexCharts](https://github.com/apexcharts/Blazor-ApexCharts).

| Proyecto | Contenido |
|---|---|
| `Numa.Core` | Modelos, servicios y cálculos, sin dependencias de UI |
| `Numa.Web` | Interfaz, almacenamiento en IndexedDB y service worker |
| `Numa.Tests` | Tests con xUnit |

## Desarrollo

Necesitas el SDK de .NET 10.

```bash
dotnet build Numa.slnx
dotnet test Numa.Tests
dotnet run --project Numa.Web --launch-profile http   # http://localhost:5187
```

Cada push a `master` pasa los tests y publica la app en GitHub Pages.
