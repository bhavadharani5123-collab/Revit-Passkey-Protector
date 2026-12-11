using System;
using Autodesk.Revit.DB;
using Autodesk.Revit.DB.ExtensibleStorage;

namespace Passkey_Protector.Infrastructure
{
    /// <summary>
    /// Reads and writes PIN protection metadata directly into Revit Extensible Storage
    /// on each protected element. Data survives save/close/reopen of the model.
    /// </summary>
    public static class ProtectionStorage
    {
        // Unique schema GUID for this plugin — do NOT change after deployment
        public static readonly Guid SchemaGuid = new("A1B2C3D4-E5F6-7890-ABCD-EF1234567890");
        private const string SchemaName = "PasskeyPinProtection";

        // ── Schema Fields ──────────────────────────────────────────────────────────
        private const string F_Protected   = "IsProtected";
        private const string F_Hash        = "PinHash";
        private const string F_Salt        = "PinSalt";
        private const string F_ProtectedBy = "ProtectedBy";
        private const string F_ProtectedOn = "ProtectedOn";
        private const string F_ViewName    = "ViewName";
        private const string F_BimId       = "BimId";

        public static Schema GetOrCreateSchema()
        {
            var existing = Schema.Lookup(SchemaGuid);
            if (existing != null) return existing;

            var builder = new SchemaBuilder(SchemaGuid);
            builder.SetReadAccessLevel(AccessLevel.Public);
            builder.SetWriteAccessLevel(AccessLevel.Public);
            builder.SetVendorId("PASSKEY");
            builder.SetSchemaName(SchemaName);

            builder.AddSimpleField(F_Protected,   typeof(bool));
            builder.AddSimpleField(F_Hash,        typeof(string));
            builder.AddSimpleField(F_Salt,        typeof(string));
            builder.AddSimpleField(F_ProtectedBy, typeof(string));
            builder.AddSimpleField(F_ProtectedOn, typeof(string));
            builder.AddSimpleField(F_ViewName,    typeof(string));
            builder.AddSimpleField(F_BimId,       typeof(string));

            return builder.Finish();
        }

        // ── Read ──────────────────────────────────────────────────────────────────
        public static ProtectionRecord? Read(Element element)
        {
            if (element == null || !element.IsValidObject) return null;

            var schema = GetOrCreateSchema();
            var entity = element.GetEntity(schema);
            if (!entity.IsValid()) return null;

            bool isProtected = entity.Get<bool>(F_Protected);
            if (!isProtected) return null;

            return new ProtectionRecord
            {
                PinHash      = entity.Get<string>(F_Hash)        ?? string.Empty,
                PinSalt      = entity.Get<string>(F_Salt)        ?? string.Empty,
                ProtectedBy  = entity.Get<string>(F_ProtectedBy) ?? string.Empty,
                ProtectedOn  = entity.Get<string>(F_ProtectedOn) ?? string.Empty,
                ViewName     = entity.Get<string>(F_ViewName)    ?? string.Empty,
                BimId        = entity.Get<string>(F_BimId)       ?? string.Empty,
            };
        }

        // ── Write ─────────────────────────────────────────────────────────────────
        public static void Write(Element element, ProtectionRecord record)
        {
            if (element == null || !element.IsValidObject) return;

            var schema = GetOrCreateSchema();
            var entity = new Entity(schema);

            entity.Set(F_Protected,   true);
            entity.Set(F_Hash,        record.PinHash      ?? string.Empty);
            entity.Set(F_Salt,        record.PinSalt      ?? string.Empty);
            entity.Set(F_ProtectedBy, record.ProtectedBy  ?? string.Empty);
            entity.Set(F_ProtectedOn, record.ProtectedOn  ?? string.Empty);
            entity.Set(F_ViewName,    record.ViewName     ?? string.Empty);
            entity.Set(F_BimId,       record.BimId        ?? string.Empty);

            element.SetEntity(entity);
            ElementProtectionRegistry.Add(element.Id.GetIdValue());
        }

        // ── Remove ────────────────────────────────────────────────────────────────
        public static void Remove(Element element)
        {
            if (element == null || !element.IsValidObject) return;
            var schema = GetOrCreateSchema();
            if (element.GetEntity(schema).IsValid())
                element.DeleteEntity(schema);
            ElementProtectionRegistry.Remove(element.Id.GetIdValue());
        }

        public static bool IsProtected(Element element)
            => Read(element) != null;

        // ── Document / Model-Level Extensible Storage Schema ──────────────────────────
        public static readonly Guid ModelSchemaGuid = new("B2C3D4E5-F6A7-8901-BCDE-F12345678901");
        private const string ModelSchemaName = "PasskeyProtectionSchema";

        private const string F_DocEnabled    = "ProtectionEnabled";
        private const string F_DocVersion    = "ProtectionVersion";
        private const string F_DocAt         = "ProtectedAt";
        private const string F_DocBy         = "ProtectedBy";
        private const string F_DocModelId    = "ModelIdentifier";
        private const string F_DocPolicyId   = "PolicyIdentifier";
        private const string F_DocMode       = "ProtectionMode";
        private const string F_DocLastValid  = "LastValidation";
        private const string F_DocConfigVer  = "ConfigurationVersion";

        public static Schema GetOrCreateModelSchema()
        {
            var existing = Schema.Lookup(ModelSchemaGuid);
            if (existing != null) return existing;

            var builder = new SchemaBuilder(ModelSchemaGuid);
            builder.SetReadAccessLevel(AccessLevel.Public);
            builder.SetWriteAccessLevel(AccessLevel.Public);
            builder.SetVendorId("PASSKEY");
            builder.SetSchemaName(ModelSchemaName);

            builder.AddSimpleField(F_DocEnabled,   typeof(bool));
            builder.AddSimpleField(F_DocVersion,   typeof(string));
            builder.AddSimpleField(F_DocAt,        typeof(string));
            builder.AddSimpleField(F_DocBy,        typeof(string));
            builder.AddSimpleField(F_DocModelId,   typeof(string));
            builder.AddSimpleField(F_DocPolicyId,  typeof(string));
            builder.AddSimpleField(F_DocMode,      typeof(string));
            builder.AddSimpleField(F_DocLastValid, typeof(string));
            builder.AddSimpleField(F_DocConfigVer, typeof(string));

            return builder.Finish();
        }

        public static ModelProtectionRecord? ReadModelProtection(Document doc)
        {
            if (doc == null || !doc.IsValidObject || doc.ProjectInformation == null) return null;

            var schema = GetOrCreateModelSchema();
            var entity = doc.ProjectInformation.GetEntity(schema);
            if (!entity.IsValid()) return null;

            return new ModelProtectionRecord
            {
                ProtectionEnabled    = entity.Get<bool>(F_DocEnabled),
                ProtectionVersion   = entity.Get<string>(F_DocVersion)   ?? "1.0.0",
                ProtectedAt         = entity.Get<string>(F_DocAt)        ?? string.Empty,
                ProtectedBy         = entity.Get<string>(F_DocBy)        ?? string.Empty,
                ModelIdentifier     = entity.Get<string>(F_DocModelId)   ?? Guid.NewGuid().ToString(),
                PolicyIdentifier    = entity.Get<string>(F_DocPolicyId)  ?? "DEFAULT",
                ProtectionMode      = entity.Get<string>(F_DocMode)      ?? "PIN_AND_PROTECT",
                LastValidation      = entity.Get<string>(F_DocLastValid) ?? string.Empty,
                ConfigurationVersion = entity.Get<string>(F_DocConfigVer) ?? "1.0",
            };
        }

        public static void WriteModelProtection(Document doc, ModelProtectionRecord record)
        {
            if (doc == null || !doc.IsValidObject || doc.ProjectInformation == null) return;

            var schema = GetOrCreateModelSchema();
            var entity = new Entity(schema);

            entity.Set(F_DocEnabled,   record.ProtectionEnabled);
            entity.Set(F_DocVersion,   record.ProtectionVersion   ?? "1.0.0");
            entity.Set(F_DocAt,        record.ProtectedAt         ?? DateTime.Now.ToString("dd MMM yyyy, hh:mm tt"));
            entity.Set(F_DocBy,        record.ProtectedBy         ?? string.Empty);
            entity.Set(F_DocModelId,   record.ModelIdentifier     ?? Guid.NewGuid().ToString());
            entity.Set(F_DocPolicyId,  record.PolicyIdentifier    ?? "DEFAULT");
            entity.Set(F_DocMode,      record.ProtectionMode      ?? "PIN_AND_PROTECT");
            entity.Set(F_DocLastValid, DateTime.Now.ToString("dd MMM yyyy, hh:mm tt"));
            entity.Set(F_DocConfigVer, record.ConfigurationVersion ?? "1.0");

            doc.ProjectInformation.SetEntity(entity);
        }

        public static bool IsModelProtected(Document doc)
        {
            var record = ReadModelProtection(doc);
            return record != null && record.ProtectionEnabled;
        }
    }

    /// <summary>Protection metadata stored per element in Extensible Storage.</summary>
    public class ProtectionRecord
    {
        public string PinHash     { get; set; } = string.Empty;
        public string PinSalt     { get; set; } = string.Empty;
        public string ProtectedBy { get; set; } = string.Empty;
        public string ProtectedOn { get; set; } = string.Empty;
        public string ViewName    { get; set; } = string.Empty;
        public string BimId       { get; set; } = string.Empty;
    }

    /// <summary>Model-level protection metadata stored on Document.ProjectInformation in Extensible Storage.</summary>
    public class ModelProtectionRecord
    {
        public bool   ProtectionEnabled    { get; set; } = true;
        public string ProtectionVersion   { get; set; } = "1.0.0";
        public string ProtectedAt         { get; set; } = string.Empty;
        public string ProtectedBy         { get; set; } = string.Empty;
        public string ModelIdentifier     { get; set; } = Guid.NewGuid().ToString();
        public string PolicyIdentifier    { get; set; } = "DEFAULT_POLICY";
        public string ProtectionMode      { get; set; } = "PIN_AND_PROTECT";
        public string LastValidation      { get; set; } = string.Empty;
        public string ConfigurationVersion { get; set; } = "1.0";
    }
}
