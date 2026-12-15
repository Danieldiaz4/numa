using System.Globalization;
using ApexCharts;
using Microsoft.AspNetCore.Components.Web;
using Microsoft.AspNetCore.Components.WebAssembly.Hosting;
using MudBlazor.Services;
using Numa.Core.Data;
using Numa.Core.Services;
using Numa.Web;
using Numa.Web.State;
using Numa.Web.Storage;
using Numa.Web.Theming;

var culture = CultureInfo.GetCultureInfo("es-ES");
CultureInfo.DefaultThreadCurrentCulture = culture;
CultureInfo.DefaultThreadCurrentUICulture = culture;

var builder = WebAssemblyHostBuilder.CreateDefault(args);
builder.RootComponents.Add<App>("#app");
builder.RootComponents.Add<HeadOutlet>("head::after");

builder.Services.AddMudServices();
builder.Services.AddIndexedDbStorage();
builder.Services.AddSingleton<ThemeService>();
builder.Services.AddSingleton(TimeProvider.System);
builder.Services.AddSingleton<AppState>();
builder.Services.AddSingleton<BudgetService>();
builder.Services.AddSingleton<IncomeService>();
builder.Services.AddSingleton<SavingsGoalService>();
builder.Services.AddSingleton<PinLockService>();
builder.Services.AddSingleton<ReminderService>();
builder.Services.AddSingleton<BrowserPlatform>();
builder.Services.AddSingleton<ExpenseService>();
builder.Services.AddSingleton<CategoryService>();
builder.Services.AddSingleton<CategoryBudgetService>();
builder.Services.AddSingleton<BackupService>();
builder.Services.AddSingleton<BrowserFiles>();
builder.Services.AddSingleton<RecurringExpenseService>();
builder.Services.AddApexCharts();

var host = builder.Build();

try
{
    await host.Services.GetRequiredService<CategorySeeder>().SeedAsync();
}
catch (Exception ex)
{
    // Sin IndexedDB la app sigue arrancando; las páginas mostrarán sus estados vacíos.
    host.Services.GetRequiredService<ILogger<Program>>().LogError(ex, "No se pudieron precargar las categorías.");
}

await host.RunAsync();
