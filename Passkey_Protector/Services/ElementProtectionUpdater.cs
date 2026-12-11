using System;
using System.Collections.Generic;
using System.Linq;
using Autodesk.Revit.DB;
using Passkey_Protector.Infrastructure;

namespace Passkey_Protector.Services
{
    /// <summary>
    /// Dynamic Model Updater — intercepts every modification/deletion of a PIN-protected
    /// element and blocks it unless a valid one-time authorization token exists.
    ///
    /// Flow (no UI open):
    ///   1. User tries to edit/delete a protected element.
    ///   2. DMU detects the change → posts ProtectionFailureId.EditAttempted.
    ///   3. FailureProcessor catches it → shows ONE PIN dialog for the whole batch.
    ///   4. Correct PIN → tokens issued → ProceedWithRollBack (user retries the edit, DMU allows).
    ///   5. Wrong PIN / Cancel → ProceedWithRollBack, element stays protected.
    /// </summary>
    public sealed class ElementProtectionUpdater : IUpdater
    {
        private readonly UpdaterId _updaterId;

        [ThreadStatic]
        private static bool _reentrant;

        public ElementProtectionUpdater(AddInId addInId)
        {
            _updaterId = new UpdaterId(addInId, new Guid("C0D1E2F3-A4B5-6789-CDEF-012345678901"));
        }

        public void Execute(UpdaterData data)
        {
            if (_reentrant) return;
            _reentrant = true;

            try
            {
                Document doc = data.GetDocument();

                // ── Modified elements ─────────────────────────────────────────────
                foreach (var id in data.GetModifiedElementIds())
                {
                    long val = id.GetIdValue();

                    if (AuthorizationTokens.IsValid(val))
                    {
                        AuthorizationTokens.Consume(val);

                        // Only re-assert pin if the element is STILL protected
                        // (i.e. user modified a protected element, but did NOT unprotect it)
                        var el = doc.GetElement(id);
                        if (el != null && el.IsValidObject && !el.Pinned && IsElementProtected(doc, id))
                        {
                            try { el.Pinned = true; } catch { }
                        }
                        continue;
                    }

                    if (IsElementProtected(doc, id))
                        PostFailure(doc, id);
                }

                // ── Deleted elements ──────────────────────────────────────────────
                foreach (var id in data.GetDeletedElementIds())
                {
                    long val = id.GetIdValue();

                    if (AuthorizationTokens.IsValid(val))
                    {
                        AuthorizationTokens.Consume(val);
                        ElementProtectionRegistry.Remove(val);
                        continue;
                    }

                    if (ElementProtectionRegistry.IsProtected(val))
                        PostFailure(doc, id);
                }
            }
            finally { _reentrant = false; }
        }

        private static bool IsElementProtected(Document doc, ElementId id)
        {
            if (ElementProtectionRegistry.IsProtected(id.GetIdValue())) return true;

            var el = doc.GetElement(id);
            if (el == null || !el.IsValidObject) return false;

            if (ProtectionStorage.IsProtected(el))
            {
                ElementProtectionRegistry.Add(id.GetIdValue());
                return true;
            }
            return false;
        }

        private static void PostFailure(Document doc, ElementId id)
        {
            var msg = new FailureMessage(ProtectionFailureId.EditAttempted);
            msg.SetFailingElement(id);
            doc.PostFailure(msg);
        }

        public UpdaterId GetUpdaterId()           => _updaterId;
        public ChangePriority GetChangePriority() => ChangePriority.Views;
        public string GetUpdaterName()            => "Passkey Protector DMU";
        public string GetAdditionalInformation()  => "Blocks unauthorized edits to PIN-protected elements.";
    }
}
