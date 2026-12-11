using Autodesk.Revit.Attributes;
using Autodesk.Revit.DB;
using Autodesk.Revit.UI;
using Passkey_Protector.Infrastructure;
using Passkey_Protector.UI;

namespace Passkey_Protector.Commands
{
    /// <summary>
    /// External command — opens the Passkey Protector WPF window.
    /// Initialises the RevitEventBroker on first run.
    /// </summary>
    [UsedImplicitly]
    [Transaction(TransactionMode.Manual)]
    public class StartupCommand : IExternalCommand
    {
        private static MainWindow? _window;

        public Result Execute(ExternalCommandData commandData, ref string message, ElementSet elements)
        {
            // Ensure the event broker is live before any WPF code runs
            RevitEventBroker.Initialize();

            UIApplication uiapp = commandData.Application;

            // Reuse window if it is already open
            if (_window != null && _window.IsLoaded)
            {
                _window.Activate();
                return Result.Succeeded;
            }

            _window = new MainWindow(uiapp);

            // Parent WPF window to Revit's main window
            var helper  = new System.Windows.Interop.WindowInteropHelper(_window);
            helper.Owner = uiapp.MainWindowHandle;

            _window.Show();
            return Result.Succeeded;
        }
    }
}