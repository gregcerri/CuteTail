namespace CuteTail.Core;

/// <summary>
/// Whether a device answers ping, from the results of repeated pings. One answer is enough to count as reachable;
/// it takes <see cref="MissesBeforeOffline"/> missed pings in a row to count as unreachable, so a single lost packet
/// does not make the indicator flicker.
/// </summary>
public sealed class Reachability
{
    public const int MissesBeforeOffline = 2;

    private int _misses;

    /// <summary>True: answers. False: does not answer. Null: not known yet.</summary>
    public bool? IsReachable { get; private set; }

    /// <summary>Round-trip time of the last answer, in milliseconds.</summary>
    public long? LastRoundTrip { get; private set; }

    /// <summary>When the device last answered.</summary>
    public DateTime? LastAnswer { get; private set; }

    /// <summary>Records one ping: its round-trip time, or null when there was no answer. Returns true when the state changed.</summary>
    public bool Report(long? roundTripMs, DateTime now)
    {
        bool? before = IsReachable;
        if (roundTripMs is { } ms)
        {
            _misses = 0;
            LastRoundTrip = ms;
            LastAnswer = now;
            IsReachable = true;
        }
        else
        {
            _misses++;
            // Never answered yet: say so at once. Answered before: wait for a few misses in a row.
            if (IsReachable != true || _misses >= MissesBeforeOffline)
                IsReachable = false;
        }
        return before != IsReachable;
    }

    /// <summary>Forgets everything (pinging was turned off).</summary>
    public void Reset()
    {
        _misses = 0;
        IsReachable = null;
        LastRoundTrip = null;
        LastAnswer = null;
    }

    /// <summary>Text for the tooltip of the indicator.</summary>
    public string Describe() => IsReachable switch
    {
        true => $"Answers ping ({(LastRoundTrip < 1 ? "<1" : LastRoundTrip?.ToString())} ms)",
        false when LastAnswer is { } at => $"Does not answer ping (last answer at {at:HH:mm:ss})",
        false => "Does not answer ping",
        null => "Checking whether it answers ping…",
    };
}
