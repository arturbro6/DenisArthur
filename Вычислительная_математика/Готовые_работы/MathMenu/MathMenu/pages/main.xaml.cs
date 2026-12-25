using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Data;
using System.Windows.Documents;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Navigation;
using System.Windows.Shapes;

namespace MathMenu.pages
{
    public partial class main : Page
    {
        public main()
        {
            InitializeComponent();
        }

        private void DigitInteg_Click(object sender, RoutedEventArgs e)
        {
            ElementaryPanel.Visibility = Visibility.Collapsed;
            OdePanel.Visibility = Visibility.Collapsed;
            NonlinearPanel.Visibility = Visibility.Collapsed;

            DigitPanel.Visibility = Visibility.Visible;
            DBLabel.Visibility = Visibility.Collapsed;
            MethodBox.Visibility = Visibility.Collapsed;
            MethodBox.Items.Clear();
            DigitBox.SelectedIndex = 0;
            HintLabel.Content = "выберите способ задания шага и метод вычисления";
        }

        private void DiffUrav_Click(object sender, RoutedEventArgs e)
        {
            ElementaryPanel.Visibility = Visibility.Collapsed;
            DigitPanel.Visibility = Visibility.Collapsed;
            NonlinearPanel.Visibility = Visibility.Collapsed;

            OdePanel.Visibility = Visibility.Visible;
            OdeLabel.Visibility = Visibility.Collapsed;
            OdeMethodBox.Visibility = Visibility.Collapsed;
            OdeMethodBox.SelectedIndex = 0;
            TypeBox.SelectedIndex = 0;
            HintLabel.Content = "выберите тип уравнения и метод вычисления";
        }

        private void NonlinUrav_Click(object sender, RoutedEventArgs e)
        {
            ElementaryPanel.Visibility = Visibility.Collapsed;
            DigitPanel.Visibility = Visibility.Collapsed;
            OdePanel.Visibility = Visibility.Collapsed;

            NonlinearPanel.Visibility = Visibility.Visible;
            NonlinearMethodBox.SelectedIndex = 0;
            HintLabel.Content = "выберите метод решения нелинейного уравнения";
        }

        private void ElementaryButton_Click(object sender, RoutedEventArgs e)
        {
            DigitPanel.Visibility = Visibility.Collapsed;
            OdePanel.Visibility = Visibility.Collapsed;
            NonlinearPanel.Visibility = Visibility.Collapsed;
            ElementaryPanel.Visibility = Visibility.Visible;
            ElementaryMethodBox.SelectedIndex = 0;
            HintLabel.Content = "выберите метод вычисления элементарной функции";
        }

        private void ElementaryMethodBox_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            if (ElementaryMethodBox.SelectedIndex <= 0) return;
            int method = ElementaryMethodBox.SelectedIndex - 1;
            ElementaryMethodBox.SelectedIndex = 0;
            NavigationService?.Navigate(new pages.ElementarySolve(method));
        }

        private void SlaeGauss_Click(object sender, RoutedEventArgs e)
        {
            NavigationService?.Navigate(new GaussLab.Wpf.Pages.MainPage());
        }

        private void DigitBox_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            DBLabel.Visibility = Visibility.Collapsed;
            MethodBox.Visibility = Visibility.Collapsed;
            MethodBox.Items.Clear();

            if (DigitBox.SelectedIndex <= 0)
            {
                return;
            }

            MethodBox.Items.Add(new ComboBoxItem { Content = "— не выбрано —" });

            if (DigitBox.SelectedIndex == 1)
            {
                MethodBox.Items.Add(new ComboBoxItem { Content = "метод левых прямоугольников" });
                MethodBox.Items.Add(new ComboBoxItem { Content = "метод правых прямоугольников" });
                MethodBox.Items.Add(new ComboBoxItem { Content = "метод трапеций" });
                MethodBox.Items.Add(new ComboBoxItem { Content = "метод Симпсона" });
            }
            else
            {
                MethodBox.Items.Add(new ComboBoxItem { Content = "метод Рунге (автошаг)" });
                MethodBox.Items.Add(new ComboBoxItem { Content = "адаптивный шаг" });
            }

            MethodBox.SelectedIndex = 0;
            DBLabel.Visibility = Visibility.Visible;
            MethodBox.Visibility = Visibility.Visible;
        }

        private void MethodBox_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            if (MethodBox.SelectedIndex <= 0 || DigitBox.SelectedIndex <= 0)
            {
                return;
            }

            int step = DigitBox.SelectedIndex - 1;
            int method = MethodBox.SelectedIndex - 1;

            DBLabel.Visibility = Visibility.Collapsed;
            MethodBox.Visibility = Visibility.Collapsed;
            MethodBox.SelectedIndex = 0;

            NavigationService.Navigate(new pages.DigitInter(step, method));
        }

        private void TypeBox_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            OdeLabel.Visibility = Visibility.Collapsed;
            OdeMethodBox.Visibility = Visibility.Collapsed;
            OdeMethodBox.SelectedIndex = 0;

            if (TypeBox.SelectedIndex <= 0)
            {
                return;
            }

            OdeLabel.Visibility = Visibility.Visible;
            OdeMethodBox.Visibility = Visibility.Visible;
        }

        private void OdeMethodBox_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            if (OdeMethodBox.SelectedIndex <= 0 || TypeBox.SelectedIndex <= 0)
            {
                return;
            }

            int type = TypeBox.SelectedIndex - 1;
            int method = OdeMethodBox.SelectedIndex - 1;

            OdeLabel.Visibility = Visibility.Collapsed;
            OdeMethodBox.Visibility = Visibility.Collapsed;
            OdeMethodBox.SelectedIndex = 0;

            NavigationService.Navigate(new pages.OdeSolve(type, method));
        }

        private void NonlinearMethodBox_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            if (NonlinearMethodBox.SelectedIndex <= 0)
            {
                return;
            }

            int method = NonlinearMethodBox.SelectedIndex - 1;
            NonlinearMethodBox.SelectedIndex = 0;

            NavigationService.Navigate(new pages.NonlinearSolve(method));
        }
    }
}
