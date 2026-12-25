using System;
using System.Collections.Generic;

namespace MathMenu.core
{
    public enum NonlinMethod
    {
        Newton = 0,
        Bisection = 1,
        Chords = 2
    }

    public class NonlinRow
    {
        public int Start;
        public int Iteration;
        public double A;
        public double B;
        public double X;
        public double F;
        public double Delta;
    }

    public class NonlinResult
    {
        public bool Converged;
        public double Root;
        public double X0;
        public double FixedPoint;
        public int Iterations;
        public string Message;
        public List<NonlinRow> Rows = new List<NonlinRow>();
    }

    public class IsolationInterval
    {
        public int Index;
        public double A;
        public double B;
        public double FA;
        public double FB;
        public bool Monotonic;
    }

    public static class Nonlinear
    {
        public const double DefEps = 0.000001;
        public const double DefH = 0.1;

        public static string EquationName(int eq)
        {
            return (eq == 0) ? "контрольный пример: x³ − 12x − 8 = 0"
                             : "индивидуальное: x³ + 4x − 6 = 0";
        }

        public static string EquationText(int eq)
        {
            return (eq == 0)
                ? "f(x) = x³ − 12x − 8 = 0\nf′(x) = 3x² − 12,   f″(x) = 6x"
                : "f(x) = x³ + 4x − 6 = 0\nf′(x) = 3x² + 4,   f″(x) = 6x";
        }

        public static string EquationShort(int eq)
        {
            return (eq == 0) ? "x³ − 12x − 8 = 0" : "x³ + 4x − 6 = 0";
        }

        public static double Func(int eq, double x)
        {
            if (eq == 0)
            {
                return x * x * x - 12 * x - 8;
            }
            return x * x * x + 4 * x - 6;
        }

        public static double Deriv(int eq, double x)
        {
            if (eq == 0)
            {
                return 3 * x * x - 12;
            }
            return 3 * x * x + 4;
        }

        public static double Deriv2(int eq, double x)
        {
            return 6 * x;
        }

        public static void Defaults(int eq, out double a, out double b)
        {
            if (eq == 0)
            {
                a = -1;
                b = 1;
            }
            else
            {
                a = -0.1;
                b = 1.2;
            }
        }

        public static string MethodName(NonlinMethod method)
        {
            if (method == NonlinMethod.Newton)
            {
                return "метод касательных (Ньютона)";
            }
            if (method == NonlinMethod.Bisection)
            {
                return "метод дихотомии";
            }
            return "метод хорд";
        }


        public static List<IsolationInterval> Separate(int eq, double a, double b, double h)
        {
            if (b <= a)
            {
                throw new InvalidOperationException("верхняя граница должна быть больше нижней");
            }
            if (h <= 0)
            {
                throw new InvalidOperationException("шаг отделения должен быть положительным");
            }
            if ((b - a) / h > 1000000)
            {
                throw new InvalidOperationException("слишком мелкий шаг отделения");
            }

            List<IsolationInterval> intervals = new List<IsolationInterval>();
            int n = (int)Math.Ceiling((b - a) / h);
            if (n < 1)
            {
                n = 1;
            }
            double step = (b - a) / n;

            double x1 = a;
            double f1 = Func(eq, x1);
            for (int i = 0; i < n; i++)
            {
                double x2 = (i == n - 1) ? b : a + step * (i + 1);
                double f2 = Func(eq, x2);

                bool differentSigns = (f1 < 0 && f2 > 0) || (f1 > 0 && f2 < 0);
                if (differentSigns)
                {
                    IsolationInterval item = new IsolationInterval();
                    item.Index = intervals.Count + 1;
                    item.A = x1;
                    item.B = x2;
                    item.FA = f1;
                    item.FB = f2;
                    item.Monotonic = IsMonotonic(eq, x1, x2);
                    intervals.Add(item);
                }
                else if (Math.Abs(f1) < 1e-12)
                {
                    IsolationInterval item = new IsolationInterval();
                    item.Index = intervals.Count + 1;
                    item.A = x1;
                    item.B = x1;
                    item.FA = f1;
                    item.FB = f1;
                    item.Monotonic = true;
                    intervals.Add(item);
                }

                x1 = x2;
                f1 = f2;
            }

            return intervals;
        }

        private static bool IsMonotonic(int eq, double a, double b)
        {
            int count = 8;
            bool hasPositive = false;
            bool hasNegative = false;
            for (int i = 0; i <= count; i++)
            {
                double x = a + (b - a) * i / count;
                double d = Deriv(eq, x);
                if (d > 0)
                {
                    hasPositive = true;
                }
                else if (d < 0)
                {
                    hasNegative = true;
                }
            }
            return !(hasPositive && hasNegative);
        }


        public static NonlinResult Newton(int eq, double x0, double eps, int maxIterations)
        {
            if (eps <= 0)
            {
                throw new InvalidOperationException("точность должна быть положительной");
            }

            NonlinResult result = new NonlinResult();
            result.X0 = x0;
            result.FixedPoint = double.NaN;

            double x = x0;
            for (int i = 1; i <= maxIterations; i++)
            {
                double f = Func(eq, x);
                double df = Deriv(eq, x);
                if (Math.Abs(df) < 1e-14)
                {
                    result.Message = "производная близка к нулю — метод неприменим";
                    return result;
                }

                double xNew = x - f / df;
                if (double.IsNaN(xNew) || double.IsInfinity(xNew))
                {
                    result.Message = "итерационный процесс расходится";
                    return result;
                }

                double delta = Math.Abs(xNew - x);
                NonlinRow row = new NonlinRow();
                row.Start = -1;
                row.Iteration = i;
                row.A = x;
                row.B = xNew;
                row.X = xNew;
                row.F = Func(eq, xNew);
                row.Delta = delta;
                result.Rows.Add(row);

                x = xNew;
                if (delta <= eps)
                {
                    result.Converged = true;
                    result.Root = x;
                    result.Iterations = i;
                    return result;
                }
                if (Math.Abs(x) > 1e12)
                {
                    result.Message = "итерационный процесс расходится";
                    return result;
                }
            }

            result.Message = "не достигнута заданная точность за " +
                             maxIterations.ToString() + " итераций";
            result.Root = x;
            result.Iterations = maxIterations;
            return result;
        }


        public static NonlinResult Bisection(int eq, double a, double b, double eps, int maxIterations)
        {
            if (b <= a)
            {
                throw new InvalidOperationException("верхняя граница должна быть больше нижней");
            }
            if (eps <= 0)
            {
                throw new InvalidOperationException("точность должна быть положительной");
            }

            NonlinResult result = new NonlinResult();
            double fa = Func(eq, a);
            double fb = Func(eq, b);

            if (Math.Abs(fa) < 1e-12)
            {
                result.Converged = true;
                result.Root = a;
                result.Iterations = 0;
                return result;
            }
            if (Math.Abs(fb) < 1e-12)
            {
                result.Converged = true;
                result.Root = b;
                result.Iterations = 0;
                return result;
            }
            if (fa * fb > 0)
            {
                throw new InvalidOperationException(
                    "на концах отрезка функция имеет одинаковые знаки — корень не отделён");
            }

            double left = a;
            double right = b;
            int iteration = 0;
            while (right - left > eps && iteration < maxIterations)
            {
                iteration++;
                double x = (left + right) / 2;
                double fx = Func(eq, x);

                if (fa * fx < 0)
                {
                    right = x;
                    fb = fx;
                }
                else
                {
                    left = x;
                    fa = fx;
                }

                NonlinRow row = new NonlinRow();
                row.Start = -1;
                row.Iteration = iteration;
                row.A = left;
                row.B = right;
                row.X = x;
                row.F = fx;
                row.Delta = right - left;
                result.Rows.Add(row);

                if (Math.Abs(fx) < 1e-15)
                {
                    result.Converged = true;
                    result.Root = x;
                    result.Iterations = iteration;
                    return result;
                }
            }

            result.Root = (left + right) / 2;
            result.Iterations = iteration;
            result.Converged = (right - left <= eps);
            result.Message = result.Converged
                ? ""
                : "не достигнута заданная точность за " + maxIterations.ToString() + " итераций";
            return result;
        }


        public static NonlinResult Chords(int eq, double a, double b, double eps, int maxIterations)
        {
            if (b <= a)
            {
                throw new InvalidOperationException("верхняя граница должна быть больше нижней");
            }
            if (eps <= 0)
            {
                throw new InvalidOperationException("точность должна быть положительной");
            }

            double fa = Func(eq, a);
            double fb = Func(eq, b);
            if (fa * fb > 0)
            {
                throw new InvalidOperationException(
                    "на концах отрезка функция имеет одинаковые знаки — корень не отделён");
            }

            NonlinResult result = new NonlinResult();
            if (Math.Abs(fa) < 1e-12)
            {
                result.Converged = true;
                result.Root = a;
                result.Iterations = 0;
                return result;
            }
            if (Math.Abs(fb) < 1e-12)
            {
                result.Converged = true;
                result.Root = b;
                result.Iterations = 0;
                return result;
            }

            double fixedPoint;
            double x;

            if (fa * Deriv2(eq, a) > 0)
            {
                fixedPoint = a;
                x = b;
            }
            else if (fb * Deriv2(eq, b) > 0)
            {
                fixedPoint = b;
                x = a;
            }
            else
            {
                if (Math.Abs(fa) <= Math.Abs(fb))
                {
                    fixedPoint = a;
                    x = b;
                }
                else
                {
                    fixedPoint = b;
                    x = a;
                }
            }

            result.FixedPoint = fixedPoint;
            result.X0 = x;
            double fFixed = Func(eq, fixedPoint);

            for (int i = 1; i <= maxIterations; i++)
            {
                double fx = Func(eq, x);
                double denominator = fx - fFixed;
                if (Math.Abs(denominator) < 1e-15)
                {
                    result.Message = "знаменатель формулы хорды близок к нулю";
                    result.Root = x;
                    result.Iterations = i - 1;
                    return result;
                }

                double xNew = x - fx * (x - fixedPoint) / denominator;
                double delta = Math.Abs(xNew - x);

                NonlinRow row = new NonlinRow();
                row.Start = -1;
                row.Iteration = i;
                row.A = fixedPoint;
                row.B = x;
                row.X = xNew;
                row.F = Func(eq, xNew);
                row.Delta = delta;
                result.Rows.Add(row);

                x = xNew;
                if (delta <= eps)
                {
                    result.Converged = true;
                    result.Root = x;
                    result.Iterations = i;
                    return result;
                }
            }

            result.Root = x;
            result.Iterations = maxIterations;
            result.Message = "не достигнута заданная точность за " +
                             maxIterations.ToString() + " итераций";
            return result;
        }
    }
}
