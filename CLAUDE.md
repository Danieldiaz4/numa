# Numa

App de control de gastos mensuales: **Blazor WebAssembly Standalone + PWA (.NET 10)**. Funciona en iOS y Android sin tiendas de apps. Los datos viven solo en el dispositivo (IndexedDB). Idioma de la UI, comentarios y documentación XML: **español**. Moneda EUR, cultura `es-ES` (fijada en `Program.cs`).

## Estructura

```
Numa.slnx
├── Numa.Core/    # Modelos, interfaces de datos y servicios. Sin dependencias de UI ni de almacenamiento.
│   ├── Models/   # Category, MonthlyBudget, MonthlyIncome, CategoryBudget, Expense, RecurringExpense, SavingsGoal, YearMonth, enums
│   ├── Data/     # IRepository<T>, ISettingsStore, CategorySeeder, DefaultCategories
│   └── Services/ # *Service (acceso a datos) + calculadoras puras (BudgetCalculator, CategoryBreakdown, SpendingStatistics, AmountParser)
├── Numa.Web/     # Blazor WASM
│   ├── Pages/        # Home (/), Expenses, Statistics, YearStats (/estadisticas/anual), Settings (/ajustes), Categories (/ajustes/categorias), Recurring (/ajustes/recurrentes), Goals (/ajustes/objetivos)
│   ├── Components/   # Diálogos, filas, gráficos (ThemedChart.cs), Dialogs.cs (extensiones de IDialogService)
│   ├── Layout/       # MainLayout, BottomNav
│   ├── State/        # AppState: mes seleccionado + evento Changed
│   ├── Storage/      # IndexedDb (interop), IndexedDbRepository<T>, IndexedDbSettingsStore, registro DI
│   ├── Theming/      # NumaTheme, ThemeService, CategoryColors, CategoryIcons
│   ├── Formatting/   # Format: dinero, nombres de mes, días ("Hoy", "Ayer"...)
│   └── wwwroot/      # index.html, css/app.css, js/numaDb.js, manifest, service workers, iconos
└── Numa.Tests/   # xUnit sobre Numa.Core, con Fakes/InMemoryRepository<T>
```

Paquetes: MudBlazor 9, Blazor-ApexCharts 7, xUnit.

## Comandos

```bash
dotnet build Numa.slnx
dotnet test Numa.Tests
dotnet run --project Numa.Web --launch-profile http   # http://localhost:5187
```

## Despliegue

- `.github/workflows/deploy.yml`: en cada push a `master` (o a mano con `workflow_dispatch`) ejecuta `dotnet test Numa.Tests`, `dotnet publish Numa.Web -c Release` y publica `wwwroot` en GitHub Pages. En el repositorio hay que activar *Settings → Pages → Source: GitHub Actions*.
- Ruta base: el workflow cambia `<base href="/" />` del `index.html` **fuente** (antes de publicar, para que su hash en `service-worker-assets.js` siga siendo válido) a `/<repo>/`, o a `/` si el repo es `<usuario>.github.io`. Por eso todo en la app debe ser relativo (`href="gastos"`, `import("./js/...")`, manifest con `./`); el service worker toma la base de su propia ubicación.
- Rutas profundas: Pages no tiene fallback SPA, así que se copia `index.html` a `404.html`; además se añade `.nojekyll`.

## Arquitectura y convenciones

Riesgos que condicionan el diseño: iOS puede borrar datos de PWAs poco usadas (de ahí que la copia JSON sea imprescindible y que se pida almacenamiento persistente); los cálculos de fechas/meses son delicados.

### Datos
- Modelo: importes en `decimal`, fechas en `DateOnly`, ids `Guid` (`IEntity`). Los meses se manejan con el record `YearMonth` (`FirstDay`, `LastDay`, `Contains`, `Previous()`, `From(date)`).
- Todo acceso pasa por `IRepository<T>` (pensado para poder cambiarse por una API). Las implementaciones cargan todo con `GetAllAsync()` y filtran en memoria; es intencionado (volumen pequeño).
- **Añadir una entidad/almacén**: registrar el repositorio en `Storage/StorageServiceCollectionExtensions.cs` **y** añadir el almacén a `STORES` en `wwwroot/js/numaDb.js`, subiendo `DB_VERSION`. Los nombres deben coincidir.
- Preferencias y marcas de migración van en `ISettingsStore` (almacén `settings`, clave/valor).
- Recurrentes: `RecurrenceCalculator` calcula cada ocurrencia desde `StartDate` + índice (sin deriva a fin de mes); `RecurringExpenseService.GenerateDueAsync(today)` crea los gastos vencidos con ids deterministas (idempotente) y se llama desde `MainLayout` al arrancar (o al desbloquear), al volver a primer plano y tras guardar/reanudar un recurrente.
- Copia de seguridad: `BackupService` (JSON con `format: "numa-backup"` y `version`; `Parse` valida sin tocar datos, `ImportAsync` reemplaza todo) y `CsvExporter` (`;`, coma decimal, BOM). Las descargas pasan por `Storage/BrowserFiles` (`wwwroot/js/numaFiles.js`). **Al añadir una entidad, incluirla en `BackupData`** y en la validación.
- Ingresos (`IncomeService`) heredables como el presupuesto; ahorro con `MonthSavings` (mes) y `YearStatistics` (año). Objetivos de ahorro con `SavingsGoalService` + `GoalProgress`.
- PIN: `PinLockService` guarda un hash PBKDF2 en `ISettingsStore` (`security.pin`); `MainLayout` muestra `LockScreen` al abrir y al volver tras 1 min en segundo plano (`Storage/BrowserPlatform` + `js/numaPlatform.js`). Es una cortina, no cifra.
- Recordatorios de cargos de mañana: `ReminderService` (claves `notifications.*`) al abrir/volver a la app y, en segundo plano, `wwwroot/js/numaReminders.js` importado por ambos service workers (Periodic Background Sync). **Si cambian las claves o el texto, cambiarlos en los dos sitios** (`Formatting/ReminderText`).

### Servicios (Numa.Core)
- Servicios con constructor primario, `sealed`, registrados como **singleton** en `Program.cs`. Validan y normalizan al guardar (p. ej. `ExpenseService.SaveAsync` redondea a 2 decimales y limpia la nota).
- La lógica de cálculo va en clases estáticas/puras que reciben los datos y `today` como parámetro (nunca `DateTime.Now`). En Web la fecha sale de `AppState.Today` (usa `TimeProvider`).
- Presupuestos heredables: un mes sin presupuesto propio usa el del último mes anterior que lo tenga (`GetEffectiveAsync`). Lo mismo para los límites por categoría.
- Resultados como `record` con propiedades calculadas (`MonthSummary`, `MonthProjection`, `CategoryComparison`...).

### UI (Numa.Web)
- MudBlazor, *mobile-first*. Un único archivo `.razor` por componente con su bloque `@code` (sin `.razor.cs` ni `.razor.css`); estilos compartidos en `wwwroot/css/app.css`.
- Las páginas se suscriben a `AppState.Changed` en `OnInitializedAsync`, recargan con `InvokeAsync(...)` y se desuscriben en `Dispose` (`@implements IDisposable`). Tras guardar en un diálogo se llama a `AppState.NotifyDataChanged()` para que todo se refresque.
- Los diálogos se abren con las extensiones de `Components/Dialogs.cs` (`ShowExpenseDialogAsync`, etc.); añade ahí los nuevos.
- Los hijos reciben datos por `[Parameter]` y notifican con `EventCallback`.
- Cargas de página nuevas: `try/catch` + `ILogger` (como `Statistics.razor`), mostrando un estado vacío/error en lugar de romper.
- Gráficos: heredan de `Components/ThemedChart.cs` (`BuildOptions()` sobre `BaseOptions()`); se redibujan con `<ApexChart @key="Version">` cuando cambia la lista `Items` (por referencia) o el tema. Pasar siempre una lista nueva para forzar el redibujado.
- Formatos de texto siempre con `Formatting/Format` (`Format.Money`, `Format.MonthName`...).
- Estados vacíos con `Components/EmptyState.razor`. Incluir `aria-label` en botones de icono.
- Importes siempre con `Components/AmountField.razor` (usa `AmountParser.Parse`); los límites están en Core: `AmountRules` (máximo 1.000.000 €, 2 decimales) y `ExpenseDates` (2000–2099; en la UI hasta hoy + 1 año). Los servicios los vuelven a comprobar al guardar.
- Selección única (chips, colores, iconos, segmentos) con `Components/ChoiceGroup.razor` / `SegmentedChoice.razor`, que implementan el patrón ARIA radiogroup con teclado; no usar `MudToggleGroup` ni `MudChip` para esto.

## Reglas de trabajo

- Los tests de `Numa.Tests` se nombran `Metodo_Condicion_Resultado` (o `Metodo_Resultado` si no hay condición) y usan `InMemoryRepository<T>` cuando necesitan un repositorio.
- **Compilar siempre** (`dotnet build Numa.slnx`) antes de dar un cambio por terminado; si toca la UI, verificarlo en el navegador.
- Mantener la lógica de negocio en `Numa.Core`, sin referencias a Blazor/MudBlazor/JS.
- Escribir código como el existente: comentarios `///` en español y breves, nombres en inglés, expresiones *expression-bodied* cuando caben.
