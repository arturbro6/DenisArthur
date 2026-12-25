#nullable enable
using System;
using System.Text;
using GaussLab.Core.Formatting;

namespace GaussLab.Core.Solvers;

/// <summary>
/// Задание 3. Метод Гаусса–Жордана: расширенная матрица приводится не к треугольному,
/// а к диагональному виду. На каждом шаге i-й столбец исключается из всех строк,
/// кроме ведущей; элементы исключаемого столбца записываются нулями без вычислений.
/// Обратный ход сводится к делению свободных членов на диагональные элементы.
/// </summary>
public sealed class GaussJordanSolver : GaussSolverBase
{
    public override string Name => "Метод Гаусса–Жордана (приведение расширенной матрицы к диагональному виду)";

    public override string ShortName => "Гаусс–Жордан";

    public override StageResult Forward(bool detailed = true)
    {
        EnsureCanStartForward();

        var log = new StringBuilder();
        log.AppendLine("ПРЯМОЙ ХОД — метод Гаусса–Жордана (диагонализация)");
        log.AppendLine(new string('=', 82));
        log.AppendLine();

        AppendSource(log);
        log.AppendLine("В отличие от обычного метода Гаусса, на каждом шаге i-й столбец");
        log.AppendLine("исключается из ВСЕХ строк, кроме ведущей (и сверху, и снизу от диагонали).");
        log.AppendLine("Обрабатываются все n столбцов — только тогда матрица становится диагональной.");
        log.AppendLine("Ведущая строка не преобразуется, а элементы исключаемого столбца");
        log.AppendLine("записываются нулями без вычислений.");
        log.AppendLine();

        for (int i = 0; i < N; i++)
        {
            double pivot = M[i, i];
            CheckPivot(i, pivot);

            log.AppendLine($"Шаг {i + 1}. Ведущий элемент a({i + 1},{i + 1}) = {Num.Value(pivot)}");
            log.AppendLine($"  Исключаем x{i + 1} из всех строк, кроме ведущей {i + 1}:");

            bool any = false;
            for (int k = 0; k < N; k++)
            {
                if (k == i) continue;
                if (Math.Abs(M[k, i]) < 1e-15) continue;

                any = true;
                double factor = M[k, i] / pivot;

                if (detailed)
                {
                    log.AppendLine(
                        $"    строка {k + 1}: коэффициент ã({k + 1},{i + 1}) = {Num.Value(M[k, i])}/{Num.Value(pivot)} = {Num.Value(factor)}");
                }

                M[k, i] = 0;
                for (int j = i + 1; j <= N; j++)
                    M[k, j] -= factor * M[i, j];
            }

            if (!any)
                log.AppendLine("    (все остальные элементы столбца уже равны нулю)");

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
        log.AppendLine("Матрица приведена к диагональному виду:");
        log.AppendLine(MatrixText.Augmented(M));
        log.AppendLine();
        log.AppendLine("Обратный ход сводится к делению: x(i) = ã(i,n+1)/ã(i,i).");

        return new StageResult(log.ToString(), Snapshot());
    }

    public override StageResult Backward()
    {
        EnsureForwardDone();

        var log = new StringBuilder();
        log.AppendLine("ОБРАТНЫЙ ХОД — деление диагональных элементов");
        log.AppendLine(new string('=', 82));
        log.AppendLine();
        log.AppendLine("После прямого хода получена диагональная матрица:");
        log.AppendLine(MatrixText.Augmented(M));
        log.AppendLine();
        log.AppendLine("Формула: x(i) = ã(i,n+1) / ã(i,i),  i = 1..n");
        log.AppendLine();

        var x = new double[N];
        for (int i = 0; i < N; i++)
        {
            double pivot = M[i, i];
            CheckPivot(i, pivot);

            x[i] = M[i, N] / pivot;
            log.AppendLine(
                $"x{i + 1} = ã({i + 1},{N + 1})/ã({i + 1},{i + 1}) = {Num.Value(M[i, N])}/{Num.Value(pivot)} = {Num.Root(x[i])}");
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
