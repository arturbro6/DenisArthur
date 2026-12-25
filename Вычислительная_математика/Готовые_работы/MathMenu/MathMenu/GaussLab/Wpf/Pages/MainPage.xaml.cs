#nullable enable
using System.Windows;
using System.Windows.Controls;
using GaussLab.Core.Samples;

namespace GaussLab.Wpf.Pages;

public partial class MainPage : Page
{
    public MainPage()
    {
        InitializeComponent();
        ControlMatrix.Text = ControlExample.AugmentedText();
    }

    private void OpenGauss(object sender, RoutedEventArgs e) => Navigate(new GaussPage());

    private void OpenOptimal(object sender, RoutedEventArgs e) => Navigate(new OptimalPage());

    private void OpenJordan(object sender, RoutedEventArgs e) => Navigate(new JordanPage());

    private void OpenPivot(object sender, RoutedEventArgs e) => Navigate(new PivotPage());

    private void OpenComparison(object sender, RoutedEventArgs e) => Navigate(new ComparisonPage());

    private void OnBackToMenu(object sender, RoutedEventArgs e)
    {
        if (NavigationService is { CanGoBack: true })
            NavigationService.GoBack();
        else
            NavigationService?.Navigate(new MathMenu.pages.main());
    }

    private void Navigate(Page page)
    {
        NavigationService?.Navigate(page);
    }
}
