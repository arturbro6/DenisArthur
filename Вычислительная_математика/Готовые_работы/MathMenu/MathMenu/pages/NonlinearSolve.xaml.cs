using System;
using System.Collections.Generic;
using System.Data;
using System.Globalization;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Navigation;
using MathMenu.controls;
using MathMenu.core;

namespace MathMenu.pages
{
    public partial class NonlinearSolve : Page
    {
        private NonlinMethod _method = NonlinMethod.Newton;
        private int _eq = 0;
        private bool _ready = false;
        private bool _filling = false;
        private PlotCanvas _plot;

        private List<IsolationInterval> _intervals;
        private List<NonlinRow> _plotRows = new List<NonlinRow>();
        private List<double> _plotRoots = new List<double>();

        public NonlinearSolve()
        {
            InitializeComponent();
            _plot = new PlotCanvas(PlotImage);
            Init();
        }

        public NonlinearSolve(int method)
        {
            InitializeComponent();
            _plot = new PlotCanvas(PlotImage);
            _method = (NonlinMethod)method;
            Init();
        }

        private void Init()
        {
            _eq = 0;
            _ready = false;
            EquationBox.SelectedIndex = _eq;
            MethodBox.SelectedIndex = (int)_method;
            StartBox.SelectedIndex = 2;
            LoadDefaults();
            _ready = true;
            UpdateControls();
            Calculate();
        }


        private void LoadDefaults()
        {
            double a;
            double b;
            Nonlinear.Defaults(_eq, out a, out b);

            ABox.Text = Num(a);
            BBox.Text = Num(b);
            EpsBox.Text = "1E-06";
            HBox.Text = Num(Nonlinear.DefH);
        }

        private void ClearSeparation()
        {
            _intervals = null;
            _filling = true;
            IsolationBox.Items.Clear();
            IsolationBox.SelectedIndex = -1;
            _filling = false;
            IsolationLabel.Visibility = Visibility.Collapsed;
            IsolationBox.Visibility = Visibility.Collapsed;
            SepGrid.ItemsSource = null;
            SepInfo.Text = "Модуль отделяет корни на отрезке [a; b] табулированием с шагом h: " +
                           "выбираются частичные отрезки, где f(a)·f(b) < 0 и функция монотонна.";
        }

        private void EquationBox_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            if (!_ready || EquationBox.SelectedIndex < 0)
            {
                return;
            }

            _eq = EquationBox.SelectedIndex;
            LoadDefaults();
            ClearSeparation();
            UpdateControls();
            Calculate();
        }

        private void MethodBox_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            if (!_ready || MethodBox.SelectedIndex < 0)
            {
                return;
            }

            _method = (NonlinMethod)MethodBox.SelectedIndex;
            UpdateControls();
            Calculate();
        }

        private void StartBox_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            if (!_ready || StartBox.SelectedIndex < 0)
            {
                return;
            }
            if (_method == NonlinMethod.Newton)
            {
                Calculate();
            }
        }

        private void UpdateControls()
        {
            L1.Content = Nonlinear.MethodName(_method);
            EquationText.Text = Nonlinear.EquationText(_eq);

            bool newton = (_method == NonlinMethod.Newton);
            StartLabel.Visibility = newton ? Visibility.Visible : Visibility.Collapsed;
            StartBox.Visibility = newton ? Visibility.Visible : Visibility.Collapsed;
        }

        private void ResetButt_Click(object sender, RoutedEventArgs e)
        {
            LoadDefaults();
            ClearSeparation();
            UpdateControls();
            Calculate();
        }


        private void SeparateButt_Click(object sender, RoutedEventArgs e)
        {
            SeparateRoots();
        }

        private void SeparateRoots()
        {
            double a;
            double b;
            double h;

            if (!TryParseDouble(ABox.Text, out a) || !TryParseDouble(BBox.Text, out b))
            {
                SepInfo.Text = "проверьте границы отрезка [a; b]";
                return;
            }
            if (b <= a)
            {
                SepInfo.Text = "верхняя граница должна быть больше нижней";
                return;
            }
            if (!TryParseDouble(HBox.Text, out h) || h <= 0)
            {
                SepInfo.Text = "шаг отделения h должен быть положительным";
                return;
            }

            try
            {
                _intervals = Nonlinear.Separate(_eq, a, b, h);
            }
            catch (Exception ex)
            {
                SepInfo.Text = ex.Message;
                return;
            }

            DataTable table = new DataTable();
            table.Columns.Add("№");
            table.Columns.Add("начало интервала");
            table.Columns.Add("конец интервала");
            table.Columns.Add("f(начало)");
            table.Columns.Add("f(конец)");
            table.Columns.Add("монотонна");

            for (int i = 0; i < _intervals.Count; i++)
            {
                IsolationInterval item = _intervals[i];
                table.Rows.Add(item.Index.ToString(CultureInfo.CurrentCulture),
                               Num(item.A),
                               Num(item.B),
                               E(item.FA),
                               E(item.FB),
                               item.Monotonic ? "да" : "нет");
            }
            GridBinder.Bind(SepGrid, table);

            SepInfo.Text = "шаг отделения h = " + Num(h) +
                           ",   найдено интервалов: " + _intervals.Count.ToString(CultureInfo.CurrentCulture) +
                           (_intervals.Count == 0
                               ? "   (корней на отрезке не найдено — уменьшите шаг)"
                               : "   (корень отделён: f(a)·f(b) < 0 и функция монотонна)");

            _filling = true;
            IsolationBox.Items.Clear();
            IsolationBox.Items.Add("— не выбрано —");
            for (int i = 0; i < _intervals.Count; i++)
            {
                IsolationBox.Items.Add("[" + Num(_intervals[i].A) + "; " + Num(_intervals[i].B) + "]");
            }
            _filling = false;

            IsolationLabel.Visibility = Visibility.Visible;
            IsolationBox.Visibility = Visibility.Visible;

            if (_intervals.Count > 0)
            {
                _filling = true;
                IsolationBox.SelectedIndex = 1;
                _filling = false;
                ABox.Text = Num(_intervals[0].A);
                BBox.Text = Num(_intervals[0].B);
                if (_ready)
                {
                    Calculate();
                }
            }
            else
            {
                _filling = true;
                IsolationBox.SelectedIndex = 0;
                _filling = false;
            }
        }

        private void IsolationBox_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            if (!_ready || _filling || _intervals == null)
            {
                return;
            }

            int index = IsolationBox.SelectedIndex;
            if (index <= 0 || index - 1 >= _intervals.Count)
            {
                return;
            }

            IsolationInterval item = _intervals[index - 1];
            ABox.Text = Num(item.A);
            BBox.Text = Num(item.B);
            Calculate();
        }


        private void CalcButt_Click(object sender, RoutedEventArgs e)
        {
            Calculate();
        }

        private void Inputs_KeyDown(object sender, System.Windows.Input.KeyEventArgs e)
        {
            if (e.Key == System.Windows.Input.Key.Enter)
            {
                Calculate();
                e.Handled = true;
            }
        }

        private void Calculate()
        {
            double a;
            double b;
            double eps;

            if (!TryParseDouble(ABox.Text, out a) || !TryParseDouble(BBox.Text, out b))
            {
                ShowError("проверьте границы отрезка [a; b]");
                return;
            }
            if (b <= a)
            {
                ShowError("верхняя граница должна быть больше нижней");
                return;
            }
            if (!TryParseDouble(EpsBox.Text, out eps) || eps <= 0)
            {
                ShowError("точность eps должна быть положительной");
                return;
            }

            try
            {
                if (_method == NonlinMethod.Newton)
                {
                    CalculateNewton(a, b, eps);
                }
                else if (_method == NonlinMethod.Bisection)
                {
                    CalculateBisection(a, b, eps);
                }
                else
                {
                    CalculateChords(a, b, eps);
                }
            }
            catch (Exception ex)
            {
                ShowError(ex.Message);
            }
        }

        private void CalculateNewton(double a, double b, double eps)
        {
            int start = StartBox.SelectedIndex;
            if (start < 0)
            {
                start = 2;
            }

            NonlinResult fromA = null;
            NonlinResult fromB = null;
            if (start == 0 || start == 2)
            {
                fromA = Nonlinear.Newton(_eq, a, eps, 100);
                for (int i = 0; i < fromA.Rows.Count; i++)
                {
                    fromA.Rows[i].Start = 0;
                }
            }
            if (start == 1 || start == 2)
            {
                fromB = Nonlinear.Newton(_eq, b, eps, 100);
                for (int i = 0; i < fromB.Rows.Count; i++)
                {
                    fromB.Rows[i].Start = 1;
                }
            }

            DataTable table = new DataTable();
            table.Columns.Add("начальная точка");
            table.Columns.Add("итерация");
            table.Columns.Add("x");
            table.Columns.Add("f(x)");
            table.Columns.Add("|Δx|");

            _plotRows = new List<NonlinRow>();
            _plotRoots = new List<double>();

            if (fromA != null)
            {
                AddNewtonRows(table, fromA, "x₀ = a", a);
                _plotRows.AddRange(fromA.Rows);
                AddRoot(fromA.Root);
            }
            if (fromB != null)
            {
                AddNewtonRows(table, fromB, "x₀ = b", b);
                _plotRows.AddRange(fromB.Rows);
                AddRoot(fromB.Root);
            }

            GridBinder.Bind(MainGrid, table);

            string info = "";
            if (fromA != null)
            {
                info += "x₀ = a = " + Num(a) + ":   корень x ≈ " + F(fromA.Root) +
                        ",   итераций: " + fromA.Iterations.ToString(CultureInfo.CurrentCulture);
                if (!fromA.Converged)
                {
                    info += "   (" + fromA.Message + ")";
                }
            }
            if (fromB != null)
            {
                if (info.Length > 0)
                {
                    info += "\n";
                }
                info += "x₀ = b = " + Num(b) + ":   корень x ≈ " + F(fromB.Root) +
                        ",   итераций: " + fromB.Iterations.ToString(CultureInfo.CurrentCulture);
                if (!fromB.Converged)
                {
                    info += "   (" + fromB.Message + ")";
                }
            }

            double conditionA = Nonlinear.Func(_eq, a) * Nonlinear.Deriv2(_eq, a);
            double conditionB = Nonlinear.Func(_eq, b) * Nonlinear.Deriv2(_eq, b);
            info += "\nдостаточное условие сходимости f(x₀)·f″(x₀) > 0:   при x₀ = a — " +
                    (conditionA > 0 ? "выполняется" : "не выполняется") +
                    ",   при x₀ = b — " +
                    (conditionB > 0 ? "выполняется" : "не выполняется") +
                    "   (если не выполняется, метод может сходиться за большее число итераций)";
            InfoLabel.Text = info;

            if (start == 2)
            {
                ResultLabel.Content = "x ≈ " + F(fromA.Root) + "   (x₀ = a),   " +
                                      F(fromB.Root) + "   (x₀ = b)";
            }
            else if (fromA != null)
            {
                ResultLabel.Content = "x ≈ " + F(fromA.Root);
            }
            else
            {
                ResultLabel.Content = "x ≈ " + F(fromB.Root);
            }

            DrawPlot(a, b);
        }

        private void AddNewtonRows(DataTable table, NonlinResult result, string startName, double startX)
        {
            table.Rows.Add(startName, "0", F(startX), E(Nonlinear.Func(_eq, startX)), "—");
            for (int i = 0; i < result.Rows.Count; i++)
            {
                NonlinRow row = result.Rows[i];
                table.Rows.Add(startName,
                               row.Iteration.ToString(CultureInfo.CurrentCulture),
                               F(row.X),
                               E(row.F),
                               E(row.Delta));
            }
        }

        private void CalculateBisection(double a, double b, double eps)
        {
            NonlinResult result = Nonlinear.Bisection(_eq, a, b, eps, 200);

            DataTable table = new DataTable();
            table.Columns.Add("итерация");
            table.Columns.Add("a");
            table.Columns.Add("b");
            table.Columns.Add("x = (a + b) / 2");
            table.Columns.Add("f(x)");
            table.Columns.Add("b − a");

            for (int i = 0; i < result.Rows.Count; i++)
            {
                NonlinRow row = result.Rows[i];
                table.Rows.Add(row.Iteration.ToString(CultureInfo.CurrentCulture),
                               F(row.A),
                               F(row.B),
                               F(row.X),
                               E(row.F),
                               E(row.Delta));
            }

            GridBinder.Bind(MainGrid, table);

            _plotRows = result.Rows;
            _plotRoots = new List<double>();
            AddRoot(result.Root);

            ResultLabel.Content = "x ≈ " + F(result.Root);

            string info = "метод дихотомии:   отрезок [" + Num(a) + "; " + Num(b) + "]" +
                          ",   eps = " + E(eps) +
                          ",   итераций: " + result.Iterations.ToString(CultureInfo.CurrentCulture) +
                          "\nдлина последнего отрезка: " +
                          (result.Rows.Count > 0 ? E(result.Rows[result.Rows.Count - 1].Delta) : "—") +
                          ",   f(x) = " + E(Nonlinear.Func(_eq, result.Root));
            if (!result.Converged)
            {
                info += "\n" + result.Message;
            }
            InfoLabel.Text = info;

            DrawPlot(a, b);
        }

        private void CalculateChords(double a, double b, double eps)
        {
            NonlinResult result = Nonlinear.Chords(_eq, a, b, eps, 1000);

            DataTable table = new DataTable();
            table.Columns.Add("итерация");
            table.Columns.Add("неподвижный конец");
            table.Columns.Add("x (предыдущее)");
            table.Columns.Add("x (новое)");
            table.Columns.Add("f(x)");
            table.Columns.Add("|Δx|");

            for (int i = 0; i < result.Rows.Count; i++)
            {
                NonlinRow row = result.Rows[i];
                table.Rows.Add(row.Iteration.ToString(CultureInfo.CurrentCulture),
                               F(row.A),
                               F(row.B),
                               F(row.X),
                               E(row.F),
                               E(row.Delta));
            }

            GridBinder.Bind(MainGrid, table);

            _plotRows = result.Rows;
            _plotRoots = new List<double>();
            AddRoot(result.Root);

            ResultLabel.Content = "x ≈ " + F(result.Root);

            string info = "метод хорд:   отрезок [" + Num(a) + "; " + Num(b) + "]" +
                          ",   eps = " + E(eps) +
                          ",   итераций: " + result.Iterations.ToString(CultureInfo.CurrentCulture) +
                          ",   неподвижный конец: " + F(result.FixedPoint) +
                          ",   начальное x: " + F(result.X0) +
                          "\nf(x) = " + E(Nonlinear.Func(_eq, result.Root));
            if (!result.Converged)
            {
                info += "\n" + result.Message;
            }
            InfoLabel.Text = info;

            DrawPlot(a, b);
        }


        private void AddRoot(double root)
        {
            if (!double.IsNaN(root) && !double.IsInfinity(root))
            {
                _plotRoots.Add(root);
            }
        }

        private void DrawPlot(double a, double b)
        {
            double xMin = a;
            double xMax = b;
            for (int i = 0; i < _plotRows.Count; i++)
            {
                double x = _plotRows[i].X;
                if (!double.IsNaN(x) && !double.IsInfinity(x))
                {
                    if (x < xMin) xMin = x;
                    if (x > xMax) xMax = x;
                }
            }
            for (int i = 0; i < _plotRoots.Count; i++)
            {
                double x = _plotRoots[i];
                if (x < xMin) xMin = x;
                if (x > xMax) xMax = x;
            }

            double span = xMax - xMin;
            if (span < 1e-12)
            {
                span = 1;
            }
            xMin -= span * 0.15;
            xMax += span * 0.15;

            ScottPlot.Plot plt = PlotHelper.Create(Nonlinear.EquationShort(_eq), "x", "f(x)");

            int count = 500;
            double[] xs = new double[count + 1];
            double[] ys = new double[count + 1];
            for (int i = 0; i <= count; i++)
            {
                double x = xMin + (xMax - xMin) * i / count;
                xs[i] = x;
                ys[i] = Nonlinear.Func(_eq, x);
            }
            ScottPlot.Plottables.Scatter curve = plt.Add.Scatter(xs, ys);
            PlotHelper.AsLine(curve, PlotHelper.CurveColor, 2);
            curve.LegendText = "f(x)";

            ScottPlot.Plottables.Scatter axis = plt.Add.Scatter(
                new double[] { xMin, xMax }, new double[] { 0, 0 });
            PlotHelper.AsLine(axis, ScottPlot.Color.FromHex("#909090"), 1);
            axis.LegendText = "y = 0";

            AddIterationPoints(plt, 0, PlotHelper.EulerColor, "итерации от a");
            AddIterationPoints(plt, 1, PlotHelper.RungeColor, "итерации от b");
            AddIterationPoints(plt, -1, PlotHelper.RungeColor, "итерации метода");

            for (int i = 0; i < _plotRoots.Count; i++)
            {
                ScottPlot.Plottables.Scatter root = plt.Add.ScatterPoints(
                    new double[] { _plotRoots[i] }, new double[] { 0 });
                PlotHelper.AsPoints(root, PlotHelper.ExactColor, 0, 9);
                root.LegendText = (i == 0) ? "корень" : string.Empty;
            }

            plt.Axes.AutoScale();
            plt.Axes.Margins(0.05, 0.12);
            _plot.Show(plt);
        }

        private void AddIterationPoints(ScottPlot.Plot plt, int start, ScottPlot.Color color, string legend)
        {
            List<double> xs = new List<double>();
            List<double> ys = new List<double>();
            for (int i = 0; i < _plotRows.Count; i++)
            {
                if (_plotRows[i].Start == start)
                {
                    xs.Add(_plotRows[i].X);
                    ys.Add(_plotRows[i].F);
                }
            }
            if (xs.Count == 0)
            {
                return;
            }

            ScottPlot.Plottables.Scatter points = plt.Add.ScatterPoints(xs.ToArray(), ys.ToArray());
            PlotHelper.AsPoints(points, color, 0, 6);
            points.LegendText = legend;
        }


        private void ShowError(string message)
        {
            MainGrid.ItemsSource = null;
            ResultLabel.Content = "x = —";
            InfoLabel.Text = message;
            _plot.Clear();
        }

        private static string F(double v)
        {
            return v.ToString("F6", CultureInfo.CurrentCulture);
        }

        private static string E(double v)
        {
            return v.ToString("0.00E+0", CultureInfo.CurrentCulture);
        }

        private static string Num(double v)
        {
            return v.ToString("0.0####", CultureInfo.CurrentCulture);
        }

        private static bool TryParseDouble(string s, out double v)
        {
            v = 0;
            if (string.IsNullOrWhiteSpace(s))
            {
                return false;
            }
            s = s.Trim().Replace(',', '.');
            return double.TryParse(s, NumberStyles.Float, CultureInfo.InvariantCulture, out v);
        }

        private void BackButt_Click(object sender, RoutedEventArgs e)
        {
            NavigationService.GoBack();
        }

        private void PlotArea_SizeChanged(object sender, SizeChangedEventArgs e)
        {
            if (_plot != null)
            {
                _plot.Resize();
            }
        }
    }
}
