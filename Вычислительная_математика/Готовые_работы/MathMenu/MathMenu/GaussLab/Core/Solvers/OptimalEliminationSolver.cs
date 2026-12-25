#nullable enable
using System;
using System.Collections.Generic;
using System.Text;
using GaussLab.Core.Formatting;

namespace GaussLab.Core.Solvers;

/// <summary>
/// Задание 2. Метод оптимального исключения неизвестных: ведущая строка не делится
/// на ведущий элемент, а для каждой k-й строки вычисляется коэффициент преобразования
/// ã(k,i) = a(k,i)/a(i,i). Экономит n операций деления на прямом ходе.
/// </summary>
public class OptimalEliminationSolver : GaussSolverBase
{
    public override string Name => "Метод оптимального исключения неизвестных (без нормировки ведущей строки)";

    public override string ShortName => "Оптимальное исключение";

    public override StageResult Forward(bool detailed = true)
    {
        EnsureCanStartForward();

        var log = new StringBuilder();
        log.AppendLine("ПРЯМОЙ ХОД — метод оптимального исключения неизвестных");
        log.AppendLine(new string('=', 82));
        log.AppendLine();

        AppendSource(log);
        log.AppendLine("Ведущая строка не нормируется: для каждой k-й строки вычисляется");
        log.AppendLine("коэффициент преобразования ã(k,i) = a(k,i)/a(i,i), после чего из неё");
        log.AppendLine("вычитается ведущая строка, умноженная на этот коэффициент.");
        log.AppendLine("В результате получается треугольная матрица с неединичной диагональю.");
        log.AppendLine();

        for (int i = 0; i < N - 1; i++)
        {
            double pivot = M[i, i];
            CheckPivot(i, pivot);

            log.AppendLine($"Шаг {i + 1}. Ведущий элемент a({i + 1},{i + 1}) = {Num.Value(pivot)}");
            log.AppendLine($"  Исключаем x{i + 1} из строк {i + 2}..{N}:");

            for (int k = i + 1; k < N; k++)
            {
                double factor = M[k, i] / pivot;

                if (detailed)
                {
                    log.AppendLine(
                        $"    строка {k + 1}: коэффициент ã({k + 1},{i + 1}) = a({k + 1},{i + 1})/a({i + 1},{i + 1}) = " +
                        $"{Num.Value(M[k, i])}/{Num.Value(pivot)} = {Num.Value(factor)}");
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
        log.AppendLine("Матрица приведена к верхнетреугольному виду (диагональ не единичная):");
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
        log.AppendLine("         x(i) = (ã(i,n+1) − Σ ã(i,j)·x(j)) / ã(i,i),  j = i+1..n");
        log.AppendLine();

        var x = new double[N];
        double lastPivot = M[N - 1, N - 1];
        CheckPivot(N - 1, lastPivot);

        x[N - 1] = M[N - 1, N] / lastPivot;
        log.AppendLine(
            $"x{N} = ã({N},{N + 1})/ã({N},{N}) = {Num.Value(M[N - 1, N])}/{Num.Value(lastPivot)} = {Num.Root(x[N - 1])}");

        for (int i = N - 2; i >= 0; i--)
        {
            double pivot = M[i, i];
            CheckPivot(i, pivot);

            var terms = new List<(double Coef, double X)>();
            double sum = 0;

            for (int j = i + 1; j < N; j++)
            {
                terms.Add((M[i, j], x[j]));
                sum += M[i, j] * x[j];
            }

            x[i] = (M[i, N] - sum) / pivot;
            log.AppendLine(
                $"x{i + 1} = ({Num.Value(M[i, N])} − ({SumText(terms)})) / {Num.Value(pivot)} = {Num.Root(x[i])}");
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
