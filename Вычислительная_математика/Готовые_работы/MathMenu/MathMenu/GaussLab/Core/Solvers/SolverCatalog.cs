#nullable enable
using System;
using System.Collections.Generic;

namespace GaussLab.Core.Solvers;

/// <summary>Доступные варианты метода Гаусса.</summary>
public enum SolverKind
{
    /// <summary>Задание 1 — исключение неизвестных по столбцам.</summary>
    ColumnElimination,

    /// <summary>Задание 2 — оптимальное исключение неизвестных.</summary>
    OptimalElimination,

    /// <summary>Задание 3 — метод Гаусса–Жордана.</summary>
    GaussJordan,

    /// <summary>Дополнительно — выбор главного элемента по столбцу.</summary>
    PivotByColumn
}

/// <summary>Создание решателей и их короткие названия.</summary>
public static class SolverCatalog
{
    public static IReadOnlyList<SolverKind> All { get; } = new[]
    {
        SolverKind.ColumnElimination,
        SolverKind.OptimalElimination,
        SolverKind.GaussJordan,
        SolverKind.PivotByColumn
    };

    public static GaussSolverBase Create(SolverKind kind) => kind switch
    {
        SolverKind.ColumnElimination => new ColumnEliminationSolver(),
        SolverKind.OptimalElimination => new OptimalEliminationSolver(),
        SolverKind.GaussJordan => new GaussJordanSolver(),
        SolverKind.PivotByColumn => new PivotByColumnSolver(),
        _ => throw new ArgumentOutOfRangeException(nameof(kind), kind, null)
    };

    public static string ShortName(SolverKind kind) => kind switch
    {
        SolverKind.ColumnElimination => "Гаусс (по столбцам)",
        SolverKind.OptimalElimination => "Оптимальное исключение",
        SolverKind.GaussJordan => "Гаусс–Жордан",
        SolverKind.PivotByColumn => "Выбор главного элемента",
        _ => kind.ToString()
    };
}
