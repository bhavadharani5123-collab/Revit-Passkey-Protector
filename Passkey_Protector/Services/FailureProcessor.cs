using System.Collections.Generic;
using System.Linq;
using Autodesk.Revit.DB;
using Autodesk.Revit.DB.Events;
using Passkey_Protector.Infrastructure;
using Passkey_Protector.UI;

namespace Passkey_Protector.Services
{
    /// <summary>
    /// Handles ProtectionFailureId.EditAttempted failures posted by the DMU.
    ///
    /// Shows exactly ONE PIN dialog for the entire failing batch, issues tokens on
    /// success, and always rolls back the unauthorized transaction so the DMU can
    /// allow the re-attempted operation cleanly.
    /// </summary>
    public static class FailureProcessor
    {
        public static void OnFailuresProcessing(object? sender, FailuresProcessingEventArgs e)
        {
            var accessor = e.GetFailuresAccessor();
            var failures  = accessor.GetFailureMessages()
                               .Where(f => f.GetFailureDefinitionId() == ProtectionFailureId.EditAttempted)
                               .ToList();

            if (!failures.Any()) return;

            // Collect all failing IDs and find a reference record for the PIN hash
            var allIds        = new HashSet<long>();
            ProtectionRecord? record = null;
            Document doc      = accessor.GetDocument();

            foreach (var failure in failures)
            {
                foreach (var id in failure.GetFailingElementIds())
                {
                    allIds.Add(id.GetIdValue());
                    if (record == null)
                    {
                        var el = doc.GetElement(id);
                        if (el != null) record = ProtectionStorage.Read(el);
                    }
                }
                accessor.DeleteWarning(failure);     // suppress native error UI
            }

            if (!allIds.Any())
            {
                e.SetProcessingResult(FailureProcessingResult.ProceedWithRollBack);
                return;
            }

            string lockedBy = record?.ProtectedBy ?? "Protected Element";
            string bimId    = record?.BimId        ?? "—";

            // Show ONE PIN dialog for the whole batch
            string entered = PinPromptDialog.Show(
                $"🔒  {allIds.Count} element(s) are PIN-protected.",
                lockedBy, bimId);

            bool ok = !string.IsNullOrEmpty(entered)
                   && record != null
                   && PinHasher.Verify(entered, record.PinHash, record.PinSalt);

            // Always roll back — user retries after receiving a token
            e.SetProcessingResult(FailureProcessingResult.ProceedWithRollBack);

            if (ok)
                AuthorizationTokens.IssueAll(allIds, seconds: 30);
        }
    }
}
