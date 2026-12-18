using System;

namespace EventManagementSystem.Tests
{
    // Helpers for the v0.4 database tests.
    // Before running them: run schema.sql then seed_data.sql on (local)\EMS2022.
    internal static class DbTestHelpers
    {
        // Makes a short unique text, e.g. "t3f9a1c2b", so tests can be re-run
        // without clashing with unique rules (usernames, emails, venue names).
        public static string Unique(string prefix)
        {
            return prefix + Guid.NewGuid().ToString("N").Substring(0, 8);
        }

        // Counts the items in one of our LinkedLists.
        public static int Count<T>(LinkedList<T> list)
        {
            int count = 0;
            list.ForEach(item => count++);
            return count;
        }
    }
}
