using MudBlazor;
using Numa.Core.Models;

namespace Numa.Web.Components;

public static class DialogServiceExtensions
{
    private static readonly DialogOptions Options = new()
    {
        FullWidth = true,
        MaxWidth = MaxWidth.ExtraSmall,
        CloseButton = true,
        CloseOnEscapeKey = true,
    };

    /// <summary>Abre el formulario de gasto: vacío si <paramref name="expense"/> es null, o para editarlo.</summary>
    public static Task ShowExpenseDialogAsync(this IDialogService dialogs, Expense? expense = null)
    {
        var parameters = new DialogParameters<ExpenseDialog> { { d => d.Expense, expense } };
        return dialogs.ShowAsync<ExpenseDialog>(expense is null ? "Nuevo gasto" : "Editar gasto", parameters, Options);
    }

    /// <summary>Abre un gasto nuevo copiando importe, categoría, nota y forma de pago de <paramref name="template"/>.</summary>
    public static Task ShowDuplicateExpenseDialogAsync(this IDialogService dialogs, Expense template)
    {
        var parameters = new DialogParameters<ExpenseDialog> { { d => d.Template, template } };
        return dialogs.ShowAsync<ExpenseDialog>("Nuevo gasto", parameters, Options);
    }

    public static Task ShowIncomeDialogAsync(this IDialogService dialogs, YearMonth month, decimal? current)
    {
        var parameters = new DialogParameters<IncomeDialog>
        {
            { d => d.Month, month },
            { d => d.Current, current },
        };
        return dialogs.ShowAsync<IncomeDialog>("Ingresos del mes", parameters, Options);
    }

    /// <summary>Abre el formulario de objetivo de ahorro: vacío si <paramref name="goal"/> es null, o para editarlo.</summary>
    public static Task ShowGoalDialogAsync(this IDialogService dialogs, SavingsGoal? goal = null)
    {
        var parameters = new DialogParameters<GoalDialog> { { d => d.Goal, goal } };
        return dialogs.ShowAsync<GoalDialog>(goal is null ? "Nuevo objetivo" : "Editar objetivo", parameters, Options);
    }

    /// <summary>Añadir o retirar dinero de un objetivo.</summary>
    public static Task ShowContributionDialogAsync(this IDialogService dialogs, SavingsGoal goal)
    {
        var parameters = new DialogParameters<ContributionDialog> { { d => d.Goal, goal } };
        return dialogs.ShowAsync<ContributionDialog>(goal.Name, parameters, Options);
    }

    /// <summary>Elegir un PIN nuevo. El resultado es Ok si se ha guardado.</summary>
    public static async Task<bool> ShowPinDialogAsync(this IDialogService dialogs)
    {
        var dialog = await dialogs.ShowAsync<PinDialog>("Elegir PIN", Options);
        var result = await dialog.Result;
        return result is { Canceled: false };
    }

    public static Task ShowBudgetDialogAsync(this IDialogService dialogs, YearMonth month, decimal? current)
    {
        var parameters = new DialogParameters<BudgetDialog>
        {
            { d => d.Month, month },
            { d => d.Current, current },
        };
        return dialogs.ShowAsync<BudgetDialog>("Presupuesto del mes", parameters, Options);
    }

    /// <summary>Abre el formulario de categoría: vacío si <paramref name="category"/> es null, o para editarla.</summary>
    public static Task ShowCategoryDialogAsync(this IDialogService dialogs, Category? category = null)
    {
        var parameters = new DialogParameters<CategoryDialog> { { d => d.Category, category } };
        return dialogs.ShowAsync<CategoryDialog>(category is null ? "Nueva categoría" : "Editar categoría", parameters, Options);
    }

    /// <summary>Abre el formulario de gasto recurrente: vacío si <paramref name="item"/> es null, o para editarlo.</summary>
    public static Task ShowRecurringExpenseDialogAsync(this IDialogService dialogs, RecurringExpense? item = null)
    {
        var parameters = new DialogParameters<RecurringExpenseDialog> { { d => d.Item, item } };
        return dialogs.ShowAsync<RecurringExpenseDialog>(item is null ? "Nuevo gasto recurrente" : "Editar gasto recurrente", parameters, Options);
    }

    /// <summary>Límite de gasto de una categoría; con <paramref name="category"/> null se elige en el propio diálogo.</summary>
    public static Task ShowCategoryBudgetDialogAsync(this IDialogService dialogs, YearMonth month, Category? category = null, decimal? current = null)
    {
        var parameters = new DialogParameters<CategoryBudgetDialog>
        {
            { d => d.Month, month },
            { d => d.Category, category },
            { d => d.Current, current },
        };
        return dialogs.ShowAsync<CategoryBudgetDialog>("Límite por categoría", parameters, Options);
    }
}
