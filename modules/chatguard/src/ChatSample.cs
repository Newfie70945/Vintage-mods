using System.Collections.Generic;

namespace NewfiesChatGuard;

internal readonly record struct ChatSample(long TimestampUtcMs, string Normalized)
{
    internal static (int Repeats, int Messages) CountWindow(
        Queue<ChatSample> history, string normalized, long repeatCutoff, long spamCutoff)
    {
        int repeats = 0, messages = 0;
        foreach (var sample in history)
        {
            if (sample.TimestampUtcMs >= repeatCutoff && normalized.Length > 0 &&
                sample.Normalized == normalized) repeats++;
            if (sample.TimestampUtcMs >= spamCutoff) messages++;
        }
        return (repeats, messages);
    }
}
