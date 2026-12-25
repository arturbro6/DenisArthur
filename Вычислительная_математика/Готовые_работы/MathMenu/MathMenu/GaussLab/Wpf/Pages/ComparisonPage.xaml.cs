#nullable enable
using System;
using System.IO;
using System.Text;
using System.Windows;
using System.Windows.Controls;
using GaussLab.Core.Analysis;
using GaussLab.Core.Samples;
using Microsoft.Win32;

namespace GaussLab.Wpf.Pages;

public partial class ComparisonPage : Page
{
    public ComparisonPage()
    {
        InitializeComponent();
    }

    private void OnRun(object sender, RoutedEventArgs e)
    {
        ErrorText.Text = string.Empty;

        try
        {
            ComparisonReport report = ComparisonRunner.Build(
                ControlExample.CreateMatrix(),
                ControlExample.CreateVector(),
                new[] { 0.1, 0.001, 0.01 },
                ControlExample.CreateSolution());

            OutputText.Text = report.Text.TrimEnd();
            PlaceholderText.Visibility = Visibility.Collapsed;
            OutputScroll.ScrollToHome();
        }
        catch (Exception ex)
        {
            ErrorText.Text = "Не удалось выполнить сравнение: " + ex.Message;
        }
    }

    private void OnSave(object sender, RoutedEventArgs e)
    {
        if (string.IsNullOrWhiteSpace(OutputText.Text))
        {
            ErrorText.Text = "Нет результатов для сохранения.";
            return;
        }

        var dialog = new SaveFileDialog
        {
            Title = "Сохранить отчёт сравнения",
            Filter = "Текстовый файл (*.txt)|*.txt|Все файлы (*.*)|*.*",
            DefaultExt = ".txt",
            AddExtension = true,
            FileName = "Отчёт_Тема7_сравнение.txt"
        };

        if (dialog.ShowDialog() != true) return;

        try
        {
            File.WriteAllText(dialog.FileName, OutputText.Text, new UTF8Encoding(true));
        }
        catch (Exception ex)
        {
            ErrorText.Text = "Не удалось сохранить файл: " + ex.Message;
        }
    }
}
