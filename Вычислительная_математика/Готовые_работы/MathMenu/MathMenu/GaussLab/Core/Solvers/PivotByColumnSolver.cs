#nullable enable
using System;
using System.Collections.Generic;
using System.Text;
using GaussLab.Core.Formatting;

namespace GaussLab.Core.Solvers;

/// <summary>
/// Метод Гаусса с выбором главного элемента по столбцу (вариант 2 из лекции):
/// в i-м столбце среди строк i..n ищется максимальный по модулю элемент,
/// строка с ним ставится на место i-й, после чего выполняется исключение
/// по схеме оптимального исключения. Перестановка строк не требует
/// перенумерации неизвестных (в отличие от выбора по строкам).
/// </summary>
public sealed class PivotByColumnSolver : OptimalEliminationSolver
{
    public override string Name => "Метод Гаусса с выбором главного элемента по столбцу (частичный выбор)";

    public override string ShortName => "Выбор главного элемента";

    protected override bool UsesPivoting => true;

    public override StageResult Forward(bool detailed = true)
    {
        EnsureCanStartForward();

        var log = new StringBuilder();
        log.AppendLine("ПРЯМОЙ ХОД — метод Гаусса с выбором главного элемента по столбцу");
        log.AppendLine(new string('=', 82));
        log.AppendLine();

        AppendSource(log);
        log.AppendLine("Перед исключением очередного неизвестного в столбце i среди строк i..n");
        log.AppendLine("ищется максимальный по модулю элемент. Строка с этим элементом");
        log.AppendLine("переставляется на место i-й, затем выполняется исключение.");
        log.AppendLine("Перестановка строк не меняет порядка неизвестных.");
        log.AppendLine();

        for (int i = 0; i < N - 1; i++)
        {
            int best = i;
            double bestAbs = Math.Abs(M[i, i]);
            for (int k = i + 1; k < N; k++)
            {
                double candidate = Math.Abs(M[k, i]);
                if (candidate > bestAbs)
                {
                    bestAbs = candidate;
                    best = k;
                }
            }

            log.AppendLine($"Шаг {i + 1}. Выбор главного элемента в столбце {i + 1} (строки {i + 1}..{N}):");

            if (detailed)
            {
                var values = new List<string>();
                for (int k = i; k < N; k++)
                    values.Add($"|a({k + 1},{i + 1})| = {Num.Value(Math.Abs(M[k, i]))}");
                log.AppendLine("  " + string.Join(";  ", values));
            }

            CheckPivot(i, M[best, i], pivotingUsed: true);

            if (best != i)
            {
                SwapRows(i, best);
                log.AppendLine(
                    $"  Максимальный по модулю элемент a({best + 1},{i + 1}) = {Num.Value(M[i, i])} — " +
                    $"переставляем строки {i + 1} и {best + 1}.");
            }
            else
            {
                log.AppendLine(
                    $"  Максимальный по модулю элемент уже стоит на диагонали: a({i + 1},{i + 1}) = {Num.Value(M[i, i])}.");
            }

            double pivot = M[i, i];
            log.AppendLine($"  Ведущий элемент a({i + 1},{i + 1}) = {Num.Value(pivot)}; исключаем x{i + 1}:");

            for (int k = i + 1; k < N; k++)
            {
                double factor = M[k, i] / pivot;

                if (detailed)
                {
                    log.AppendLine(
                        $"    строка {k + 1}: коэффициент ã({k + 1},{i + 1}) = {Num.Value(M[k, i])}/{Num.Value(pivot)} = {Num.Value(factor)}");
                }

                for (int j = i; j <= N; j++)
                    M[k, j] -= factor * M[i, j];

                M[k, i] = 0;
            }

            if (detailed)
            {
                log.AppendLine();
                log.AppendLine($"  Матрица после шага {i + 1}:");
                log.AppendLine(MatrixText.Augmented(M));
            }

            log.AppendLine();
        }

        ForwardDone = true;

        log.AppendLine("РЕЗУЛЬТАТ ПРЯМОГО ХОДА");
        log.AppendLine(new string('-', 82));
        log.AppendLine("Матрица приведена к верхнетреугольному виду:");
        log.AppendLine(MatrixText.Augmented(M));

        return new StageResult(log.ToString(), Snapshot());
    }

    private void SwapRows(int first, int second)
    {
        for (int j = 0; j <= N; j++)
            (M[first, j], M[second, j]) = (M[second, j], M[first, j]);
    }
}
