#nullable enable
using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Text;
using System.Text.RegularExpressions;

namespace GaussLab.Core.Parsing;

/// <summary>Ошибка формата пользовательского ввода.</summary>
public sealed class InputFormatException : Exception
{
    public InputFormatException(string message) : base(message)
    {
    }
}

/// <summary>Разобранная система: матрица A и столбец свободных членов B.</summary>
public sealed record ParsedSystem(double[,] A, double[] B)
{
    public int Size => A.GetLength(0);
}

/// <summary>
/// Разбор матрицы из текста. Числа разделяются пробелами, табуляцией, запятыми
/// или точками с запятой; строки — переводами строк. Допускается десятичная запятая
/// («0,5»), знак минус «−», а также расширенная запись со столбцом B через «|».
/// </summary>
public static class MatrixParser
{
    public const int MaxSize = 20;

    private static readonly Regex DecimalComma = new(@"(?<=\d),(?=\d)", RegexOptions.Compiled);

    public static ParsedSystem Parse(string matrixText, string vectorText)
    {
        var lines = SplitLines(matrixText);
        if (lines.Count == 0)
            throw new InputFormatException(
                "Не задана матрица A. Введите числа: столбцы — через пробел, строки — с новой строки.");

        if (lines.Count > MaxSize)
            throw new InputFormatException($"Слишком большой размер системы: {lines.Count} строк (максимум {MaxSize}).");

        var rows = new List<double[]>(lines.Count);
        var pipedB = new List<double>();
        bool hasPipe = false;

        for (int index = 0; index < lines.Count; index++)
        {
            string line = lines[index];
            int lineNumber = index + 1;

            if (line.IndexOf('|') >= 0)
            {
                var parts = line.Split('|');
                if (parts.Length != 2)
                    throw new InputFormatException(
                        $"Строка {lineNumber}: символ «|» должен встречаться один раз (разделяет A и B).");

                hasPipe = true;
                rows.Add(ParseNumbers(parts[0], lineNumber, "A"));
                var right = ParseNumbers(parts[1], lineNumber, "B");
                if (right.Length != 1)
                    throw new InputFormatException(
                        $"Строка {lineNumber}: справа от «|» должно быть одно число (свободный член).");
                pipedB.Add(right[0]);
            }
            else
            {
                rows.Add(ParseNumbers(line, lineNumber, "A"));
            }
        }

        int n = rows.Count;
        int m = rows[0].Length;
        if (m == 0)
            throw new InputFormatException("Строка 1 не содержит чисел.");

        for (int i = 0; i < n; i++)
        {
            if (rows[i].Length != m)
                throw new InputFormatException(
                    $"Разное количество чисел в строках: в строке 1 — {m}, в строке {i + 1} — {rows[i].Length}. " +
                    "Матрица должна быть прямоугольной.");
        }

        double[] b;
        if (!string.IsNullOrWhiteSpace(vectorText))
        {
            if (hasPipe)
                throw new InputFormatException(
                    "Столбец B задан дважды: и через «|» в поле матрицы, и в отдельном поле B. Оставьте один способ.");

            var bValues = ParseNumbers(vectorText, 0, "B");
            if (bValues.Length != n)
                throw new InputFormatException(
                    $"В столбце B должно быть {n} чисел (по числу строк матрицы), а введено {bValues.Length}.");
            b = bValues;

            if (m != n)
                throw new InputFormatException(
                    $"Матрица A должна быть квадратной: строк — {n}, столбцов — {m}. " +
                    "Проверьте, что каждая строка содержит ровно n чисел.");
        }
        else if (hasPipe)
        {
            if (m != n)
                throw new InputFormatException(
                    $"Матрица A должна быть квадратной: строк — {n}, столбцов — {m}.");
            b = pipedB.ToArray();
        }
        else if (m == n + 1)
        {
            // Расширенная запись без «|»: последний столбец считается столбцом B.
            b = new double[n];
            var a = new double[n, n];
            for (int i = 0; i < n; i++)
            {
                for (int j = 0; j < n; j++) a[i, j] = rows[i][j];
                b[i] = rows[i][n];
            }
            return new ParsedSystem(a, b);
        }
        else
        {
            throw new InputFormatException(
                "Не задан столбец свободных членов B. Введите его в отдельном поле " +
                "или добавьте столбец B в поле матрицы через «|».");
        }

        var matrix = new double[n, n];
        for (int i = 0; i < n; i++)
        for (int j = 0; j < n; j++)
            matrix[i, j] = rows[i][j];

        return new ParsedSystem(matrix, b);
    }

    private static List<string> SplitLines(string text)
    {
        if (string.IsNullOrWhiteSpace(text)) return new List<string>();

        return text
            .Replace("\r\n", "\n")
            .Replace('\r', '\n')
            .Split('\n')
            .Select(line => line.Trim())
            .Where(line => line.Length > 0)
            .ToList();
    }

    private static double[] ParseNumbers(string text, int lineNumber, string field)
    {
        string normalized = Normalize(text);
        var tokens = normalized
            .Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries)
            .SelectMany(token => token.Split(new[] { ',', ';' }, StringSplitOptions.RemoveEmptyEntries))
            .ToArray();

        if (tokens.Length == 0)
        {
            string where = lineNumber > 0 ? $" в строке {lineNumber}" : string.Empty;
            throw new InputFormatException($"Не найдено ни одного числа{where} (поле {field}).");
        }

        var values = new double[tokens.Length];
        for (int i = 0; i < tokens.Length; i++)
        {
            string token = tokens[i];
            if (!double.TryParse(token, NumberStyles.Float, CultureInfo.InvariantCulture, out double value) ||
                !DoubleCompat.IsFinite(value))
            {
                string where = lineNumber > 0 ? $" (строка {lineNumber}, поле {field})" : $" (поле {field})";
                throw new InputFormatException(
                    $"Не удалось распознать число «{token}»{where}. " +
                    "Используйте запись вида 5, −2.5, 0,001 или 1e−3.");
            }

            values[i] = value;
        }

        return values;
    }

    private static string Normalize(string text)
    {
        var sb = new StringBuilder(text.Length);
        foreach (char ch in text)
        {
            sb.Append(ch switch
            {
                '\u00A0' or '\u2009' or '\u202F' => ' ',
                '−' or '–' or '—' => '-',
                _ => ch
            });
        }

        // Десятичная запятая: «0,5» → «0.5» (запятая между цифрами).
        return DecimalComma.Replace(sb.ToString(), ".");
    }
}
