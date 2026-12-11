using System;
using System.Collections.Concurrent;
using System.Collections.Generic;

namespace Passkey_Protector.Infrastructure
{
    /// <summary>
    /// Issues short-lived one-time tokens after a correct PIN so the DMU
    /// allows the next edit on a protected element without prompting again.
    /// </summary>
    public static class AuthorizationTokens
    {
        private static readonly ConcurrentDictionary<long, DateTime> _tokens = new();

        public static void Issue(long elementId, int seconds = 30)
            => _tokens[elementId] = DateTime.UtcNow.AddSeconds(seconds);

        public static void IssueAll(IEnumerable<long> ids, int seconds = 30)
        {
            var expiry = DateTime.UtcNow.AddSeconds(seconds);
            foreach (var id in ids) _tokens[id] = expiry;
        }

        public static bool IsValid(long elementId)
        {
            if (_tokens.TryGetValue(elementId, out var exp))
            {
                if (DateTime.UtcNow <= exp) return true;
                _tokens.TryRemove(elementId, out _);
            }
            return false;
        }

        public static void Consume(long elementId) => _tokens.TryRemove(elementId, out _);
        public static void ClearAll() => _tokens.Clear();
    }
}
