using System.Collections.Concurrent;

namespace Passkey_Protector.Infrastructure
{
    /// <summary>
    /// Thread-safe in-memory registry of element IDs that are currently PIN-protected.
    /// The DMU checks this registry on every modification / deletion event.
    /// </summary>
    public static class ElementProtectionRegistry
    {
        private static readonly ConcurrentDictionary<long, byte> _ids = new();

        public static void Add(long elementId)    => _ids[elementId] = 1;
        public static void Remove(long elementId) => _ids.TryRemove(elementId, out _);
        public static bool IsProtected(long elementId) => _ids.ContainsKey(elementId);
        public static void Clear() => _ids.Clear();
    }
}
