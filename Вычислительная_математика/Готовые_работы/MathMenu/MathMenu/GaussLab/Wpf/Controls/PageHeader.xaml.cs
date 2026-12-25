#nullable enable
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using GaussLab.Wpf.Pages;

namespace GaussLab.Wpf.Controls;

public partial class PageHeader : UserControl
{
    public PageHeader()
    {
        InitializeComponent();
    }

    public static readonly DependencyProperty TitleProperty = DependencyProperty.Register(
        nameof(Title), typeof(string), typeof(PageHeader), new PropertyMetadata(string.Empty));

    public string Title
    {
        get => (string)GetValue(TitleProperty);
        set => SetValue(TitleProperty, value);
    }

    public static readonly DependencyProperty SubtitleProperty = DependencyProperty.Register(
        nameof(Subtitle), typeof(string), typeof(PageHeader), new PropertyMetadata(string.Empty));

    public string Subtitle
    {
        get => (string)GetValue(SubtitleProperty);
        set => SetValue(SubtitleProperty, value);
    }

    private void OnHome(object sender, RoutedEventArgs e)
    {
        Page? page = FindPage(this);
        if (page?.NavigationService is not { } navigation) return;

        if (navigation.CanGoBack)
            navigation.GoBack();
        else
            navigation.Navigate(new MainPage());
    }

    private static Page? FindPage(DependencyObject node)
    {
        while (node is not null)
        {
            if (node is Page page) return page;
            node = VisualTreeHelper.GetParent(node);
        }

        return null;
    }
}
