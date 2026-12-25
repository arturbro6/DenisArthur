#nullable enable
using System;
using System.Collections.Generic;
using System.Text;
using GaussLab.Core.Formatting;

namespace GaussLab.Core.Solvers;

/// <summary>
/// Общая часть всех вариантов метода Гаусса: хранение расширенной матрицы,
/// проверки, печать и контроль невязки.
/// </summary>
public abstract class GaussSolverBase
{
    protected double[,] M = new double[0, 0];
    protected double[,] OriginalA = new double[0, 0];
    protected double[] OriginalB = Array.Empty<double>();
    protected int N;
    protected double MatrixScale;

    public int Size => N;
    public bool IsLoaded => N > 0;
    public bool ForwardDone { get; protected set; }
    public bool Solved { get; protected set; }
    public double[]? LastSolution { get; protected set; }

    public abstract string Name { get; }
    public abstract string ShortName { get; }

    /// <summary>Загрузить (или перезагрузить) систему и сбросить состояние этапов.</summary>
    public void Load(double[,] a, double[] b)
    {
        if (a == null) throw new ArgumentNullException(nameof(a));
        if (b == null) throw new ArgumentNullException(nameof(b));

        int n = a.GetLength(0);
        if (n != a.GetLength(1))
            throw new ArgumentException("Матрица A должна быть квадратной.", nameof(a));
        if (n < 1)
            throw new ArgumentException("Матрица A не может быть пустой.", nameof(a));
        if (b.Length != n)
            throw new ArgumentException("Число элементов столбца B должно совпадать с размером матрицы.", nameof(b));

        N = n;
        OriginalA = (double[,])a.Clone();
        OriginalB = (double[])b.Clone();
        M = new double[n, n + 1];

        MatrixScale = 0;
        for (int i = 0; i < n; i++)
        {
            for (int j = 0; j < n; j++)
            {
                M[i, j] = a[i, j];
                MatrixScale = Math.Max(MatrixScale, Math.Abs(a[i, j]));
            }
            M[i, n] = b[i];
        }

        ForwardDone = false;
        Solved = false;
        LastSolution = null;
    }

    /// <summary>Прямой ход. <paramref name="detailed"/> включает печать матрицы после каждого шага.</summary>
    public abstract StageResult Forward(bool detailed = true);

    /// <summary>Обратный ход (для Гаусса–Жордана — деление диагональных элементов).</summary>
    public abstract StageResult Backward();

    public double[,] Snapshot() => (double[,])M.Clone();

    public double[]? SolutionSnapshot() => LastSolution is null ? null : (double[])LastSolution.Clone();

    /// <summary>Исходная матрица A (для контроля невязки и печати).</summary>
    public double[,] OriginalMatrixSnapshot() => (double[,])OriginalA.Clone();

    /// <summary>Исходный столбец B.</summary>
    public double[] OriginalVectorSnapshot() => (double[])OriginalB.Clone();

    protected void EnsureLoaded()
    {
        if (!IsLoaded)
            throw new InvalidOperationException("Система не загружена: сначала введите матрицу и столбец B.");
    }

    protected void EnsureCanStartForward()
    {
        EnsureLoaded();
        if (ForwardDone)
            throw new InvalidOperationException("Прямой ход уже выполнен. Загрузите систему заново, чтобы повторить вычисления.");
    }

    protected void EnsureForwardDone()
    {
        EnsureLoaded();
        if (!ForwardDone)
            throw new InvalidOperationException("Сначала выполните прямой ход.");
    }

    /// <summary>Используется ли в методе перестановка строк (для текста ошибки).</summary>
    protected virtual bool UsesPivoting => false;

    protected void CheckPivot(int index, double pivot) => CheckPivot(index, pivot, UsesPivoting);

    protected void CheckPivot(int index, double pivot, bool pivotingUsed)
    {
        double threshold = Math.Max(MatrixScale * 1e-14, 1e-300);
        if (!DoubleCompat.IsFinite(pivot) || Math.Abs(pivot) <= threshold)
            throw new SingularSystemException(index, pivot, pivotingUsed);
    }

    protected void AppendSource(StringBuilder log)
    {
        log.AppendLine("ИСХОДНЫЕ ДАННЫЕ");
        log.AppendLine($"Размер системы: n = {N}");
        log.AppendLine("Расширенная матрица [A|B]:");
        log.AppendLine(MatrixText.Augmented(M));
        log.AppendLine();
    }

    protected void AppendMatrix(StringBuilder log, string caption)
    {
        log.AppendLine(caption);
        log.AppendLine(MatrixText.Augmented(M));
        log.AppendLine();
    }

    protected double MaxResidual(double[] x)
    {
        double max = 0;
        for (int i = 0; i < N; i++)
        {
            double sum = 0;
            for (int j = 0; j < N; j++)
                sum += OriginalA[i, j] * x[j];
            max = Math.Max(max, Math.Abs(sum - OriginalB[i]));
        }
        return max;
    }

    /// <summary>Выражение вида «1.4·(1) + 1.2·(1)» для печати обратной подстановки.</summary>
    protected static string SumText(IReadOnlyList<(double Coef, double X)> terms)
    {
        var sb = new StringBuilder();
        foreach (var (coef, x) in terms)
        {
            if (Math.Abs(coef) < 1e-15) continue;

            string factor = Math.Abs(x - Math.Round(x)) < 1e-12
                ? Num.Value(x)
                : Num.Root(x);
            string term = $"{Num.Value(coef)}·{(x < 0 ? "(" + factor + ")" : factor)}";

            if (sb.Length == 0)
                sb.Append(term);
            else if (term.StartsWith("-", StringComparison.Ordinal))
                sb.Append(" − ").Append(term.Substring(1));
            else
                sb.Append(" + ").Append(term);
        }

        return sb.Length == 0 ? "0" : sb.ToString();
    }
}
