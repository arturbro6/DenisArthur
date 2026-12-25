using System;
using MathMenu.core;
public static class ElementaryChecks
{
    static void Check(bool value, string description)
    {
        if (!value) throw new Exception(description);
        Console.WriteLine("OK: " + description);
    }
    public static void Main()
    {
        foreach (var m in new[] { ElementaryMethod.Exp, ElementaryMethod.Sin })
        {
            foreach (double x in new[] { -0.5, 0.0, 0.5 })
            {
                double eps = m == ElementaryMethod.Exp ? 2e-7 : 6e-9;
                var r = Elementary.Calculate(m, x, 1, eps, 100);
                Check(r.Error <= 2e-6, m + " (" + x + ") approximation");
                Check(r.Rows.Count > 0 && r.Rows.Count <= (m == ElementaryMethod.Exp ? 8 : 5), "bounded coefficient loop");
                Check(r.Converged == (r.Error <= eps), "honest tolerance status");
            }
        }
        foreach (var c in new[] { new[] {14.76, 3.8}, new[] {.142, .4} })
        {
            var r = Elementary.Calculate(ElementaryMethod.SquareRoot, c[0], c[1], 1e-8, 100);
            Check(r.Converged && r.Error <= 1e-8, "sqrt " + c[0]);
        }
        foreach (var c in new[] { new[] {17.32, .24}, new[] {.464, 1.5} })
        {
            var r = Elementary.Calculate(ElementaryMethod.InverseSquareRoot, c[0], c[1], 1e-8, 100);
            Check(r.Converged && r.Error <= 1e-8, "inverse sqrt " + c[0]);
        }
        try { Elementary.Calculate(ElementaryMethod.Exp, 2, 1, 1e-8, 100); }
        catch (ArgumentException) { Console.WriteLine("OK: domain check"); return; }
        throw new Exception("Domain check failed.");
    }
}
