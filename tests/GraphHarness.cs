// Exercise the real renderer against an in-memory per-player HUD.
namespace CounterStrikeSharp.API.Modules.Extensions { internal class Stub {} }
namespace CounterStrikeSharp.API.Core
{
    internal sealed class CCSPlayerController {}
    internal sealed class CCSCustomHudLayout
    {
        public readonly HashSet<(string,string)> Active = new();
        public readonly Dictionary<string,string> Text = new();
        public void SetHasClassForPlayer(CCSPlayerController p,string id,string name,bool on)
        {
            if (on) Active.Add((id,name));
            else Active.Remove((id,name));
        }
        public void SetDialogVariableStringForPlayer(CCSPlayerController p,string id,string key,string text)
            => Text[id] = text;
    }
}
