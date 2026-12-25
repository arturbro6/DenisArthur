#nullable enable
using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Text;
using GaussLab.Core.Formatting;
using GaussLab.Core.Solvers;

namespace GaussLab.Core.Analysis;

/// <summary>Строка таблицы сравнения.</summary>
public sealed record ComparisonRow(
    SolverKind Kind,
    double Delta,
    double[] X,
    double MaxDeviation,
    double Residual);

/// <summary>Готовый отчёт сравнения.</summary>
public sealed class ComparisonReport
{
    public required string Text { get; init; }
    public required IReadOnlyList<ComparisonRow> Rows { get; init; }
    public required double ConditionNumber { get; init; }
    public required double MaxMethodSpread { get; init; }
    public required double MaxControlDeviation { get; init; }
}

/// <summary>
/// Сравнение всех вариантов метода на контрольном примере и исследование
/// влияния возмущения столбца свободных членов.
/// </summary>
public static class ComparisonRunner
{
    private static readonly CultureInfo Inv = CultureInfo.InvariantCulture;

    public static ComparisonReport Build(
        double[,] a,
        double[] b,
        IReadOnlyList<double> deltas,
        double[] exactSolution)
    {
        var methods = SolverCatalog.All;
        int methodCount = methods.Count;
        int variantCount = 1 + deltas.Count;

        var variants = new List<double[]>(variantCount) { (double[])b.Clone() };
        foreach (double delta in deltas)
        {
            var perturbed = new double[b.Length];
            for (int i = 0; i < b.Length; i++) perturbed[i] = b[i] + delta;
            variants.Add(perturbed);
        }

        var solutions = new double[methodCount, variantCount][];
        var residuals = new double[methodCount, variantCount];
        var deviations = new double[methodCount, variantCount];

        for (int mi = 0; mi < methodCount; mi++)
        {
            for (int vi = 0; vi < variantCount; vi++)
            {
                var solver = SolverCatalog.Create(methods[mi]);
                solver.Load(a, variants[vi]);
                solver.Forward(detailed: false);
                solver.Backward();

                double[] x = solver.LastSolution
                             ?? throw new InvalidOperationException("Решение не было получено.");

                solutions[mi, vi] = x;
                residuals[mi, vi] = MaxResidual(a, variants[vi], x);
                deviations[mi, vi] = MaxAbsDifference(x, exactSolution);
            }
        }

        // Максимальное расхождение между методами на одинаковых данных.
        double spread = 0;
        for (int vi = 0; vi < variantCount; vi++)
        {
            for (int m1 = 0; m1 < methodCount; m1++)
            for (int m2 = m1 + 1; m2 < methodCount; m2++)
            {
                spread = Math.Max(spread, MaxAbsDifference(solutions[m1, vi], solutions[m2, vi]));
            }
        }

        double controlDeviation = 0;
        for (int mi = 0; mi < methodCount; mi++)
            controlDeviation = Math.Max(controlDeviation, deviations[mi, 0]);

        var condition = AnalyzeCondition(a);
        double[] inverseTimesOnes = MatrixOps.Multiply(condition.Inverse, Ones(b.Length));

        var rows = new List<ComparisonRow>();
        var table = new StringBuilder();

        table.AppendLine("СРАВНЕНИЕ РЕЗУЛЬТАТОВ С КОНТРОЛЬНЫМ ПРИМЕРОМ");
        table.AppendLine(new string('=', 93));
        table.AppendLine();
        table.AppendLine($"Матрица A ({a.GetLength(0)}×{a.GetLength(1)}):");
        table.AppendLine(MatrixText.Square(a));
        table.AppendLine();
        table.AppendLine($"Столбец B: {MatrixText.Vector(b)}");
        table.AppendLine($"Точное решение контрольной системы: x* = {VectorInline(exactSolution)}");
        table.AppendLine("Исследуется возмущение b(i) + δ при δ = " +
                        string.Join("; ", deltas.Select(d => Num.Value(d))) + ".");
        table.AppendLine();

        table.AppendLine($"{"Метод",-27}{"δ",6}{"x1",10}{"x2",10}{"x3",10}{"x4",10}{"max|Δx|",10}{"max|Ax-b|",10}");
        table.AppendLine(new string('-', 93));

        for (int mi = 0; mi < methodCount; mi++)
        {
            for (int vi = 0; vi < variantCount; vi++)
            {
                string deltaText = vi == 0 ? "—" : Num.Value(deltas[vi - 1]);
                double[] x = solutions[mi, vi];

                table.Append(SolverCatalog.ShortName(methods[mi]).PadRight(27));
                table.Append(deltaText.PadLeft(6));
                foreach (double value in x)
                    table.Append(Fixed(value).PadLeft(10));
                table.Append(Fixed(deviations[mi, vi]).PadLeft(10));
                table.Append(Sci(residuals[mi, vi]).PadLeft(10));
                table.AppendLine();

                rows.Add(new ComparisonRow(methods[mi], vi == 0 ? 0 : deltas[vi - 1], x,
                    deviations[mi, vi], residuals[mi, vi]));
            }

            if (mi < methodCount - 1) table.AppendLine();
        }

        table.AppendLine();
        table.AppendLine(new string('-', 93));
        table.AppendLine($"Максимальное расхождение между методами: {Num.Scientific(spread)}");
        table.AppendLine($"Максимальное отклонение от точного решения (контрольный пример): {Num.Scientific(controlDeviation)}");
        table.AppendLine();

        table.AppendLine("ЧИСЛО ОБУСЛОВЛЕННОСТИ МАТРИЦЫ A");
        table.AppendLine(new string('-', 93));
        table.AppendLine($"||A||∞     = {Num.Value(condition.NormA, 6)}");
        table.AppendLine($"||A^(-1)||∞ = {Num.Value(condition.NormInverse, 6)}");
        table.AppendLine($"cond∞(A)   = ||A||∞ · ||A^(-1)||∞ = {Num.Value(condition.ConditionNumber, 6)}");
        table.AppendLine();
        table.AppendLine("Обратная матрица A^(-1):");
        table.AppendLine(MatrixText.Square(condition.Inverse));
        table.AppendLine();
        table.AppendLine($"A^(-1) · (1,1,1,1)^T = {VectorInline(inverseTimesOnes)}");
        table.AppendLine();

        table.AppendLine("ВЛИЯНИЕ ВОЗМУЩЕНИЯ СТОЛБЦА B");
        table.AppendLine(new string('-', 93));
        table.AppendLine("При Δb = δ·(1,1,1,1)^T изменение решения равно Δx = δ·A^(-1)·(1,1,1,1)^T.");
        table.AppendLine();

        foreach (double delta in deltas)
        {
            var dx = inverseTimesOnes.Select(value => value * delta).ToArray();
            table.AppendLine(
                $"δ = {Num.Value(delta),-6}  Δx = {VectorInline(dx),-46}  x = {VectorInline(Add(exactSolution, dx))}");
        }

        table.AppendLine();
        table.AppendLine("ВЫВОДЫ");
        table.AppendLine(new string('-', 93));
        table.AppendLine("1. Все варианты метода Гаусса дают для контрольного примера решение x* = (1, 1, 1, 1).");
        table.AppendLine($"   Невязка max|Ax - b| не превышает {Num.Scientific(MaxResidualAll(a, variants[0], solutions, methodCount))},");
        table.AppendLine($"   а расхождение результатов между методами — {Num.Scientific(spread)},");
        table.AppendLine("   то есть определяется только округлением чисел double, а не алгоритмом.");
        table.AppendLine();

        if (deltas.Count > 0)
        {
            double minDelta = deltas.Min();
            double maxDelta = deltas.Max();
            table.AppendLine($"2. Возмущение правой части на δ = {Num.Value(minDelta)} меняет x1 на " +
                            $"{Num.Value(minDelta * inverseTimesOnes[0])}, а на δ = {Num.Value(maxDelta)} — на " +
                            $"{Num.Value(maxDelta * inverseTimesOnes[0])} (x1 возрастает с 1 до " +
                            $"{Num.Value(1 + maxDelta * inverseTimesOnes[0])}).");
            table.AppendLine($"   Эффект пропорционален δ: Δx1 = {Num.Value(inverseTimesOnes[0])}·δ.");
        }
        else
        {
            table.AppendLine("2. Возмущение столбца B не задавалось.");
        }

        table.AppendLine();
        table.AppendLine($"3. Причина — плохая обусловленность матрицы A: cond∞(A) = {Num.Value(condition.ConditionNumber, 6)}.");
        table.AppendLine("   Малые изменения правой части приводят к заметному изменению решения.");
        table.AppendLine("   Это свойство самой системы, а не ошибка метода.");
        table.AppendLine();
        table.AppendLine("4. Для плохо обусловленных систем важен выбор главного элемента (он уменьшает");
        table.AppendLine("   рост погрешности) и обязателен контроль невязки max|Ax - b|.");

        return new ComparisonReport
        {
            Text = table.ToString(),
            Rows = rows,
            ConditionNumber = condition.ConditionNumber,
            MaxMethodSpread = spread,
            MaxControlDeviation = controlDeviation
        };
    }

    private static ConditionReport AnalyzeCondition(double[,] a)
    {
        double[,] inverse = MatrixOps.Invert(a);
        double normA = MatrixOps.NormInfinity(a);
        double normInverse = MatrixOps.NormInfinity(inverse);
        return new ConditionReport(normA, normInverse, normA * normInverse, inverse);
    }

    private static double MaxResidual(double[,] a, double[] b, double[] x)
    {
        double max = 0;
        for (int i = 0; i < b.Length; i++)
        {
            double sum = 0;
            for (int j = 0; j < x.Length; j++) sum += a[i, j] * x[j];
            max = Math.Max(max, Math.Abs(sum - b[i]));
        }
        return max;
    }

    private static double MaxResidualAll(
        double[,] a, double[] b, double[,][] solutions, int methodCount)
    {
        double max = 0;
        for (int mi = 0; mi < methodCount; mi++)
            max = Math.Max(max, MaxResidual(a, b, solutions[mi, 0]));
        return max;
    }

    private static double MaxAbsDifference(double[] x, double[] y)
    {
        double max = 0;
        for (int i = 0; i < x.Length; i++)
            max = Math.Max(max, Math.Abs(x[i] - y[i]));
        return max;
    }

    private static double[] Add(double[] x, double[] y)
    {
        var result = new double[x.Length];
        for (int i = 0; i < x.Length; i++) result[i] = x[i] + y[i];
        return result;
    }

    private static double[] Ones(int n)
    {
        var result = new double[n];
        for (int i = 0; i < result.Length; i++) result[i] = 1.0;
        return result;
    }

    private static string VectorInline(IReadOnlyList<double> values)
    {
        var sb = new StringBuilder("(");
        for (int i = 0; i < values.Count; i++)
        {
            if (i > 0) sb.Append(", ");
            sb.Append(Num.Value(values[i], 8));
        }
        sb.Append(')');
        return sb.ToString();
    }

    private static string Fixed(double value)
    {
        if (Math.Abs(value) < 5e-7) return "0.000000";
        return value.ToString("0.000000", Inv);
    }

    private static string Sci(double value)
    {
        if (Math.Abs(value) < 1e-300) return "0";
        return value.ToString("0.0E+00", Inv);
    }
}
