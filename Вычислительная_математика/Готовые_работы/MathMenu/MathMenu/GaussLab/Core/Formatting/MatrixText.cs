#nullable enable
using System;
using System.Text;

namespace GaussLab.Core.Formatting;

/// <summary>
/// Печать матриц в виде выровненного текста (моноширинный шрифт в интерфейсе).
/// </summary>
public static class MatrixText
{
    /// <summary>Расширенная матрица [A|B] размера n × (n+1).</summary>
    public static string Augmented(double[,] m, int maxDecimals = 6)
    {
        int n = m.GetLength(0);
        int cols = m.GetLength(1);
        if (cols != n + 1)
            throw new ArgumentException("Ожидалась расширенная матрица размера n × (n+1).", nameof(m));

        var cells = new string[n, cols];
        var width = new int[cols];
        for (int i = 0; i < n; i++)
        {
            for (int j = 0; j < cols; j++)
            {
                string text = Num.Value(m[i, j], maxDecimals);
                cells[i, j] = text;
                width[j] = Math.Max(width[j], text.Length);
            }
        }

        // Заголовки столбцов не должны быть шире самих значений.
        for (int j = 0; j < n; j++)
            width[j] = Math.Max(width[j], ("x" + (j + 1)).Length);
        width[n] = Math.Max(width[n], 1);

        var sb = new StringBuilder();
        sb.Append(' ');
        for (int j = 0; j < n; j++)
            sb.Append(' ').Append(("x" + (j + 1)).PadLeft(width[j]));
        sb.Append("  | ").Append('b'.ToString().PadLeft(width[n]));
        sb.AppendLine();

        for (int i = 0; i < n; i++)
        {
            sb.Append('[');
            for (int j = 0; j < n; j++)
                sb.Append(' ').Append(cells[i, j].PadLeft(width[j]));
            sb.Append("  | ").Append(cells[i, n].PadLeft(width[n]));
            sb.Append(" ]");
            if (i < n - 1) sb.AppendLine();
        }

        return sb.ToString();
    }

    /// <summary>Вектор в строку: B = [ 23  32  33  31 ].</summary>
    public static string Vector(double[] v, string name = "B", int maxDecimals = 6)
    {
        if (v.Length == 0) return name + " = [ ]";
        var cells = new string[v.Length];
        int width = 1;
        for (int i = 0; i < v.Length; i++)
        {
            cells[i] = Num.Value(v[i], maxDecimals);
            width = Math.Max(width, cells[i].Length);
        }

        var sb = new StringBuilder(name).Append(" = [");
        for (int i = 0; i < v.Length; i++)
        {
            sb.Append(' ').Append(cells[i].PadLeft(width));
            if (i < v.Length - 1) sb.Append(' ');
        }
        sb.Append(" ]");
        return sb.ToString();
    }

    /// <summary>Матрица A без столбца свободных членов.</summary>
    public static string Square(double[,] a, int maxDecimals = 6)
    {
        int n = a.GetLength(0), m = a.GetLength(1);
        var cells = new string[n, m];
        var width = new int[m];
        for (int i = 0; i < n; i++)
        for (int j = 0; j < m; j++)
        {
            cells[i, j] = Num.Value(a[i, j], maxDecimals);
            width[j] = Math.Max(width[j], cells[i, j].Length);
        }

        var sb = new StringBuilder();
        for (int i = 0; i < n; i++)
        {
            sb.Append('[');
            for (int j = 0; j < m; j++)
                sb.Append(' ').Append(cells[i, j].PadLeft(width[j]));
            sb.Append(" ]");
            if (i < n - 1) sb.AppendLine();
        }
        return sb.ToString();
    }
}
