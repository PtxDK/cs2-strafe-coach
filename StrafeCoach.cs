using CounterStrikeSharp.API.Modules.Cvars;
using CounterStrikeSharp.API.Modules.Commands;
using CounterStrikeSharp.API;
using CounterStrikeSharp.API.Core;
using CounterStrikeSharp.API.Modules.Utils;

public sealed class CoachConfig : BasePluginConfig
{
    public bool EnableCoachAlias { get; set; }
}

public sealed class StrafeCoach : BasePlugin, IPluginConfig<CoachConfig>
{
    public CoachConfig Config { get; set; } = new();
    public void OnConfigParsed(CoachConfig config) => Config = config;

    public override string ModuleName => "Strafe Coach";
    public override string ModuleVersion => "0.1.0-alpha.10";
    public override string ModuleAuthor => "Strafe Coach contributors";
    private readonly Dictionary<int, PlayerCoach> players = new();
    private bool ended, matchEnded;

    private HookResult EndMatch()
    {
        if (matchEnded) return HookResult.Continue;
        // The win panel can arrive before the last round_end.
        if (!ended)
            foreach (var s in players.Values) s.Finish(Server.CurrentTime);
        ended = matchEnded = true;
        return HookResult.Continue;
    }

    private PlayerCoach Get(int slot)
    {
        if (!players.TryGetValue(slot, out var state)) players[slot] = state = new();
        return state;
    }

    private static void Help(CCSPlayerController p, PlayerCoach s)
    {
        p.PrintToChat($"[Strafe Coach] {s.Mode} | !cope live = live + highlights | !cope recap = round highlights | !cope off = hide");
        p.PrintToChat("[Strafe Coach] !cope toggles your last mode. !cope help shows these commands.");
        s.Announced = true;
    }

    private void HandleCommand(CCSPlayerController? player, CommandInfo cmd)
    {
        if (player == null || player.IsBot) return;
        var state = Get(player.Slot);
        if (cmd.ArgCount <= 2)
        {
            string arg = cmd.ArgCount == 2 ? cmd.GetArg(1) : "";
            if (!arg.Equals("help", StringComparison.OrdinalIgnoreCase)) state.Select(arg);
        }
        Help(player, state);
    }

    public override void Load(bool hotReload)
    {
        const string usage = "Movement HUD: live, recap, off, help";
        AddCommand("css_cope", usage, HandleCommand);
        if (Config.EnableCoachAlias) AddCommand("css_coach", usage, HandleCommand);
        RegisterListener<Listeners.OnClientDisconnect>(slot => players.Remove(slot));
        RegisterListener<Listeners.OnMapStart>(_ =>
        {
            matchEnded = false;
            players.Clear();
            ended = false;
            hud = null;
        });
        RegisterEventHandler<EventCsWinPanelMatch>((_, _) => EndMatch());
        RegisterEventHandler<EventEndmatchMapvoteSelectingMap>((_, _) => EndMatch());
        RegisterEventHandler<EventBeginNewMatch>((_, _) =>
        {
            matchEnded = ended = false;
            foreach (var s in players.Values) { s.Best = []; s.Reset(); }
            return HookResult.Continue;
        });
        RegisterEventHandler<EventRoundStart>((_, _) =>
        {
            if (matchEnded)
            {
                matchEnded = false;
                foreach (var s in players.Values) { s.Best = []; s.Reset(); }
            }
            ended = false;
            float freeze = ConVar.Find("mp_freezetime")?.GetPrimitiveValue<int>() ?? 0;
            foreach (var s in players.Values) s.BeginFreeze(Server.CurrentTime,freeze);
            EnsureHud();
            return HookResult.Continue;
        });
        RegisterEventHandler<EventRoundFreezeEnd>((_, _) =>
        {
            // A restart or a shortened freeze must never leave a card in live play.
            foreach (var s in players.Values)
                if (s.Recaps.Length > 0) s.Reset();
            return HookResult.Continue;
        });
        RegisterEventHandler<EventRoundEnd>((_, _) =>
        {
            if (matchEnded) return HookResult.Continue;
            ended = true;
            float freeze = ConVar.Find("mp_freezetime")?.GetPrimitiveValue<int>() ?? 0;
            float delay = ConVar.Find("mp_round_restart_delay")?.GetPrimitiveValue<float>() ?? 3;
            foreach (var s in players.Values) s.Finish(Server.CurrentTime,delay + PlayerCoach.ExtraTime(freeze));
            return HookResult.Continue;
        });
        RegisterEventHandler<EventPlayerHurt>((ev, _) =>
        {
            if (!ended && ev.DmgHealth > 0 && ev.Attacker is { IsValid: true } a &&
                ev.Userid is { IsValid: true } b && a.Slot != b.Slot && a.TeamNum != b.TeamNum)
            {
                foreach (var p in new[] {a,b})
                    if (players.TryGetValue(p.Slot, out var s) && s.Mode != CoachMode.Off)
                        s.History.Damage(Server.CurrentTime);
            }
            return HookResult.Continue;
        });

        RegisterEventHandler<EventPlayerConnectFull>((ev, _) =>
        {
            if (ev.Userid is { IsValid: true, IsBot: false } joining)
            {
                var generation = ++pending;
                var slot = joining.Slot;
                var state = Get(slot);
                AddTimer(1.6f, () =>
                {
                    if (generation == pending) Rebuild();
                    if (!state.Announced && players.GetValueOrDefault(slot) == state &&
                        Utilities.GetPlayerFromSlot(slot) is { IsValid: true } client) Help(client,state);
                }, CounterStrikeSharp.API.Modules.Timers.TimerFlags.STOP_ON_MAPCHANGE);
            }
            return HookResult.Continue;
        });
        AddCommand("css_coach_refresh", "Recreate graph on the server", (player, _) =>
        {
            if (player == null) Rebuild();
        });
        if (hotReload) Server.NextFrame(EnsureHud);
        RegisterEventHandler<EventPlayerSpawn>((ev, _) =>
        {
            if (ev.Userid is { IsValid: true, IsBot: false } p)
                Get(p.Slot).Live.ResetLife();
            return HookResult.Continue;
        });
        RegisterEventHandler<EventWeaponFire>((ev, _) =>
        {
            if (ev.Userid is { IsValid: true, IsBot: false } p &&
                !ended && players.TryGetValue(p.Slot, out var s) && s.Mode != CoachMode.Off &&
                Sample(p, s.Live, ev.Weapon) is Reading r)
            {
                if (s.Mode == CoachMode.Live)
                {
                    s.Live.Fire(r, Server.CurrentTime);
                    s.Graph.Shot = r;
                }
                s.History.Fire(Server.CurrentTime,r);
            }
            return HookResult.Continue;
        });

        RegisterListener<Listeners.OnTick>(Tick);
    }

    private static Reading? Sample(CCSPlayerController p, Session s, string? fired = null)
    {
        if (!p.PawnIsAlive || p.PlayerPawn.Value is not { IsValid: true } pawn ||
            pawn.WeaponServices?.ActiveWeapon.Value is not { IsValid: true } entity)
            return null;
        var gun = entity.As<CCSWeaponBase>();
        var data = gun.VData;
        if (data == null) return null;
        bool knife = entity.DesignerName.StartsWith("weapon_knife") || entity.DesignerName == "weapon_bayonet";
        if (knife && fired != null) return null;
        if (!knife && (data.MaxClip1 <= 0 || data.GearSlot is not (gear_slot_t.GEAR_SLOT_RIFLE or gear_slot_t.GEAR_SLOT_PISTOL)))
            return null;
        var name = entity.DesignerName;
        if (fired != null && name != fired && name != "weapon_" + fired) return null;
        if (s.Weapon != name)
        {
            s.ResetLife();
            s.Weapon = name;
        }
        var speeds = data.MaxSpeed.Values;
        int mode = (int)gun.WeaponMode == 1 ? 1 : 0;
        if (speeds.Length <= mode) return null;
        float limit = speeds[mode];
        var v = pawn.AbsVelocity;
        float speed = MathF.Sqrt(v.X * v.X + v.Y * v.Y);
        if (!(limit > 0) || !float.IsFinite(speed)) return null;
        return new Reading(speed, limit, (pawn.Flags & (uint)PlayerFlags.FL_ONGROUND) != 0);
    }

    private const string Layout = "panorama/layout/custom_game/strafe_coach.xml";
    private CCSCustomHudLayout? hud;
    private int pending;
    private void Rebuild()
    {
        if (hud is { IsValid: true }) hud.Remove();
        hud = null;
        Server.NextFrame(EnsureHud);
    }

    private void EnsureHud()
    {
        if (hud is { IsValid: true }) return;
        foreach (var s in players.Values) { s.Graph = new(); s.Shown = -1; }
        hud = Utilities.CreateEntityByName<CCSCustomHudLayout>("custom_hud_layout");
        if (hud == null) return;
        hud.StrLayout = Layout;
        hud.DispatchSpawn();
        Console.WriteLine($"Strafe Coach HUD ready: {hud.Index}");
    }

    public override void Unload(bool hotReload)
    {
        if (hud is { IsValid: true }) hud.Remove();
    }

    private void Tick()
    {
        if (hud is not { IsValid: true }) return;
        if (Server.TickCount % 16 == 0)
            foreach (var player in Utilities.GetPlayers())
                if (!player.IsBot && !player.IsHLTV && player.Connected == PlayerConnectedState.Connected)
                {
                    var state = Get(player.Slot);
                    if (!state.Announced && player.PawnIsAlive) Help(player,state);
                }

        foreach (var (slot, s) in players)
        {
            if (Utilities.GetPlayerFromSlot(slot) is not { IsValid: true } p) continue;
            var graph = s.Graph;
            if (matchEnded && s.Mode != CoachMode.Off)
            {
                graph.ShowBest(hud,p,s.Best);
                continue;
            }
            graph.HideBest(hud,p);
            if (s.Mode == CoachMode.Off) { graph.Hide(hud,p); continue; }
            s.Expire(Server.CurrentTime);
            if (ended || s.Recaps.Length > 0)
            {
                int i = s.HighlightAt(Server.CurrentTime);
                if (i < 0 && s.Mode == CoachMode.Live && graph.Visible) continue;
                if (i < 0 || i >= s.Recaps.Length) graph.Hide(hud,p);
                else if (s.Shown != i)
                {
                    graph.ShowSnapshot(hud,p,s.Recaps[i],i+1,s.Recaps.Length);
                    s.Shown = i;
                }
                continue;
            }
            if (Sample(p, s.Live) is not Reading r)
            {
                graph.Hide(hud,p);
                s.History.Flush();
                s.Live.ResetLife();
                continue;
            }
            if (Server.TickCount % 2 == 0) s.History.Sample(Server.CurrentTime,r);
            if (s.Mode == CoachMode.Recap)
            {
                graph.Hide(hud,p);
                continue;
            }
            s.Live.Update(r, Server.CurrentTime);
            if (Server.TickCount % 2 == 0) graph.Draw(hud,p,r,s.Live.Last);
        }
    }
}
