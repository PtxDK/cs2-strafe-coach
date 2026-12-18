internal enum CoachMode { Live, Recap, Off }

internal readonly record struct Frame(float Time, Reading Sample, bool Fired);
internal sealed record Snapshot(Frame[] Frames, Reading Shot, bool Fight, float Time);

internal sealed class Review
{
    // Five minutes of 32 Hz history, bounded even if a game mode never ends.
    private readonly Queue<Frame> frames = new();
    private readonly Queue<float> damage = new();
    private Frame? pending;

    public void Fire(float now, Reading shot) => pending = new(now, shot, true);

    public void Damage(float now)
    {
        if (damage.Count == 1024) damage.Dequeue();
        damage.Enqueue(now);
    }

    private void Push(Frame frame)
    {
        if (frames.Count == 9600) frames.Dequeue();
        frames.Enqueue(frame);
        pending = null;
    }

    public void Sample(float now, Reading reading) =>
        Push(pending ?? new Frame(now, reading, false));

    public void Flush()
    {
        if (pending is Frame shot) Push(shot);
    }

    public Snapshot[] Finish()
    {
        Flush();
        var history = frames.ToArray();
        var hits = damage.ToArray();
        frames.Clear();
        damage.Clear();
        var candidates = new List<(int Index, bool Fight, float Score)>();
        int hit = 0;
        for (int i = 0; i < history.Length; i++)
        {
            var f = history[i];
            if (!f.Fired) continue;
            while (hit < hits.Length && hits[hit] < f.Time - .75f) hit++;
            bool fight = hit < hits.Length && hits[hit] <= f.Time + .75f;
            float distance = Math.Abs(f.Sample.Percent - 34);
            bool near = f.Sample.Ground && distance <= 8;
            if (near || fight)
                candidates.Add((i, fight, (near ? 200 : 0) + (fight ? 100 : 0) - distance));
        }

        var best = new List<Snapshot>();
        foreach (var candidate in candidates.OrderByDescending(c => c.Score))
        {
            int i = candidate.Index;
            var shot = history[i];
            if (best.Any(b => Math.Abs(b.Time - shot.Time) < 1.5f)) continue;
            int first = i, end = i + 1;
            // Keep the shot in view even if the player died immediately.
            while (end < history.Length && end <= i + 18 &&
                   history[end].Time - history[end - 1].Time < .1f) end++;
            while (first > 0 && end - first < 48 &&
                   history[first].Time - history[first - 1].Time < .1f) first--;
            best.Add(new(history[first..end], shot.Sample, candidate.Fight, shot.Time));
            if (best.Count == 2) break;
        }
        return best.ToArray();
    }
}

internal sealed class PlayerCoach
{
    public Snapshot[] Best = [];

    // Keep only the six best distinct round highlights for this player.
    public void KeepBest(IEnumerable<Snapshot> clips)
    {
        Best = Best.Concat(clips).DistinctBy(c => c.Time)
            .OrderByDescending(c => c.Shot.Band == "EDGE")
            .ThenByDescending(c => c.Fight)
            .ThenByDescending(c => c.Shot.Ground && c.Shot.Percent <= 34)
            .ThenBy(c => Math.Abs(34 - c.Shot.Percent))
            .Take(6).ToArray();
    }

    public CoachMode Mode = CoachMode.Recap;
    public CoachMode Previous = CoachMode.Recap;
    public Session Live = new();
    public Graph Graph = new();
    public Review History = new();
    public Snapshot[] Recaps = [];
    public float Started;
    public int Shown = -1;
    public bool Announced { get; set; }

    public bool Select(string arg)
    {
        CoachMode? target = arg.ToLowerInvariant() switch
        {
            "" => Mode == CoachMode.Off ? Previous : CoachMode.Off,
            "live" or "on" => CoachMode.Live,
            "recap" or "round" => CoachMode.Recap,
            "off" => CoachMode.Off,
            _ => null
        };
        if (target == null) return false;
        if (target == Mode) return true;
        if (Mode != CoachMode.Off) Previous = Mode;
        Mode = target.Value;
        if (Mode == CoachMode.Off) Best = [];
        Reset();
        return true;
    }

    public void Reset()
    {
        cutoff = null;
        History = new();
        Recaps = [];
        Shown = -1;
        Live.ResetLife();
        Graph.Shot = null;
        Graph.RestartTrace = true;
    }

    private float cardDuration = 1.5f;
    private float? cutoff;

    public static float ExtraTime(float freezeSeconds) => Math.Max(0, freezeSeconds - 1);

    public void BeginFreeze(float now, float seconds)
    {
        if (Recaps.Length == 0 || seconds <= 1) Reset();
        else cutoff = now + ExtraTime(seconds);
    }

    public bool Expire(float now)
    {
        if (cutoff is not float end || now < end) return false;
        Reset();
        return true;
    }

    public int HighlightAt(float now) =>
        Math.Min(Recaps.Length - 1, (int)((now - Started) / cardDuration));

    public void Finish(float now, float window = 3)
    {
        cutoff = null;
        cardDuration = Math.Max(.01f, window / 2);
        if (Mode == CoachMode.Off) return;
        Recaps = History.Finish();
        KeepBest(Recaps);
        Started = now;
        Shown = -1;
    }
}
