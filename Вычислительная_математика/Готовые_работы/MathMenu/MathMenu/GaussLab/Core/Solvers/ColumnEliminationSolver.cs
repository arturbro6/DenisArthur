#nullable enable
using System;
using System.Collections.Generic;
using System.Text;
using GaussLab.Core.Formatting;

namespace GaussLab.Core.Solvers;

/// <summary>
/// Задание 1. Метод Гаусса — последовательное исключение неизвестных по столбцам.
/// Ведущая строка на каждом шаге делится на диагональный (ведущий) элемент,
/// поэтому треугольная матрица получается с единичной диагональю.
/// </summary>
public sealed class ColumnEliminationSolver : GaussSolverBase
{
    public override string Name => "Метод Гаусса — последовательное исключение неизвестных по столбцам";

    public override string ShortName => "Гаусс (по столбцам)";

    public override StageResult Forward(bool detailed = true)
    {
        EnsureCanStartForward();

        var log = new StringBuilder();
        log.AppendLine("ПРЯМОЙ ХОД — метод последовательного исключения неизвестных по столбцам");
        log.AppendLine(new string('=', 82));
        log.AppendLine();

        AppendSource(log);
        log.AppendLine("Ведущая строка на каждом шаге делится на ведущий элемент a(i,i)");
        log.AppendLine("(i = 1..n−1), поэтому строки 1..n−1 получают единичную диагональ.");
        log.AppendLine("Последняя строка остаётся в виде ã(n,n)·x(n) = ã(n,n+1).");
        log.AppendLine();

        for (int i = 0; i < N - 1; i++)
        {
            double pivot = M[i, i];
            CheckPivot(i, pivot);

            log.AppendLine($"Шаг {i + 1}. Ведущий элемент a({i + 1},{i + 1}) = {Num.Value(pivot)}");

            for (int j = i; j <= N; j++)
                M[i, j] /= pivot;

            log.AppendLine($"  Ведущая строка {i + 1} разделена на a({i + 1},{i + 1}) = {Num.Value(pivot)}:");
            log.AppendLine("  диагональный элемент стал равен 1.");
            log.AppendLine($"  Исключаем x{i + 1} из строк {i + 2}..{N}:");

            for (int k = i + 1; k < N; k++)
            {
                double factor = M[k, i];

                if (detailed)
                {
                    log.AppendLine(
                        $"    строка {k + 1}: коэффициент преобразования a({k + 1},{i + 1}) = {Num.Value(factor)}");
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
        log.AppendLine("строки 1..n−1 имеют единичную диагональ, последняя строка — нет.");
        log.AppendLine(MatrixText.Augmented(M));

        return new StageResult(log.ToString(), Snapshot());
    }

    public override StageResult Backward()
    {
        EnsureForwardDone();

        var log = new StringBuilder();
        log.AppendLine("ОБРАТНЫЙ ХОД — метод обратной подстановки");
        log.AppendLine(new string('=', 82));
        log.AppendLine();
        log.AppendLine("Матрица, полученная после прямого хода:");
        log.AppendLine(MatrixText.Augmented(M));
        log.AppendLine();
        log.AppendLine("Формулы: x(n) = ã(n,n+1)/ã(n,n);");
        log.AppendLine("         x(i) = ã(i,n+1) − Σ ã(i,j)·x(j),  j = i+1..n  (диагональ равна 1)");
        log.AppendLine();

        var x = new double[N];

        double lastPivot = M[N - 1, N - 1];
        CheckPivot(N - 1, lastPivot);

        x[N - 1] = M[N - 1, N] / lastPivot;
        log.AppendLine(
            $"x{N} = ã({N},{N + 1})/ã({N},{N}) = {Num.Value(M[N - 1, N])}/{Num.Value(lastPivot)} = {Num.Root(x[N - 1])}");

        for (int i = N - 2; i >= 0; i--)
        {
            var terms = new List<(double Coef, double X)>();
            double sum = 0;

            for (int j = i + 1; j < N; j++)
            {
                terms.Add((M[i, j], x[j]));
                sum += M[i, j] * x[j];
            }

            x[i] = M[i, N] - sum;
            log.AppendLine(
                $"x{i + 1} = {Num.Value(M[i, N])} − ({SumText(terms)}) = {Num.Root(x[i])}");
        }

        LastSolution = x;
        Solved = true;

        log.AppendLine();
        log.AppendLine("ОТВЕТ");
        log.AppendLine(new string('-', 82));
        for (int i = 0; i < N; i++)
            log.AppendLine($"  x{i + 1} = {Num.Root(x[i])}");

        log.AppendLine();
        log.AppendLine($"Проверка: max|Ax − b| = {Num.Scientific(MaxResidual(x))}");

        return new StageResult(log.ToString(), Snapshot(), x);
    }
}
