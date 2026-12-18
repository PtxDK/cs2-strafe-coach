using CounterStrikeSharp.API.Core;
using CounterStrikeSharp.API.Modules.Extensions;

internal sealed class Graph
{
    // The strip holds two copies of a 48-sample ring. Move one shared viewport.
    private readonly HashSet<string>[] states = Enumerable.Range(0,48)
        .Select(_ => new HashSet<string>()).ToArray();
    private int index;
    private int? previous;
    private bool? visible;
    private string? last, lastSpeed;
    private int cursor = -1;
    public Reading? Shot;
    public bool Visible => visible == true;
    public bool RestartTrace;

    public void Hide(CCSCustomHudLayout hud, CCSPlayerController p)
    {
        if (visible != false)
        {
            hud.SetHasClassForPlayer(p,"coach","active",false);
            hud.SetHasClassForPlayer(p,"coach","off",true);
        }
        visible = false;
        Shot = null;
        previous = null;
        last = lastSpeed = null;
    }

    public void Draw(CCSCustomHudLayout hud, CCSPlayerController p, Reading r, string text)
    {
        if (visible != true || index == 0)
        {
            hud.SetHasClassForPlayer(p,"coach","active",true);
            hud.SetHasClassForPlayer(p,"coach","off",false);
            visible = true;
        }
        if (RestartTrace)
        {
            previous = null;
            index = 0;
            for (int n = 0; n < 48; n++) Segment(hud,p,r,false);
            RestartTrace = false;
        }
        int current = index;
        Segment(hud,p,Shot ?? r,Shot.HasValue);
        Shot = null;
        if (cursor >= 0) hud.SetHasClassForPlayer(p,"strip",$"p{cursor}",false);
        hud.SetHasClassForPlayer(p,"strip",$"p{current}",true);
        cursor = current;
        string speed = $"{r.Percent:F0}%   {r.Speed:F0} u/s   {r.Band}";
        if (speed != lastSpeed) hud.SetDialogVariableStringForPlayer(p,"speed","text",speed);
        lastSpeed = speed;
        if (last != text) hud.SetDialogVariableStringForPlayer(p,"shot","text",text);
        last = text;
    }

    private void Segment(CCSCustomHudLayout hud, CCSPlayerController p, Reading sample, bool fired)
    {
        int y = Math.Clamp((int)MathF.Round(sample.Percent / 2),0,50);
        int start = previous ?? y;
        var id = $"s{index}";
        var next = Classes(sample,fired,start,y);
        Apply(hud,p,id,states[index],next);
        states[index] = next;
        previous = y;
        index = (index+1) % 48;
    }

    private static HashSet<string> Classes(Reading sample, bool fired, int start, int y)
    {
        var next = new HashSet<string> { $"y{start}", $"d{50+y-start}" };
        if (!sample.Ground) next.Add("air");
        else if (sample.Percent <= 34) next.Add("good");
        if (fired)
        {
            next.Add($"e{y}");
            next.Add(sample.Ground && sample.Percent <= 34 ? "hit" : "miss");
        }
        return next;
    }

    private static void Apply(CCSCustomHudLayout hud, CCSPlayerController p, string id,
        HashSet<string> old, HashSet<string> next)
    {
        foreach (var name in old)
            if (!next.Contains(name)) hud.SetHasClassForPlayer(p,id,name,false);
        foreach (var name in next)
            if (!old.Contains(name)) hud.SetHasClassForPlayer(p,id,name,true);
    }

    private int cards;
    private readonly Dictionary<string,HashSet<string>> mini = new();

    public void HideBest(CCSCustomHudLayout hud, CCSPlayerController p)
    {
        while (cards > 0) hud.SetHasClassForPlayer(p,$"best{--cards}","show",false);
    }

    public void ShowBest(CCSCustomHudLayout hud, CCSPlayerController p, Snapshot[] clips)
    {
        Hide(hud,p);
        if (cards != 0) return;
        foreach (var clip in clips.Take(6))
        {
            int i = cards++;
            var frames = clip.Frames;
            int shot = Array.FindIndex(frames, f => f.Fired && f.Time == clip.Time);
            // Two frames per point, anchored on the selected shot so it never gets skipped.
            int marker = Math.Clamp(21 - (frames.Length - 1 - shot) / 2, 0, 21);
            int start = 0;
            for (int j = 0; j < 22; j++)
            {
                int k = shot + 2 * (j - marker);
                string id = $"m{i}_{j}";
                HashSet<string> next = [];
                if (k >= 0 && k < frames.Length)
                {
                    var r = frames[k].Sample;
                    int y = Math.Clamp((int)MathF.Round(r.Percent / 2),0,50);
                    next = Classes(r,j == marker,k < 2 || j == 0 ? y : start,y);
                    start = y;
                }
                Apply(hud,p,id,mini.GetValueOrDefault(id) ?? [],next);
                mini[id] = next;
            }
            hud.SetDialogVariableStringForPlayer(p,$"stat{i}","text",$"{clip.Shot.Percent:F1}%   {clip.Shot.Band}");
            hud.SetDialogVariableStringForPlayer(p,$"detail{i}","text",
                $"{(clip.Fight ? "Enemy fight" : "Near limit")}    {clip.Shot.Speed:F0} u/s    34% guide");
            hud.SetHasClassForPlayer(p,$"best{i}","show",true);
        }
    }

    public void ShowSnapshot(CCSCustomHudLayout hud, CCSPlayerController p, Snapshot clip, int number, int count)
    {
        previous = null;
        index = 0;
        // Right-align short lives, keeping the final shot away from the clipped edge.
        var first = clip.Frames[0].Sample;
        for (int n = clip.Frames.Length; n < 48; n++) Segment(hud,p,first,false);
        foreach (var f in clip.Frames) Segment(hud,p,f.Sample,f.Fired);
        if (cursor >= 0) hud.SetHasClassForPlayer(p,"strip",$"p{cursor}",false);
        cursor = 47;
        hud.SetHasClassForPlayer(p,"strip","p47",true);
        hud.SetDialogVariableStringForPlayer(p,"speed","text",
            $"Recap {number}/{count}   {(clip.Fight ? "Fight" : "Near 34%")}");
        hud.SetDialogVariableStringForPlayer(p,"shot","text",
            $"Shot {clip.Shot.Percent:F1}%   {clip.Shot.Band}");
        hud.SetHasClassForPlayer(p,"coach","off",false);
        hud.SetHasClassForPlayer(p,"coach","active",true);
        visible = true;
        lastSpeed = last = null;
    }

}
