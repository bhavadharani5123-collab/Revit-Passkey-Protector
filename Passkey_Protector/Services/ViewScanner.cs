using System;
using System.Collections.Generic;
using Autodesk.Revit.DB;
using Autodesk.Revit.UI;
using Passkey_Protector.Infrastructure;

namespace Passkey_Protector.Services
{
    /// <summary>
    /// Scans a Revit view and returns all element instances eligible for PIN-protection.
    /// Skips annotation categories (Grids, Levels, Revision Clouds, Cameras, Views).
    /// </summary>
    public static class ViewScanner
    {
        public static readonly HashSet<ViewType> SupportedViewTypes = new()
        {
            ViewType.ThreeD,
            ViewType.FloorPlan,
            ViewType.CeilingPlan,
            ViewType.Section,
            ViewType.Elevation,
        };

        public static bool IsSupported(ViewType vt) => SupportedViewTypes.Contains(vt);

        public static List<ScannedElement> Scan(Document doc, Autodesk.Revit.DB.View view)
        {
            var results = new List<ScannedElement>();
            if (doc == null || view == null || !view.IsValidObject) return results;
            if (!IsSupported(view.ViewType)) return results;

            var collector = new FilteredElementCollector(doc, view.Id)
                                .WhereElementIsNotElementType();

            foreach (Element elem in collector)
            {
                if (elem.Category == null) continue;
                if (IsSkippedCategory(elem.Category.GetBuiltInCategory())) continue;

                string catName = elem.Category.Name;
                if (string.IsNullOrWhiteSpace(catName)) continue;

                string level = ResolveLevel(doc, elem);
                var    rec   = ProtectionStorage.Read(elem);
                bool   isProt = rec != null;
                bool   isPinned = elem.Pinned;

                results.Add(new ScannedElement
                {
                    ElementId   = elem.Id.GetIdValue(),
                    Name        = string.IsNullOrWhiteSpace(elem.Name) ? $"[{catName}]" : elem.Name,
                    Category    = catName,
                    Level       = level,
                    ViewName    = view.Name,
                    IsProtected = isProt,
                    IsPinned    = isPinned,
                    ProtectedBy = rec?.ProtectedBy ?? "—",
                    ProtectedOn = rec?.ProtectedOn ?? "—",
                    PinHash     = rec?.PinHash     ?? string.Empty,
                    PinSalt     = rec?.PinSalt     ?? string.Empty,
                    BimId       = rec?.BimId       ?? "—",
                });
            }

            return results;
        }

        private static string ResolveLevel(Document doc, Element elem)
        {
            if (elem.LevelId == null || elem.LevelId == ElementId.InvalidElementId)
                return "—";
            return doc.GetElement(elem.LevelId)?.Name ?? "—";
        }

        private static bool IsSkippedCategory(BuiltInCategory bic) => bic switch
        {
            BuiltInCategory.OST_Grids          => true,
            BuiltInCategory.OST_Levels         => true,
            BuiltInCategory.OST_RevisionClouds => true,
            BuiltInCategory.OST_Views          => true,
            BuiltInCategory.OST_Viewers        => true,
            BuiltInCategory.OST_Cameras        => true,
            _ => false
        };
    }

    public class ScannedElement
    {
        public long   ElementId   { get; set; }
        public string Name        { get; set; } = string.Empty;
        public string Category    { get; set; } = string.Empty;
        public string Level       { get; set; } = string.Empty;
        public string ViewName    { get; set; } = string.Empty;
        public bool   IsProtected { get; set; }
        public bool   IsPinned    { get; set; }
        public string ProtectedBy { get; set; } = "—";
        public string ProtectedOn { get; set; } = "—";
        public string PinHash     { get; set; } = string.Empty;
        public string PinSalt     { get; set; } = string.Empty;
        public string BimId       { get; set; } = "—";

        public string StatusLabel => IsProtected ? "Protected" : IsPinned ? "Pinned" : "Unprotected";
    }
}
