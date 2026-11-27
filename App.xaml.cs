using System;
using System.Text;
using System.Windows;

namespace Komiksownik
{
    public partial class App : Application
    {
        protected override void OnStartup(StartupEventArgs e)
        {
            DispatcherUnhandledException += (s, args) =>
            {
                var sb = new StringBuilder();
                Exception? ex = args.Exception;
                while (ex != null)
                {
                    sb.AppendLine(ex.Message);
                    ex = ex.InnerException;
                }
                MessageBox.Show(
                    $"Wystąpił błąd aplikacji:\n{sb}",
                    "KOMIKSOWNIK v2.0.0",
                    MessageBoxButton.OK,
                    MessageBoxImage.Error);
                args.Handled = true;
            };
            base.OnStartup(e);
        }
    }
}
