using System;
using System.Collections.Generic;
using System.Linq;
using Autodesk.Revit.DB;
using Autodesk.Revit.UI;
using Autodesk.Revit.UI.Events;
using Passkey_Protector.Infrastructure;
using Passkey_Protector.UI;

namespace Passkey_Protector.Services
{
    /// <summary>
    /// Intercepts Revit's native Unpin command (keyboard shortcut UP, ribbon button).
    /// If any selected element is PIN-protected, a PIN dialog appears first.
    /// Correct PIN → tokens issued → unpin + remove protection in one transaction.
    /// Wrong/cancel → abort, all elements stay protected.
    /// </summary>
    public static class NativeUnpinInterceptor
    {
        public static void Attach(UIControlledApplication app)
        {
            try
            {
                var cmdId = RevitCommandId.LookupPostableCommandId(PostableCommand.Unpin);
                if (cmdId == null) return;
                var binding = app.CreateAddInCommandBinding(cmdId);
                binding.Executed += OnUnpin;
            }
            catch { /* binding already exists or not supported */ }
        }

        private static void OnUnpin(object? sender, ExecutedEventArgs e)
        {
            if (sender is not UIApplication uiapp) return;

            UIDocument uidoc = uiapp.ActiveUIDocument;
            Document   doc   = uidoc.Document;
            var selected     = uidoc.Selection.GetElementIds().ToList();
            if (!selected.Any()) return;

            // Split into protected vs plain
            var protectedElements = new List<(ElementId id, ProtectionRecord rec)>();
            var plainElements     = new List<ElementId>();

            foreach (var id in selected)
            {
                var el = doc.GetElement(id);
                if (el == null) continue;
                var rec = ProtectionStorage.Read(el);
                if (rec != null)
                    protectedElements.Add((id, rec));
                else
                    plainElements.Add(id);
            }

            // PIN challenge for protected batch
            if (protectedElements.Any())
            {
                var first = protectedElements[0].rec;
                string entered = PinPromptDialog.Show(
                    $"🔒  You are about to unpin {protectedElements.Count} protected element(s).",
                    first.ProtectedBy, first.BimId);

                if (entered == "FORGOT_PIN")
                {
                    RevitEventBroker.Instance.Enqueue(uiapp =>
                    {
                        MainWindow.OpenOrFocus(uiapp, "MasterKey");
                    });
                    return;
                }

                bool ok = !string.IsNullOrEmpty(entered)
                       && PinHasher.Verify(entered, first.PinHash, first.PinSalt);

                if (!ok) return;     // abort — leave everything protected

                // Issue tokens so DMU does not block our unpin transaction
                var protIds = protectedElements.Select(x => x.id.GetIdValue()).ToList();
                AuthorizationTokens.IssueAll(protIds, seconds: 30);
            }

            // Run the unpin transaction
            using var t = new Transaction(doc, "Passkey – Unpin & Remove Protection");
            t.Start();

            foreach (var (id, _) in protectedElements)
            {
                var el = doc.GetElement(id);
                if (el == null) continue;
                ProtectionStorage.Remove(el);
                if (el.Pinned) try { el.Pinned = false; } catch { }
            }

            foreach (var id in plainElements)
            {
                var el = doc.GetElement(id);
                if (el?.Pinned == true) try { el.Pinned = false; } catch { }
            }

            t.Commit();
        }
    }
}
