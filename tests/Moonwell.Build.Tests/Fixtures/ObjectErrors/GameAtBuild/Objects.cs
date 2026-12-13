using Moonwell;
using Moonwell.Objects;

namespace GameAtBuild
{
    /// <summary>Picks the form a class's constructor runs: MOONWELL_TEST_GAME_AT_BUILD holds "form:kind", set by the test.</summary>
    public static class Probe
    {
        public static string? Nothing;

        public static string Form(string kind)
        {
            var asked = System.Environment.GetEnvironmentVariable("MOONWELL_TEST_GAME_AT_BUILD") ?? string.Empty;
            return asked.EndsWith(":" + kind, System.StringComparison.Ordinal) ? asked.Substring(0, asked.IndexOf(':')) : string.Empty;
        }

        public static void Keep(object value)
        {
        }
    }

    public sealed class GameMap : Map
    {
        public GameMap()
        {
            switch (Probe.Form("map"))
            {
                case "after": Game.Instance.After(1f, () => { }); break; // after map
                case "gold": Player.Get(0).Gold += 100; break; // gold map
                case "print": Game.Print("made"); break; // print map
                case "local": Probe.Keep(RealTime.LocalNow); break; // local map
                case "native": Natives.CreateTimer(); break; // native map
                case "null": Probe.Keep(Probe.Nothing!.Length); break; // null map
            }

            Components.Add(new Start());
        }
    }

    public sealed class Start : GameComponent
    {
        public Start()
        {
            switch (Probe.Form("gamecomponent"))
            {
                case "after": Game.Instance.After(1f, () => { }); break; // after gamecomponent
                case "gold": Player.Get(0).Gold += 100; break; // gold gamecomponent
                case "print": Game.Print("made"); break; // print gamecomponent
                case "local": Probe.Keep(RealTime.LocalNow); break; // local gamecomponent
                case "native": Natives.CreateTimer(); break; // native gamecomponent
                case "null": Probe.Keep(Probe.Nothing!.Length); break; // null gamecomponent
            }
        }
    }

    public sealed class Guard : Human.Units.Footman
    {
        public Guard()
        {
            switch (Probe.Form("unit"))
            {
                case "after": Game.Instance.After(1f, () => { }); break; // after unit
                case "gold": Player.Get(0).Gold += 100; break; // gold unit
                case "print": Game.Print("made"); break; // print unit
                case "local": Probe.Keep(RealTime.LocalNow); break; // local unit
                case "native": Natives.CreateTimer(); break; // native unit
                case "null": Probe.Keep(Probe.Nothing!.Length); break; // null unit
            }

            Components.Add(new Counter());
        }
    }

    public sealed class Counter : UnitComponent
    {
        public Counter()
        {
            switch (Probe.Form("unitcomponent"))
            {
                case "after": Game.Instance.After(1f, () => { }); break; // after unitcomponent
                case "gold": Player.Get(0).Gold += 100; break; // gold unitcomponent
                case "print": Game.Print("made"); break; // print unitcomponent
                case "local": Probe.Keep(RealTime.LocalNow); break; // local unitcomponent
                case "native": Natives.CreateTimer(); break; // native unitcomponent
                case "null": Probe.Keep(Probe.Nothing!.Length); break; // null unitcomponent
            }
        }
    }

    public sealed class Champion : Human.Units.Paladin
    {
        public Champion()
        {
            switch (Probe.Form("hero"))
            {
                case "after": Game.Instance.After(1f, () => { }); break; // after hero
                case "gold": Player.Get(0).Gold += 100; break; // gold hero
                case "print": Game.Print("made"); break; // print hero
                case "local": Probe.Keep(RealTime.LocalNow); break; // local hero
                case "native": Natives.CreateTimer(); break; // native hero
                case "null": Probe.Keep(Probe.Nothing!.Length); break; // null hero
            }
        }
    }

    public sealed class Claws : Items.ClawsOfAttack15
    {
        public Claws()
        {
            switch (Probe.Form("item"))
            {
                case "after": Game.Instance.After(1f, () => { }); break; // after item
                case "gold": Player.Get(0).Gold += 100; break; // gold item
                case "print": Game.Print("made"); break; // print item
                case "local": Probe.Keep(RealTime.LocalNow); break; // local item
                case "native": Natives.CreateTimer(); break; // native item
                case "null": Probe.Keep(Probe.Nothing!.Length); break; // null item
            }
        }
    }

    public sealed class Crate : Destructables.Barrel
    {
        public Crate()
        {
            switch (Probe.Form("destructable"))
            {
                case "after": Game.Instance.After(1f, () => { }); break; // after destructable
                case "gold": Player.Get(0).Gold += 100; break; // gold destructable
                case "print": Game.Print("made"); break; // print destructable
                case "local": Probe.Keep(RealTime.LocalNow); break; // local destructable
                case "native": Natives.CreateTimer(); break; // native destructable
                case "null": Probe.Keep(Probe.Nothing!.Length); break; // null destructable
            }
        }
    }

    public sealed class Shrine : Doodads.Altar
    {
        public Shrine()
        {
            switch (Probe.Form("doodad"))
            {
                case "after": Game.Instance.After(1f, () => { }); break; // after doodad
                case "gold": Player.Get(0).Gold += 100; break; // gold doodad
                case "print": Game.Print("made"); break; // print doodad
                case "local": Probe.Keep(RealTime.LocalNow); break; // local doodad
                case "native": Natives.CreateTimer(); break; // native doodad
                case "null": Probe.Keep(Probe.Nothing!.Length); break; // null doodad
            }
        }
    }

    public sealed class Bolt : Human.Abilities.StormBolt
    {
        public Bolt()
        {
            switch (Probe.Form("ability"))
            {
                case "after": Game.Instance.After(1f, () => { }); break; // after ability
                case "gold": Player.Get(0).Gold += 100; break; // gold ability
                case "print": Game.Print("made"); break; // print ability
                case "local": Probe.Keep(RealTime.LocalNow); break; // local ability
                case "native": Natives.CreateTimer(); break; // native ability
                case "null": Probe.Keep(Probe.Nothing!.Length); break; // null ability
            }
        }
    }

    public sealed class Aura : Human.Buffs.Avatar
    {
        public Aura()
        {
            switch (Probe.Form("buff"))
            {
                case "after": Game.Instance.After(1f, () => { }); break; // after buff
                case "gold": Player.Get(0).Gold += 100; break; // gold buff
                case "print": Game.Print("made"); break; // print buff
                case "local": Probe.Keep(RealTime.LocalNow); break; // local buff
                case "native": Natives.CreateTimer(); break; // native buff
                case "null": Probe.Keep(Probe.Nothing!.Length); break; // null buff
            }

            Default.TooltipExtended = "Avatar";
        }
    }

    public sealed class Pack : Human.Upgrades.Backpack
    {
        public Pack()
        {
            switch (Probe.Form("upgrade"))
            {
                case "after": Game.Instance.After(1f, () => { }); break; // after upgrade
                case "gold": Player.Get(0).Gold += 100; break; // gold upgrade
                case "print": Game.Print("made"); break; // print upgrade
                case "local": Probe.Keep(RealTime.LocalNow); break; // local upgrade
                case "native": Natives.CreateTimer(); break; // native upgrade
                case "null": Probe.Keep(Probe.Nothing!.Length); break; // null upgrade
            }
        }
    }
}
