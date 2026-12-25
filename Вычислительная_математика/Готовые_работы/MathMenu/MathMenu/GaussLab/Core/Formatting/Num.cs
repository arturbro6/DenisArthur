#nullable enable
using System;
using System.Globalization;

namespace GaussLab.Core.Formatting;

/// <summary>
/// Единое форматирование чисел для печати матриц, корней и невязок.
/// </summary>
public static class Num
{
    private static readonly CultureInfo Inv = CultureInfo.InvariantCulture;

    /// <summary>Компактная запись числа: целые — без дробной части, иначе до <paramref name="maxDecimals"/> знаков.</summary>
    public static string Value(double value, int maxDecimals = 6)
    {
        if (double.IsNaN(value)) return "NaN";
        if (double.IsPositiveInfinity(value)) return "+∞";
        if (double.IsNegativeInfinity(value)) return "−∞";

        double rounded = Math.Round(value);
        if (Math.Abs(value - rounded) <= 1e-12 * Math.Max(1.0, Math.Abs(value)))
            return rounded == 0 ? "0" : rounded.ToString("0", Inv);

        double abs = Math.Abs(value);
        if (abs >= 1e-5 && abs < 1e9)
            return value.ToString("0." + new string('#', maxDecimals), Inv);

        return value.ToString("0." + new string('#', 4) + "E+0", Inv);
    }

    /// <summary>Корень уравнения — с повышенной точностью (до 10 знаков).</summary>
    public static string Root(double value) => Value(value, 10);

    /// <summary>Коэффициент преобразования.</summary>
    public static string Coefficient(double value) => Value(value, 6);

    /// <summary>Научная запись для невязок и малых величин.</summary>
    public static string Scientific(double value)
    {
        if (value == 0) return "0";
        return value.ToString("0.000E+00", Inv);
    }

    /// <summary>Число со знаком («+ 2.5», «− 2.5», «0»).</summary>
    public static string Signed(double value, int maxDecimals = 6)
    {
        if (Math.Abs(value) < 1e-15) return "0";
        return value < 0
            ? "− " + Value(Math.Abs(value), maxDecimals)
            : "+ " + Value(value, maxDecimals);
    }
}
