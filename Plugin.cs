using CounterStrikeSharp.API;
using CounterStrikeSharp.API.Core;
using CounterStrikeSharp.API.Core.Attributes.Registration;
using CounterStrikeSharp.API.Modules.Admin;
using CounterStrikeSharp.API.Modules.Commands;
using CounterStrikeSharp.API.Modules.Entities.Constants;
using CounterStrikeSharp.API.Modules.Utils;

namespace RobertAim;

public class RobertAimPlugin : BasePlugin
{
    private uint roundRespawns = 0u;
    private CsTeam respawningTeam = CsTeam.None;

    private CsItem? primary = null;
    private CsItem? secondary = null;
    private CsItem? kevlar = null;

    private bool knife = true;

    public override string ModuleName => "RobertAim";

    public override string ModuleVersion => "0.0.1";

    public override void Load(bool hotReload)
    {
        Console.WriteLine("RobertAim loaded!");

        AddCommand("primary", "Decides the primary gun that players spawn with", this.OnPrimaryGunCommand);
        AddCommand("secondary", "Decides the seconary gun that players spawn with", this.OnSecondaryGunCommand);
        AddCommand("kevlar", "Decides the kevlar that players spawn with", this.OnKevlarCommand);
        AddCommand("knife", "Decides whether players have a knife", this.OnKnifeCommand);

        Server.ExecuteCommand("mp_ct_default_secondary none");
        Server.ExecuteCommand("mp_t_default_secondary none");
        Server.ExecuteCommand("mp_drop_knife_enable 1");
        Server.ExecuteCommand("sv_autobunnyhopping 1");
        Server.ExecuteCommand("sv_enablebunnyhopping 1");
        Server.ExecuteCommand("mp_freezetime 3");
        Server.ExecuteCommand("mp_free_armor 2");
        Server.ExecuteCommand("mp_round_restart_delay 3");
        Server.ExecuteCommand("bot_kick");
        Server.ExecuteCommand("mp_warmup_end");
    }

    [GameEventHandler]
    public HookResult OnPlayerConnected(EventPlayerConnectFull e, GameEventInfo info)
    {
        if (!(e.Userid?.IsValid ?? false))
        {
            return HookResult.Continue;
        }

        Server.PrintToChatAll($"Hi {e.Userid.PlayerName}!");
        return HookResult.Continue;
    }

    [GameEventHandler]
    public HookResult OnRoundStart(EventRoundStart e, GameEventInfo info)
    {
        this.respawningTeam = CsTeam.None;
        this.roundRespawns = 0u;

        var players = Utilities.GetPlayers();
        Span<uint> teamCounts = stackalloc uint[2];

        foreach (var player in players)
        {
            if (!player.IsValid || player.Team == CsTeam.None || player.Team == CsTeam.Spectator)
                continue;

            teamCounts[(int) player.Team - 2]++;
        }

        // One team is empty.
        if (Math.Min(teamCounts[0], teamCounts[1]) == 0u)
            return HookResult.Continue;

        var teamDiff = Math.Max(teamCounts[0], teamCounts[1]) - Math.Min(teamCounts[0], teamCounts[1]);
        this.roundRespawns = teamDiff;
        if (teamDiff != 0u)
        {
            this.respawningTeam = teamCounts[(int) CsTeam.Terrorist - 2] < teamCounts[(int) CsTeam.CounterTerrorist - 2]
                ? CsTeam.Terrorist
                : CsTeam.CounterTerrorist;
        }

        return HookResult.Continue;
    }

    [GameEventHandler]
    public HookResult OnPlayerDeath(EventPlayerDeath e, GameEventInfo info)
    {
        // Userid will give you a reference to a CCSPlayerController class.
        // Before accessing any of its fields, you must first check if the Userid
        // handle is actually valid, otherwise you may run into runtime exceptions.
        // See the documentation section on Referencing Players for details.
        if (!(e.Userid?.IsValid ?? false))
        {
            return HookResult.Continue;
        }

        if (e.Userid.Team != this.respawningTeam || this.roundRespawns == 0u)
            return HookResult.Continue;

        e.Userid.Respawn();
        this.roundRespawns--;

        Server.PrintToChatAll($"{e.Userid.PlayerName} got respawned due to team imbalance. ({this.roundRespawns} respawns left this round)");

        return HookResult.Continue;
    }

    [GameEventHandler]
    public HookResult OnPlayerSpawned(EventPlayerSpawn e, GameEventInfo info)
    {
        if (!(e.Userid?.IsValid ?? false))
        {
            return HookResult.Continue;
        }

        e.Userid.RemoveWeapons();
        e.Userid.RemoveItemBySlot(gear_slot_t.GEAR_SLOT_RIFLE);
        e.Userid.RemoveItemBySlot(gear_slot_t.GEAR_SLOT_PISTOL);
        e.Userid.RemoveItemBySlot(gear_slot_t.GEAR_SLOT_C4);
        e.Userid.RemoveItemByDesignerName("item_kevlar");
        e.Userid.RemoveItemByDesignerName("item_assaultsuit");

        if (this.primary != null)
            e.Userid.GiveNamedItem((CsItem) this.primary!);
        if (this.secondary != null)
            e.Userid.GiveNamedItem((CsItem) this.secondary!);
        if (this.kevlar != null)
            e.Userid.GiveNamedItem((CsItem) this.kevlar!);
        if (!this.knife)
            e.Userid.RemoveItemBySlot(gear_slot_t.GEAR_SLOT_KNIFE);

        return HookResult.Continue;
    }

    [GameEventHandler]
    public HookResult OnPlayerHurt(EventPlayerHurt e, GameEventInfo info)
    {
        // TODO: Write damage in the chat at the end of the round.
        return HookResult.Continue;
    }

    [RequiresPermissions("admin")]
    public void OnPrimaryGunCommand(CCSPlayerController? caller, CommandInfo info)
    {
        var gunArg = info.GetArg(1)?.ToLower() ?? "";

        gunArg = gunArg.Replace("-", "").Replace("_", "");

        switch (gunArg)
        {
            case "ak47":
            case "ak":
                this.primary = CsItem.AK47;
                break;

            case "m4a4":
            case "m4":
            case "laute":
            case "dielaute":
            case "a4":
                this.primary = CsItem.M4A4;
                break;

            case "m4a1":
            case "m4a1s":
            case "leise":
            case "dieleise":
            case "a1":
            case "silenced":
            case "m4silenced":
                this.primary = CsItem.M4A1S;
                break;

            case "awp":
            case "awe":
            case "sniper":
                this.primary = CsItem.AWP;
                break;

            case "scout":
            case "ssg":
            case "ssg08":
                this.primary = CsItem.SSG08;
                break;

            case "krieg":
            case "sg":
            case "sg553":
                this.primary = CsItem.SG553;
                break;

            case "aug":
            case "altundgrau":
                this.primary = CsItem.AUG;
                break;

            case "sawedoff":
            case "sawed":
                this.primary = CsItem.SawedOff;
                break;

            case "nova":
                this.primary = CsItem.Nova;
                break;

            case "xm":
            case "xm1014":
                this.primary = CsItem.XM1014;
                break;

            case "mag7":
            case "mag":
                this.primary = CsItem.MAG7;
                break;

            case "bizon":
            case "ppbizon":
                this.primary = CsItem.Bizon;
                break;

            case "mp9":
                this.primary = CsItem.MP9;
                break;

            case "mp5":
            case "mp5sd":
                this.primary = CsItem.MP5SD;
                break;

            case "mp7":
                this.primary = CsItem.MP7;
                break;

            case "tautosniper":
            case "autosnipert":
            case "g3sg1":
                this.primary = CsItem.AutoSniperT;
                break;

            case "ctautosniper":
            case "autosniperct":
            case "scar":
            case "scar20":
                this.primary = CsItem.AutoSniperCT;
                break;

            case "ump":
            case "ump45":
                this.primary = CsItem.UMP45;
                break;

            case "galil":
            case "galilar":
                this.primary = CsItem.Galil;
                break;

            case "famas":
                this.primary = CsItem.Famas;
                break;

            case "negev":
                this.primary = CsItem.Negev;
                break;

            case "M249":
                this.primary = CsItem.M249;
                break;

            case "mac":
            case "mac10":
                this.primary = CsItem.Mac10;
                break;

            default:
                this.primary = null;
                break;
        }

        var players = Utilities.GetPlayers();
        foreach (var player in players)
        {
            player.RemoveItemBySlot(gear_slot_t.GEAR_SLOT_RIFLE);
            if (this.primary != null)
                player.GiveNamedItem((CsItem) this.primary!);
        }
    }

    [RequiresPermissions("admin")]
    public void OnSecondaryGunCommand(CCSPlayerController? caller, CommandInfo info)
    {
        var gunArg = info.GetArg(1)?.ToLower() ?? "";

        gunArg = gunArg.Replace("-", "").Replace("_", "");

        switch (gunArg)
        {
            case "glock":
            case "glock18":
            case "g18":
                this.secondary = CsItem.Glock18;
                break;

            case "usp":
            case "usps":
            case "uspsilencer":
                this.secondary = CsItem.USPS;
                break;

            case "deserteagle":
            case "deagle":
                this.secondary = CsItem.DesertEagle;
                break;

            case "dualies":
            case "dualberettas":
            case "berettas":
                this.secondary = CsItem.DualBerettas;
                break;

            case "p2000":
            case "p2k":
                this.secondary = CsItem.P2000;
                break;

            case "p250":
                this.secondary = CsItem.P250;
                break;

            case "fiveseven":
            case "57":
            case "feff":
                this.secondary = CsItem.FiveSeven;
                break;

            case "revolver":
            case "r8revolver":
            case "r8":
                this.secondary = CsItem.Revolver;
                break;

            case "cz":
            case "cz75":
            case "cz75auto":
                this.secondary = CsItem.CZ75;
                break;

            case "tec9":
            case "tec":
                this.secondary = CsItem.Tec9;
                break;

            default:
                this.secondary = null;
                break;
        }


        var players = Utilities.GetPlayers();
        foreach (var player in players)
        {
            player.RemoveItemBySlot(gear_slot_t.GEAR_SLOT_PISTOL);
            if (this.secondary != null)
                player.GiveNamedItem((CsItem) this.secondary!);
        }
    }

    [RequiresPermissions("admin")]
    public void OnKevlarCommand(CCSPlayerController? caller, CommandInfo info)
    {
        var kevlarArg = info.GetArg(1)?.ToLower() ?? "";

        kevlarArg = kevlarArg.Replace("-", "").Replace("_", "");

        switch (kevlarArg)
        {
            case "vest":
            case "kevlar":
            case "armor":
            case "yes":
            case "1":
            case "true":
                this.kevlar = CsItem.Kevlar;
                Server.ExecuteCommand("mp_free_armor 1");
                break;

            case "helmet":
            case "helm":
            case "headkevlar":
            case "2":
            case "headarmor":
                this.kevlar = CsItem.KevlarHelmet;
                Server.ExecuteCommand("mp_free_armor 2");
                break;

            default:
                this.kevlar = null;
                Server.ExecuteCommand("mp_free_armor 0");
                break;
        }

        var players = Utilities.GetPlayers();
        foreach (var player in players)
        {
            player.RemoveItemByDesignerName("item_assaultsuit");
            player.RemoveItemByDesignerName("item_kevlar");
            if (this.kevlar != null)
                player.GiveNamedItem((CsItem) this.kevlar!);
        }
    }

    [RequiresPermissions("admin")]
    public void OnKnifeCommand(CCSPlayerController? caller, CommandInfo info)
    {
        var knifeArg = info.GetArg(1)?.ToLower() ?? "";

        knifeArg = knifeArg.Replace("-", "").Replace("_", "");

        switch (knifeArg)
        {
            case "true":
            case "ja":
            case "yes":
            case "1":
                this.knife = true;
                break;

            default:
                this.knife = false;
                break;
        }

        var players = Utilities.GetPlayers();
        foreach (var player in players)
        {
            if (this.knife)
                player.GiveNamedItem(CsItem.Knife);
            else
                player.RemoveItemBySlot(gear_slot_t.GEAR_SLOT_KNIFE);
        }
    }
}
