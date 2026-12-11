using System;
using Autodesk.Revit.DB;

namespace Passkey_Protector.Infrastructure
{
    /// <summary>
    /// Extension methods providing cross-version compatibility for ElementId and Category
    /// across Revit 2021-2023 (int-based ElementId) and Revit 2024-2026+ (long-based ElementId).
    /// </summary>
    public static class ElementIdCompat
    {
        public static long GetIdValue(this ElementId id)
        {
            if (id == null) return -1;
#if REVIT2024_OR_GREATER
            return id.Value;
#else
            return id.IntegerValue;
#endif
        }

        public static ElementId ToElementId(this long idValue)
        {
#if REVIT2024_OR_GREATER
            return new ElementId(idValue);
#else
            return new ElementId((int)idValue);
#endif
        }

        public static BuiltInCategory GetBuiltInCategory(this Category category)
        {
            if (category == null) return BuiltInCategory.INVALID;
#if REVIT2024_OR_GREATER
            return category.BuiltInCategory;
#else
            return (BuiltInCategory)category.Id.IntegerValue;
#endif
        }
    }
}
