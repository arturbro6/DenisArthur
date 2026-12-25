#nullable enable
using System;
using System.IO;
using System.Text;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Threading;
using GaussLab.Core.Parsing;
using GaussLab.Core.Samples;
using GaussLab.Core.Solvers;
using Microsoft.Win32;

namespace GaussLab.Wpf.Controls;

/// <summary>
/// Универсальная панель: ввод системы, кнопки этапов и печать результатов.
/// Конкретный вариант метода задаётся свойством <see cref="Kind"/>.
/// </summary>
public partial class SolverPanel : UserControl
{
    private GaussSolverBase? _solver;
    private bool _forwardDone;

    public SolverPanel()
    {
        InitializeComponent();
        LoadControlExample();
    }

    public static readonly DependencyProperty KindProperty = DependencyProperty.Register(
        nameof(Kind), typeof(SolverKind), typeof(SolverPanel),
        new PropertyMetadata(SolverKind.ColumnElimination));

    public SolverKind Kind
    {
        get => (SolverKind)GetValue(KindProperty);
        set => SetValue(KindProperty, value);
    }

    private void LoadControlExample()
    {
        MatrixBox.Text = ControlExample.MatrixInputText();
        VectorBox.Text = ControlExample.VectorInputText();
        ResetState();
    }

    private void ResetState()
    {
        _solver = null;
        _forwardDone = false;
        BackwardButton.IsEnabled = false;
        ErrorText.Text = string.Empty;
        OutputText.Text = string.Empty;
        PlaceholderText.Visibility = Visibility.Visible;
    }

    private void OnInputChanged(object sender, TextChangedEventArgs e)
    {
        _solver = null;
        _forwardDone = false;
        if (BackwardButton is not null)
            BackwardButton.IsEnabled = false;
    }

    private void OnLoadExample(object sender, RoutedEventArgs e)
    {
        LoadControlExample();
    }

    private void OnClear(object sender, RoutedEventArgs e)
    {
        MatrixBox.Text = string.Empty;
        VectorBox.Text = string.Empty;
        ResetState();
        MatrixBox.Focus();
    }

    private bool TryCreateSolver(out GaussSolverBase solver)
    {
        solver = null!;
        ErrorText.Text = string.Empty;

        try
        {
            ParsedSystem system = MatrixParser.Parse(MatrixBox.Text, VectorBox.Text);
            var created = SolverCatalog.Create(Kind);
            created.Load(system.A, system.B);
            solver = created;
            return true;
        }
        catch (InputFormatException ex)
        {
            ShowError(ex.Message);
            MatrixBox.Focus();
            return false;
        }
        catch (Exception ex)
        {
            ShowError("Не удалось подготовить систему: " + ex.Message);
            return false;
        }
    }

    private void OnForward(object sender, RoutedEventArgs e)
    {
        if (!TryCreateSolver(out GaussSolverBase solver)) return;

        try
        {
            StageResult result = solver.Forward(DetailedCheck.IsChecked == true);
            _solver = solver;
            _forwardDone = true;
            BackwardButton.IsEnabled = true;
            ShowOutput(result.Log);
        }
        catch (Exception ex)
        {
            ShowError(ex.Message);
        }
    }

    private void OnBackward(object sender, RoutedEventArgs e)
    {
        if (_solver is null || !_forwardDone)
        {
            ShowError("Сначала выполните прямой ход.");
            return;
        }

        try
        {
            StageResult result = _solver.Backward();
            AppendOutput(result.Log);
        }
        catch (Exception ex)
        {
            ShowError(ex.Message);
        }
    }

    private void OnSolveAll(object sender, RoutedEventArgs e)
    {
        if (!TryCreateSolver(out GaussSolverBase solver)) return;

        StageResult forward;
        try
        {
            forward = solver.Forward(DetailedCheck.IsChecked == true);
        }
        catch (Exception ex)
        {
            ShowError(ex.Message);
            return;
        }

        _solver = solver;
        _forwardDone = true;
        BackwardButton.IsEnabled = true;

        try
        {
            StageResult backward = solver.Backward();
            ShowOutput(forward.Log + Environment.NewLine + backward.Log);
        }
        catch (Exception ex)
        {
            ShowOutput(forward.Log + Environment.NewLine + "ОШИБКА ОБРАТНОГО ХОДА" +
                       Environment.NewLine + ex.Message);
            ShowError(ex.Message);
        }
    }

    private void OnSave(object sender, RoutedEventArgs e)
    {
        if (string.IsNullOrWhiteSpace(OutputText.Text))
        {
            ShowError("Нет результатов для сохранения.");
            return;
        }

        var dialog = new SaveFileDialog
        {
            Title = "Сохранить протокол вычислений",
            Filter = "Текстовый файл (*.txt)|*.txt|Все файлы (*.*)|*.*",
            DefaultExt = ".txt",
            AddExtension = true,
            FileName = "Протокол_" + SolverCatalog.ShortName(Kind).Replace(' ', '_') + ".txt"
        };

        if (dialog.ShowDialog() != true) return;

        try
        {
            File.WriteAllText(dialog.FileName, OutputText.Text, new UTF8Encoding(true));
        }
        catch (Exception ex)
        {
            ShowError("Не удалось сохранить файл: " + ex.Message);
        }
    }

    private void OnZoomOut(object sender, RoutedEventArgs e)
    {
        OutputText.FontSize = Math.Max(10, OutputText.FontSize - 1);
    }

    private void OnZoomIn(object sender, RoutedEventArgs e)
    {
        OutputText.FontSize = Math.Min(24, OutputText.FontSize + 1);
    }

    private void ShowOutput(string text)
    {
        ErrorText.Text = string.Empty;
        PlaceholderText.Visibility = Visibility.Collapsed;
        OutputText.Text = text.TrimEnd();
        ScrollToEnd();
    }

    private void AppendOutput(string text)
    {
        ErrorText.Text = string.Empty;
        PlaceholderText.Visibility = Visibility.Collapsed;

        string existing = OutputText.Text.TrimEnd();
        OutputText.Text = existing.Length == 0
            ? text.TrimEnd()
            : existing + Environment.NewLine + Environment.NewLine + text.TrimEnd();

        ScrollToEnd();
    }

    private void ScrollToEnd()
    {
        Dispatcher.BeginInvoke(DispatcherPriority.Background,
            new Action(() => OutputScroll.ScrollToEnd()));
    }

    private void ShowError(string message)
    {
        ErrorText.Text = message;
    }
}
