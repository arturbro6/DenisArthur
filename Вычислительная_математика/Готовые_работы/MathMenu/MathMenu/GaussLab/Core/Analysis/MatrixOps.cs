#nullable enable
using System;

namespace GaussLab.Core.Analysis;

/// <summary>Обращение матрицы и оценка числа обусловленности.</summary>
public static class MatrixOps
{
    public static double[,] Multiply(double[,] a, double[,] b)
    {
        int n = a.GetLength(0), m = b.GetLength(1), k = b.GetLength(0);
        var result = new double[n, m];
        for (int i = 0; i < n; i++)
        for (int j = 0; j < m; j++)
        {
            double sum = 0;
            for (int t = 0; t < k; t++) sum += a[i, t] * b[t, j];
            result[i, j] = sum;
        }
        return result;
    }

    public static double[] Multiply(double[,] a, double[] v)
    {
        int n = a.GetLength(0);
        var result = new double[n];
        for (int i = 0; i < n; i++)
        {
            double sum = 0;
            for (int j = 0; j < v.Length; j++) sum += a[i, j] * v[j];
            result[i] = sum;
        }
        return result;
    }

    /// <summary>Обратная матрица методом Гаусса–Жордана с выбором главного элемента.</summary>
    public static double[,] Invert(double[,] a)
    {
        int n = a.GetLength(0);
        if (n != a.GetLength(1)) throw new ArgumentException("Матрица должна быть квадратной.", nameof(a));

        double scale = 0;
        for (int i = 0; i < n; i++)
        for (int j = 0; j < n; j++)
            scale = Math.Max(scale, Math.Abs(a[i, j]));

        var m = new double[n, 2 * n];
        for (int i = 0; i < n; i++)
        {
            for (int j = 0; j < n; j++) m[i, j] = a[i, j];
            m[i, n + i] = 1;
        }

        for (int col = 0; col < n; col++)
        {
            int best = col;
            double bestAbs = Math.Abs(m[col, col]);
            for (int row = col + 1; row < n; row++)
            {
                double candidate = Math.Abs(m[row, col]);
                if (candidate > bestAbs)
                {
                    bestAbs = candidate;
                    best = row;
                }
            }

            if (bestAbs <= Math.Max(scale * 1e-14, 1e-300))
                throw new InvalidOperationException("Матрица вырождена: обратная матрица не существует.");

            if (best != col)
            {
                for (int j = 0; j < 2 * n; j++)
                    (m[col, j], m[best, j]) = (m[best, j], m[col, j]);
            }

            double pivot = m[col, col];
            for (int j = 0; j < 2 * n; j++) m[col, j] /= pivot;

            for (int row = 0; row < n; row++)
            {
                if (row == col) continue;
                double factor = m[row, col];
                if (factor == 0) continue;
                for (int j = 0; j < 2 * n; j++)
                    m[row, j] -= factor * m[col, j];
            }
        }

        var inverse = new double[n, n];
        for (int i = 0; i < n; i++)
        for (int j = 0; j < n; j++)
            inverse[i, j] = m[i, n + j];

        return inverse;
    }

    /// <summary>Максимальная норма (сумма модулей элементов строки), ‖A‖∞.</summary>
    public static double NormInfinity(double[,] a)
    {
        double max = 0;
        for (int i = 0; i < a.GetLength(0); i++)
        {
            double sum = 0;
            for (int j = 0; j < a.GetLength(1); j++) sum += Math.Abs(a[i, j]);
            max = Math.Max(max, sum);
        }
        return max;
    }
}

/// <summary>Результат оценки обусловленности.</summary>
public sealed record ConditionReport(double NormA, double NormInverse, double ConditionNumber, double[,] Inverse);
