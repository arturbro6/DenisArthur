#nullable enable
using System;
using GaussLab.Core.Formatting;

namespace GaussLab.Core.Solvers;

/// <summary>Система не имеет единственного решения (нулевой ведущий элемент).</summary>
public sealed class SingularSystemException : Exception
{
    public int Step { get; }
    public double Pivot { get; }

    public SingularSystemException(int step, double pivot, bool pivotingUsed)
        : base(BuildMessage(step, pivot, pivotingUsed))
    {
        Step = step;
        Pivot = pivot;
    }

    private static string BuildMessage(int step, double pivot, bool pivotingUsed)
    {
        string head =
            $"Ведущий элемент a({step + 1},{step + 1}) = {Num.Value(pivot)} равен нулю (или близок к нулю).";

        return pivotingUsed
            ? head + " В столбце нет ненулевого элемента: матрица вырождена, система не имеет единственного решения."
            : head + " Прямой ход невозможен: нужна перестановка строк. " +
                     "Воспользуйтесь методом с выбором главного элемента.";
    }
}

/// <summary>Результат одного этапа (прямого или обратного хода).</summary>
public sealed class StageResult
{
    public StageResult(string log, double[,] matrix, double[]? solution = null)
    {
        Log = log;
        Matrix = matrix;
        Solution = solution;
    }

    /// <summary>Готовый текст печати этапа.</summary>
    public string Log { get; }

    /// <summary>Снимок расширенной матрицы после этапа.</summary>
    public double[,] Matrix { get; }

    /// <summary>Корни — только после обратного хода.</summary>
    public double[]? Solution { get; }
}
