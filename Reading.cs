internal readonly record struct Reading(float Speed, float Limit, bool Ground)
{
    public float Percent => Speed * 100 / Limit;
    public string Band => !Ground ? "AIR" : Percent switch
    {
        > 34 => "FAST",
        >= 30 => "EDGE",
        >= 3 => "MOVING",
        _ => "STILL"
    };
}

internal sealed class Session
{
    public string Last = "";
    public string Weapon = "";
    public int Shots, Within;
    private float? pending;
    private float limit;

    public void Fire(Reading r, float now)
    {
        Shots++;
        if (r.Ground && r.Percent <= 34) Within++;
        pending = r.Band == "FAST" ? now : null;
        limit = r.Limit;
        Last = $"Shot {r.Percent:F1}% {r.Band}";
    }

    public void Update(Reading r, float now)
    {
        if (pending is not float start) return;
        if (!r.Ground || limit != r.Limit || now - start > .5f || now < start)
            pending = null;
        else if (r.Percent <= 34)
        {
            Last += $"  ~{(now - start) * 1000:F0} ms early";
            pending = null;
        }
    }

    public void ResetLife()
    {
        pending = null;
        Last = Weapon = "";
    }
}
