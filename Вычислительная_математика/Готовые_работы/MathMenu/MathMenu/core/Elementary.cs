using System;
using System.Collections.Generic;

namespace MathMenu.core
{
    public enum ElementaryMethod { Exp, Sin, SquareRoot, InverseSquareRoot }

    public class ElementaryRow
    {
        public int K;
        public int Power;
        public double Coefficient;
        public double P;
        public double U;
        public double C;
        public double Difference;
    }

    public class ElementaryResult
    {
        public double Value;
        public double Reference;
        public double Error;
        public bool Converged;
        public string Message;
        public List<ElementaryRow> Rows = new List<ElementaryRow>();
    }

    public static class Elementary
    {
        // Коэффициенты непосредственно из заданий 1 и 2 к ЛР № 3 (часть 1).
        private static readonly double[] ExpA = {
            0.9999998, 1.0000000, 0.5000063, 0.1666674,
            0.0416350, 0.0083298, 0.0014393, 0.0002040
        };
        private static readonly double[] SinA = {
            1.000000002, -0.166666589, 0.008333075,
            -0.000198107, 0.000002608
        };

        public static string Name(ElementaryMethod method)
        {
            switch (method)
            {
                case ElementaryMethod.Exp: return "eˣ — метод Чебышёва";
                case ElementaryMethod.Sin: return "sin(x) — метод Чебышёва";
                case ElementaryMethod.SquareRoot: return "√x — метод итераций";
                default: return "1/√x — метод итераций";
            }
        }

        public static bool IsPolynomial(ElementaryMethod method)
        {
            return method == ElementaryMethod.Exp || method == ElementaryMethod.Sin;
        }

        private static bool Finite(double value)
        {
            return !double.IsNaN(value) && !double.IsInfinity(value);
        }

        public static ElementaryResult Calculate(ElementaryMethod method, double x,
            double y0, double eps, int maxIterations)
        {
            if (!Finite(x) || !Finite(eps) || eps <= 0)
                throw new ArgumentException("Введите конечный аргумент и положительную точность.");
            if (maxIterations < 1 || maxIterations > 10000)
                throw new ArgumentException("Число итераций должно быть от 1 до 10000.");
            if (!Enum.IsDefined(typeof(ElementaryMethod), method))
                throw new ArgumentException("Неизвестный метод.");
            if (IsPolynomial(method)) return Polynomial(method, x, eps);
            return Iterate(method, x, y0, eps, maxIterations);
        }

        private static ElementaryResult Polynomial(ElementaryMethod method, double x, double eps)
        {
            bool sin = method == ElementaryMethod.Sin;
            double limit = sin ? Math.PI / 2 : 1;
            if (Math.Abs(x) > limit)
                throw new ArgumentException(sin ? "Для sin(x): |x| ≤ π/2." : "Для eˣ: |x| ≤ 1.");
            double[] a = sin ? SinA : ExpA;
            double p = sin ? x : 1;
            double factor = sin ? x * x : x;
            double c = 0;
            bool smallTerm = false;
            var result = new ElementaryResult();
            result.Reference = sin ? Math.Sin(x) : Math.Exp(x);
            for (int k = 0; k < a.Length; k++)
            {
                double u = p * a[k];
                c += u;
                result.Rows.Add(new ElementaryRow {
                    K = k, Power = sin ? 2 * k + 1 : k, Coefficient = a[k],
                    P = p, U = u, C = c, Difference = Math.Abs(u)
                });
                // В лекции: P := P*x; U := P*a[k]; C := C+U;
                // проверка точности после первого члена, а также границы массива.
                if (k > 0 && Math.Abs(u) <= eps)
                {
                    smallTerm = true;
                    break;
                }
                p *= factor;
            }
            result.Value = c;
            result.Error = Math.Abs(c - result.Reference);
            // Малый член ряда не гарантирует точность всего приближения.
            result.Converged = result.Error <= eps;
            result.Message = (smallTerm ? "Останов: |Uₖ| ≤ ε." : "Использованы все коэффициенты.") +
                (result.Converged ? " Контрольная точность достигнута." :
                 " Контрольная погрешность выше ε; точность данным набором коэффициентов не подтверждена.");
            return result;
        }

        private static ElementaryResult Iterate(ElementaryMethod method, double x, double y0,
            double eps, int maxIterations)
        {
            if (x <= 0 || !Finite(y0) || y0 <= 0)
                throw new ArgumentException("Для итераций x > 0 и y₀ > 0.");
            bool inverse = method == ElementaryMethod.InverseSquareRoot;
            if (inverse && x * y0 * y0 >= 3)
                throw new ArgumentException("Для 1/√x выберите начальное y₀ так, чтобы 0 < x·y₀² < 3.");
            var result = new ElementaryResult();
            result.Reference = inverse ? 1 / Math.Sqrt(x) : Math.Sqrt(x);
            double y = y0;
            result.Rows.Add(new ElementaryRow { K = 0, C = y, Difference = 0 });
            bool smallStep = false;
            for (int i = 1; i <= maxIterations; i++)
            {
                double next = inverse ? y / 2 * (3 - x * y * y) : (y + x / y) / 2;
                if (!Finite(next) || next <= 0)
                    throw new InvalidOperationException("Итерационный процесс расходится.");
                double delta = Math.Abs(next - y);
                result.Rows.Add(new ElementaryRow { K = i, C = next, Difference = delta });
                y = next;
                if (delta <= eps) { smallStep = true; break; }
            }
            result.Value = y;
            result.Error = Math.Abs(y - result.Reference);
            result.Converged = smallStep && result.Error <= eps;
            result.Message = smallStep
                ? (result.Converged ? "Точность достигнута." : "Шаг мал, но контрольная погрешность выше ε.")
                : "Достигнут предел числа итераций.";
            return result;
        }
    }
}
