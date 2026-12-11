using System;
using Autodesk.Revit.DB;
using Autodesk.Revit.UI;
using Passkey_Protector.Infrastructure;
using Passkey_Protector.Services;

namespace Passkey_Protector
{
    /// <summary>
    /// Revit ExternalApplication entry point.
    ///
    /// On startup:
    ///   1. Registers the PIN-protection failure definition.
    ///   2. Subscribes the FailureProcessor so the PIN dialog fires even
    ///      when the WPF window is closed.
    ///   3. Intercepts the native Revit Unpin command.
    ///   4. Registers the Dynamic Model Updater (DMU) that blocks edits.
    ///   5. Re-populates the in-memory registry when a document is opened.
    ///   6. Creates a dedicated "Passkey Protector" ribbon tab with button.
    /// </summary>
    [UsedImplicitly]
    public class Application : IExternalApplication
    {
        // Keep a reference so we can unregister on shutdown
        private ElementProtectionUpdater? _updater;

        // ── OnStartup ─────────────────────────────────────────────────────
        public Result OnStartup(UIControlledApplication app)
        {
            try
            {
                // 1. Register the custom failure definition
                ProtectionFailureId.Register();

                // 2. Wire failure processor (PIN dialog when edit is intercepted)
                app.ControlledApplication.FailuresProcessing +=
                    FailureProcessor.OnFailuresProcessing;

                // 3. Intercept native Unpin ribbon/keyboard command
                NativeUnpinInterceptor.Attach(app);

                // 4. Register the Dynamic Model Updater
                _updater = new ElementProtectionUpdater(app.ActiveAddInId);

                if (UpdaterRegistry.IsUpdaterRegistered(_updater.GetUpdaterId()))
                    UpdaterRegistry.UnregisterUpdater(_updater.GetUpdaterId());

                UpdaterRegistry.RegisterUpdater(_updater);

                // Trigger on ANY element change (move, modify, delete)
                var instanceFilter = new ElementIsElementTypeFilter(true);
                UpdaterRegistry.AddTrigger(
                    _updater.GetUpdaterId(),
                    instanceFilter,
                    Element.GetChangeTypeAny());

                try
                {
                    UpdaterRegistry.AddTrigger(
                        _updater.GetUpdaterId(),
                        instanceFilter,
                        Element.GetChangeTypeElementDeletion());
                }
                catch { /* deletion trigger not available on this version */ }

                // 5. Reload registry when a document is opened / created / synced
                app.ControlledApplication.DocumentOpened                  += OnDocumentOpened;
                app.ControlledApplication.DocumentCreated                 += OnDocumentCreated;
                app.ControlledApplication.DocumentSynchronizedWithCentral += OnDocumentSynced;

                // 6. Create the Passkey Protector ribbon tab + button
                CreateRibbon(app);

                return Result.Succeeded;
            }
            catch (Exception ex)
            {
                Autodesk.Revit.UI.TaskDialog.Show("Passkey Protector – Startup Error", ex.ToString());
                return Result.Failed;
            }
        }

        // ── OnShutdown ────────────────────────────────────────────────────
        public Result OnShutdown(UIControlledApplication app)
        {
            try
            {
                app.ControlledApplication.FailuresProcessing -=
                    FailureProcessor.OnFailuresProcessing;
                app.ControlledApplication.DocumentOpened                  -= OnDocumentOpened;
                app.ControlledApplication.DocumentCreated                 -= OnDocumentCreated;
                app.ControlledApplication.DocumentSynchronizedWithCentral -= OnDocumentSynced;

                if (_updater != null &&
                    UpdaterRegistry.IsUpdaterRegistered(_updater.GetUpdaterId()))
                {
                    UpdaterRegistry.UnregisterUpdater(_updater.GetUpdaterId());
                }
            }
            catch { }

            return Result.Succeeded;
        }

        // ── Document Events ───────────────────────────────────────────────

        private static void OnDocumentOpened(
            object? sender,
            Autodesk.Revit.DB.Events.DocumentOpenedEventArgs e)
            => RebuildRegistry(e.Document);

        private static void OnDocumentCreated(
            object? sender,
            Autodesk.Revit.DB.Events.DocumentCreatedEventArgs e)
            => RebuildRegistry(e.Document);

        private static void OnDocumentSynced(
            object? sender,
            Autodesk.Revit.DB.Events.DocumentSynchronizedWithCentralEventArgs e)
            => RebuildRegistry(e.Document);

        private static void RebuildRegistry(Document doc)
        {
            if (doc == null || !doc.IsValidObject) return;

            ElementProtectionRegistry.Clear();
            try
            {
                // 1. Read document model-level Extensible Storage metadata
                var modelRecord = ProtectionStorage.ReadModelProtection(doc);

                // 2. Scan document elements for element-level protection Extensible Storage
                foreach (Element elem in new FilteredElementCollector(doc)
                                             .WhereElementIsNotElementType())
                {
                    if (ProtectionStorage.IsProtected(elem))
                        ElementProtectionRegistry.Add(elem.Id.GetIdValue());
                }
            }
            catch { }
        }

        // ── Ribbon Creation ───────────────────────────────────────────────

        private static void CreateRibbon(UIControlledApplication app)
        {
            const string TabName   = "Passkey Protector";
            const string PanelName = "Pin & Protect";

            // Create custom tab
            try { app.CreateRibbonTab(TabName); }
            catch { }

            // Find or create panel
            RibbonPanel? panel = null;
            try
            {
                var panels = app.GetRibbonPanels(TabName);
                foreach (var p in panels)
                {
                    if (p.Name == PanelName)
                    {
                        panel = p;
                        break;
                    }
                }
            }
            catch { }

            if (panel == null)
            {
                try { panel = app.CreateRibbonPanel(TabName, PanelName); }
                catch { }
            }

            if (panel == null)
            {
                try { panel = app.CreateRibbonPanel(PanelName); }
                catch { return; }
            }

            // Avoid duplicate button addition
            try
            {
                foreach (var item in panel.GetItems())
                {
                    if (item.Name == "PasskeyProtector_Open") return;
                }
            }
            catch { }

            // Build the push-button
            string assembly = typeof(Application).Assembly.Location;
            string cmdClass = "Passkey_Protector.Commands.StartupCommand";

            var btnData = new PushButtonData(
                "PasskeyProtector_Open",
                "Lock\nSystem",
                assembly,
                cmdClass)
            {
                ToolTip     = "Open the Passkey Protector – Pin & Protect System",
                LongDescription =
                    "Select elements, assign a 4-digit PIN and protect them.\n" +
                    "Protected elements cannot be modified or unpinned without the correct passkey."
            };

            // Try loading icons from file path or WPF resource
            try
            {
                string dir = System.IO.Path.GetDirectoryName(assembly) ?? "";
                string icon16 = System.IO.Path.Combine(dir, "Resources", "Icons", "RibbonIcon16.png");
                string icon32 = System.IO.Path.Combine(dir, "Resources", "Icons", "RibbonIcon32.png");

                if (System.IO.File.Exists(icon16))
                    btnData.Image = new System.Windows.Media.Imaging.BitmapImage(new Uri(icon16));
                if (System.IO.File.Exists(icon32))
                    btnData.LargeImage = new System.Windows.Media.Imaging.BitmapImage(new Uri(icon32));
            }
            catch { }

            try
            {
                panel.AddItem(btnData);
            }
            catch { }
        }
    }
}