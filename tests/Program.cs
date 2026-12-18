int checks = 0;
void Check(bool ok)
{
    if (!ok) throw new Exception($"Failed check {checks + 1}");
    checks++;
}
foreach (var (speed, expected) in new[] {
    (0f,"STILL"), (5.99f,"STILL"), (6f,"MOVING"), (59.99f,"MOVING"),
    (60f,"EDGE"), (68f,"EDGE"), (68.01f,"FAST") })
    Check(new Reading(speed, 200, true).Band == expected);
Check(new Reading(0,200,false).Band == "AIR");
var fast = new Reading(100,200,true);
var edge = new Reading(68,200,true);
var a = new Session();
var b = new Session();
a.Fire(fast, 1);
a.Update(edge, 1.03125f);
Check(a.Last.EndsWith("31 ms early"));
Check(b.Shots == 0 && b.Last == "");
a.Fire(edge, 2);
a.Fire(edge with { Ground = false }, 3);
Check(a.Within == 1 && a.Shots == 3);
foreach (var cancel in new Action[] {
    () => a.Update(edge, 5), () => a.Update(edge with {Ground=false},4.1f),
    () => a.Update(edge with {Limit=250},4.1f), () => a.Fire(edge,4.1f),
    a.ResetLife })
{
    a.Fire(fast, 4);
    cancel();
    a.Update(edge, 4.2f);
    Check(!a.Last.Contains("early"));
}
var graph = new Graph();
var hud = new CounterStrikeSharp.API.Core.CCSCustomHudLayout();
var player = new CounterStrikeSharp.API.Core.CCSPlayerController();
graph.Draw(hud,player,fast,"");
Check(hud.Active.Contains(("coach","active")));
graph.Shot = edge;
graph.Draw(hud,player,edge,"EDGE");
Check(hud.Text["speed"].Contains("EDGE"));
Check(hud.Active.Contains(("s1","hit")) && hud.Active.Contains(("s1","e17")));
Check(hud.Active.Contains(("s1","y25")) && hud.Active.Contains(("s1","d42")));
Check(hud.Text["shot"] == "EDGE");
graph.Shot = fast;
graph.Draw(hud,player,edge,"FAST");
Check(hud.Active.Contains(("s2","miss")));
for(int i=3;i<47;i++) graph.Draw(hud,player,edge,"");
Check(hud.Active.Contains(("strip","p46")));
for(int i=47;i<51;i++) graph.Draw(hud,player,edge,"");
Check(!hud.Active.Contains(("s1","hit")) && !hud.Active.Contains(("s2","miss")));
Check(hud.Active.Contains(("strip","p2")) && hud.Active.Count(x=>x.Item1=="strip")==1);
graph.Hide(hud,player);
Check(hud.Active.Contains(("coach","off")));
Check(!hud.Active.Contains(("coach","active")));
graph.Draw(hud,player,fast,"");
Check(hud.Active.Contains(("s3","d50")));
// Simulate a lost visibility update while the client loads its layout.
hud.Active.Remove(("coach","active"));
for(int i=0;i<96;i++) graph.Draw(hud,player,edge,"");
Check(hud.Active.Contains(("coach","active")));
var coach = new PlayerCoach();
Check(coach.Mode == CoachMode.Recap);
Check(coach.Select("LIVE") && coach.Mode == CoachMode.Live);
Check(coach.Select("off") && coach.Mode == CoachMode.Off);
Check(coach.Select("") && coach.Mode == CoachMode.Live);
Check(coach.Select("recap") && coach.Mode == CoachMode.Recap);
Check(!coach.Select("invalid") && coach.Mode == CoachMode.Recap);
coach.History.Fire(0,fast);
coach.Finish(1);
Check(coach.Recaps.Length == 0);
for(int i=0;i<200;i++)
{
    float time = i/32f;
    if(i==32) coach.History.Fire(time,fast);
    if(i==48 || i==150) coach.History.Damage(time);
    if(i==140 || i==144) coach.History.Fire(time,edge);
    coach.History.Sample(time,fast);
}
coach.Finish(7);
Check(coach.Recaps.Length == 2);
var clip = coach.Recaps[0];
Check(clip.Fight && clip.Shot == edge && clip.Frames.Length == 48);
Check(coach.Recaps[1].Shot == fast);
graph.ShowSnapshot(hud,player,clip,1,2);
Check(hud.Text["speed"].Contains("Fight") && hud.Text["shot"].Contains("EDGE"));
Check(hud.Active.Contains(("strip","p47")) && hud.Active.Any(x=>x.Item2=="hit"));
coach.Reset();
Check(coach.Recaps.Length == 0);
coach.History.Fire(2,edge);
coach.Finish(2);
Check(coach.Recaps.Length == 1 && !coach.Recaps[0].Fight);
graph.ShowSnapshot(hud,player,coach.Recaps[0],1,1);
Check(hud.Active.Contains(("s47","hit")));
coach.Finish(3);
Check(coach.Recaps.Length == 0);
coach.History.Fire(4,fast);
coach.History.Damage(4.76f);
coach.Finish(6);
Check(coach.Recaps.Length == 0);
coach.History.Fire(7,edge);
coach.Select("off");
coach.Select("");
coach.Finish(8);
Check(coach.Recaps.Length == 0 && coach.Mode == CoachMode.Recap);
coach.Select("live");
coach.History.Fire(10,edge);
coach.History.Flush();
coach.History.Fire(12,fast);
coach.History.Damage(12);
coach.History.Sample(12,fast);
coach.Finish(13);
Check(coach.Recaps.Length == 2);
coach.Reset();
coach.History.Fire(10,edge);
coach.History.Sample(10,edge);
coach.History.Fire(12,fast);
coach.History.Damage(12);
coach.Finish(13);
Check(coach.Recaps.Length == 2 && coach.HighlightAt(13) == 0);
Check(coach.HighlightAt(14.5f) == 1 && coach.HighlightAt(20) == 1);
coach.Reset();
Check(coach.Mode == CoachMode.Live && coach.HighlightAt(22) == -1);
graph.RestartTrace = true;
graph.Draw(hud,player,fast,"");
Check(!hud.Active.Any(x=>x.Item2=="hit" || x.Item2=="miss"));
foreach (var mode in new[]{"live","recap"})
{
    coach.Select(mode);
    coach.History.Fire(8,edge);
    coach.History.Flush();
    coach.History.Fire(10,edge);
    coach.Finish(11, 3 + PlayerCoach.ExtraTime(3));
    Check(coach.HighlightAt(13.49f)==0 && coach.HighlightAt(13.5f)==1);
    coach.BeginFreeze(14,3);
    Check(!coach.Expire(15.99f) && coach.HighlightAt(15.99f)==1);
    Check(coach.Expire(16) && coach.Recaps.Length==0);
    Check(coach.Mode.ToString().ToLowerInvariant()==mode);
    foreach (int duration in new[]{0,1})
    {
        coach.History.Fire(18,edge);
        coach.Finish(19);
        coach.BeginFreeze(22,duration);
        Check(coach.Recaps.Length==0);
    }
}
var bestCoach = new PlayerCoach();
foreach (var (time, shot, fight) in new[] {
    (1,fast,true),(2,edge,false),(3,edge,true),(4,fast,true),(5,edge,true),(6,fast,true),(7,fast,true) })
{
    bestCoach.History.Fire(time,shot);
    if (fight) bestCoach.History.Damage(time);
    bestCoach.Finish(time);
    bestCoach.Reset();
}
Check(bestCoach.Best.Length==6);
Check(bestCoach.Best[0].Fight && bestCoach.Best[0].Shot == edge);
Check(bestCoach.Best[1].Time == 5 && bestCoach.Best[2].Time == 2);
bestCoach.KeepBest(bestCoach.Best);
Check(bestCoach.Best.Select(s=>s.Time).Distinct().Count()==6);
graph.ShowBest(hud,player,bestCoach.Best);
Check(!graph.Visible && hud.Active.Contains(("coach","off")));
Check(hud.Active.Count(x=>x.Item2=="show")==6);
Check(hud.Active.Contains(("m0_21","hit")) && hud.Active.Contains(("m5_21","miss")));
Check(hud.Text["stat0"].Contains("EDGE"));
graph.HideBest(hud,player);
Check(!hud.Active.Any(x=>x.Item2=="show"));
graph.ShowBest(hud,player,[clip]);
Check(hud.Active.Contains(("best0","show")) && !hud.Active.Contains(("best1","show")));
Check(hud.Active.Count(x=>x.Item1.StartsWith("m0_") && x.Item2=="hit")==1);
bestCoach.Select("off");
Check(bestCoach.Best.Length==0);
graph.HideBest(hud,player);
graph.ShowBest(hud,player,[]);
Check(!graph.Visible && !hud.Active.Any(x=>x.Item2=="show"));
Console.WriteLine($"{checks} checks passed");
