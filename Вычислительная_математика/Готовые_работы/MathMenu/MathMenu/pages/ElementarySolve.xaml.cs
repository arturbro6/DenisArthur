using System;
using System.Data;
using System.Globalization;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using MathMenu.controls;
using MathMenu.core;

namespace MathMenu.pages
{
    public partial class ElementarySolve : Page
    {
        private bool _ready;
        private ElementaryMethod _method;

        public ElementarySolve() : this(0) { }

        public ElementarySolve(int method)
        {
            InitializeComponent();
            MethodBox.SelectedIndex = method;
            _ready = true;
            LoadMethod();
        }

        private void LoadMethod()
        {
            _ready = false;
            _method = (ElementaryMethod)MethodBox.SelectedIndex;
            bool polynomial = Elementary.IsPolynomial(_method);
            TitleLabel.Content = Elementary.Name(_method);
            YBox.Visibility = YLabel.Visibility = MaxBox.Visibility = MaxLabel.Visibility =
                polynomial ? Visibility.Collapsed : Visibility.Visible;
            ExampleBox.Items.Clear();
            if (_method == ElementaryMethod.Exp)
            {
                ExampleBox.Items.Add("x = 0,5");
                ExampleBox.Items.Add("x = 1");
                EpsBox.Text = "2E-7";
                FormulaLabel.Text = "C = Σ aₖxᵏ, k = 0…7; |x| ≤ 1.\nP = P·x; U = P·aₖ; C = C + U.";
            }
            else if (_method == ElementaryMethod.Sin)
            {
                ExampleBox.Items.Add("x = 0,5");
                ExampleBox.Items.Add("x = π/2");
                EpsBox.Text = "6E-9";
                FormulaLabel.Text = "C = Σ a₂ₖ₊₁x²ᵏ⁺¹, k = 0…4; |x| ≤ π/2.\nP = P·x²; U = P·a₂ₖ₊₁; C = C + U.";
            }
            else if (_method == ElementaryMethod.SquareRoot)
            {
                ExampleBox.Items.Add("x = 14,76; y₀ = 3,8");
                ExampleBox.Items.Add("x = 0,142; y₀ = 0,4");
                EpsBox.Text = "1E-8";
                FormulaLabel.Text = "yᵢ₊₁ = (yᵢ + x/yᵢ)/2\nОстанов: |yᵢ₊₁ − yᵢ| ≤ ε.";
            }
            else
            {
                ExampleBox.Items.Add("x = 17,32; y₀ = 0,24");
                ExampleBox.Items.Add("x = 0,464; y₀ = 1,5");
                EpsBox.Text = "1E-8";
                FormulaLabel.Text = "yᵢ₊₁ = (yᵢ/2)·(3 − xyᵢ²)\nОстанов: |yᵢ₊₁ − yᵢ| ≤ ε.";
            }
            ExampleBox.SelectedIndex = 0;
            SetExample();
            _ready = true;
            Calculate();
        }

        private void SetExample()
        {
            int n = ExampleBox.SelectedIndex;
            if (_method == ElementaryMethod.Exp) XBox.Text = n == 1 ? "1" : "0,5";
            else if (_method == ElementaryMethod.Sin) XBox.Text = n == 1 ? (Math.PI / 2).ToString("R", CultureInfo.InvariantCulture) : "0,5";
            else if (_method == ElementaryMethod.SquareRoot)
            {
                XBox.Text = n == 1 ? "0,142" : "14,76";
                YBox.Text = n == 1 ? "0,4" : "3,8";
            }
            else
            {
                XBox.Text = n == 1 ? "0,464" : "17,32";
                YBox.Text = n == 1 ? "1,5" : "0,24";
            }
        }

        private static double Read(string text)
        {
            double value;
            if (!double.TryParse(text.Trim().Replace(',', '.'), NumberStyles.Float,
                CultureInfo.InvariantCulture, out value))
                throw new ArgumentException("Введите число (например, 0,5).");
            return value;
        }

        private static string Num(double value)
        {
            return value.ToString("G12", CultureInfo.InvariantCulture);
        }

        private void Calculate()
        {
            try
            {
                bool polynomial = Elementary.IsPolynomial(_method);
                int max = 100;
                if (!polynomial && !int.TryParse(MaxBox.Text, out max))
                    throw new ArgumentException("Введите целое число итераций.");
                var result = Elementary.Calculate(_method, Read(XBox.Text),
                    polynomial ? 1 : Read(YBox.Text), Read(EpsBox.Text), max);
                var table = new DataTable();
                if (polynomial)
                {
                    foreach (string column in new[] { "k", "степень", "a", "P", "U", "C", "|U|" })
                        table.Columns.Add(column);
                    foreach (var r in result.Rows)
                        table.Rows.Add(r.K, r.Power, Num(r.Coefficient), Num(r.P), Num(r.U), Num(r.C), Num(r.Difference));
                }
                else
                {
                    foreach (string column in new[] { "i", "yᵢ", "|yᵢ − yᵢ₋₁|" }) table.Columns.Add(column);
                    foreach (var r in result.Rows)
                        table.Rows.Add(r.K, Num(r.C), r.K == 0 ? "—" : Num(r.Difference));
                }
                GridBinder.Bind(ResultsGrid, table);
                ResultLabel.Content = "y = " + Num(result.Value);
                InfoLabel.Text = "Контрольное значение: " + Num(result.Reference) +
                    "    Абсолютная погрешность: " + Num(result.Error) +
                    "    Число " + (polynomial ? "членов: " : "итераций: ") +
                    (polynomial ? result.Rows.Count : result.Rows.Count - 1);
                StatusLabel.Text = result.Message;
            }
            catch (Exception ex)
            {
                ResultsGrid.ItemsSource = null;
                ResultLabel.Content = "y = —";
                InfoLabel.Text = "";
                StatusLabel.Text = ex.Message;
            }
        }

        private void MethodBox_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            if (_ready && MethodBox.SelectedIndex >= 0) LoadMethod();
        }
        private void ExampleBox_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            if (_ready && ExampleBox.SelectedIndex >= 0) { SetExample(); Calculate(); }
        }
        private void CalcButt_Click(object sender, RoutedEventArgs e) { Calculate(); }
        private void Inputs_KeyDown(object sender, KeyEventArgs e)
        { if (e.Key == Key.Enter) Calculate(); }
        private void BackButt_Click(object sender, RoutedEventArgs e)
        {
            if (NavigationService != null && NavigationService.CanGoBack) NavigationService.GoBack();
            else NavigationService?.Navigate(new main());
        }
    }
}
