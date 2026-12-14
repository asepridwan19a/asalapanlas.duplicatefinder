using System.Globalization;
using System.Windows;
using System.Windows.Markup;
using Asalapanlas.DuplicateFinder.Application.Interfaces;
using Asalapanlas.DuplicateFinder.Infrastructure.Services;
using Asalapanlas.DuplicateFinder.Wpf.Services;
using Asalapanlas.DuplicateFinder.Wpf.ViewModels;
using Asalapanlas.DuplicateFinder.Wpf.Views;

namespace Asalapanlas.DuplicateFinder.Wpf;

// Composition root, wired manually the same way as the Console app.
public partial class App : System.Windows.Application
{
    private ThemeService? _theme;

    protected override void OnStartup(StartupEventArgs e)
    {
        base.OnStartup(e);

        // XAML StringFormat uses the element's Language (en-US by default). Set it to the system culture so
        // numbers in XAML use the same separators as the numbers built in code.
        FrameworkElement.LanguageProperty.OverrideMetadata(
            typeof(FrameworkElement),
            new FrameworkPropertyMetadata(XmlLanguage.GetLanguage(CultureInfo.CurrentCulture.IetfLanguageTag)));

        DispatcherUnhandledException += (_, args) =>
        {
            MessageBox.Show($"Unexpected error: {args.Exception.Message}", "DuplicateFinder", MessageBoxButton.OK, MessageBoxImage.Error);
            args.Handled = true;
        };

        IDuplicateFinderService finder = new DuplicateFinderService(
            new FileScannerService(),
            new FileHashService(),
            new DuplicateDetectionService());

        _theme = new ThemeService();
        _theme.Initialize();

        var viewModel = new MainViewModel(finder, new JsonReportService(), new FileDialogService(), _theme);

        var window = new MainWindow { DataContext = viewModel };
        MainWindow = window;
        window.Show();
    }

    protected override void OnExit(ExitEventArgs e)
    {
        _theme?.Dispose();
        base.OnExit(e);
    }
}
