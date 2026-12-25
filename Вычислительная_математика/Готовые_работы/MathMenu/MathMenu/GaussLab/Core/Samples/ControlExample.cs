#nullable enable
using System;
using System.Linq;
using GaussLab.Core.Formatting;

namespace GaussLab.Core.Samples;

/// <summary>Контрольный пример из задания к лабораторной работе.</summary>
public static class ControlExample
{
    public static double[,] CreateMatrix() => new double[,]
    {
        { 5, 7, 6, 5 },
        { 7, 10, 8, 7 },
        { 6, 8, 10, 9 },
        { 5, 7, 9, 10 }
    };

    public static double[] CreateVector() => new double[] { 23, 32, 33, 31 };

    public static double[] CreateSolution() => new double[] { 1, 1, 1, 1 };

    /// <summary>Расширенная матрица [A|B] в виде текста для печати.</summary>
    public static string AugmentedText()
    {
        double[,] a = CreateMatrix();
        double[] b = CreateVector();
        int n = a.GetLength(0);
        var augmented = new double[n, n + 1];
        for (int i = 0; i < n; i++)
        {
            for (int j = 0; j < n; j++) augmented[i, j] = a[i, j];
            augmented[i, n] = b[i];
        }

        return MatrixText.Augmented(augmented);
    }

    /// <summary>Текст для полей ввода: матрица A и столбец B.</summary>
    public static string MatrixInputText()
    {
        double[,] a = CreateMatrix();
        var sb = new System.Text.StringBuilder();
        for (int i = 0; i < a.GetLength(0); i++)
        {
            if (i > 0) sb.AppendLine();
            for (int j = 0; j < a.GetLength(1); j++)
            {
                if (j > 0) sb.Append(' ');
                sb.Append(a[i, j].ToString("0.####", System.Globalization.CultureInfo.InvariantCulture));
            }
        }
        return sb.ToString();
    }

    public static string VectorInputText() =>
        string.Join(" ", CreateVector().Select(v => v.ToString("0.####", System.Globalization.CultureInfo.InvariantCulture)));
}
