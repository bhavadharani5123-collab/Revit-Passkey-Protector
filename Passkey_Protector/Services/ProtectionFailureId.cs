using System;
using Autodesk.Revit.DB;

namespace Passkey_Protector.Services
{
    /// <summary>Registers the custom failure definition used when a protected element is modified without PIN.</summary>
    public static class ProtectionFailureId
    {
        public static readonly FailureDefinitionId EditAttempted =
            new(new Guid("F1A2B3C4-D5E6-7890-FEDC-BA9876543210"));

        private static bool _registered;

        public static void Register()
        {
            if (_registered) return;
            try
            {
                FailureDefinition.CreateFailureDefinition(
                    EditAttempted,
                    FailureSeverity.Warning,
                    "This element is PIN-protected. Enter the correct 4-digit passkey to authorize.");
                _registered = true;
            }
            catch { /* already registered from a previous load */ }
        }
    }
}
