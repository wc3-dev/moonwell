#if !MOONWELL_LUA
using System;
using System.Collections.Generic;

namespace Moonwell.Build
{
    /// <summary>
    /// The base order each of a map's Channel classes gets when the map sets none (seen 12-13: two Channel abilities on one unit that
    /// share a base order cast only one of them, whichever order they are given). A class gets a string of its own from a pool of the
    /// game's order strings that took a point, a unit and a no-target order and cast once for each as a Channel's base order (3.0.1.24371,
    /// 12-13, 249 of 251 strings tried). The pool leaves out, as applied: "channel"; the toggles, every string that is another with "on" or
    /// "off" put after it and that other too (the state a unit switches, not a spell), including a pair with no plain member
    /// (manaflareon and manaflareoff); each "un..." pair (burrow and unburrow, magicdefense and magicundefense) and the couple and decouple
    /// pair; and the orders a building or a worker keeps for its own state (militia, standdown, battlestations, revive, awaken, townbellon and
    /// townbelloff), which a town hall or a peasant given a map's spell would meet. That leaves 157 of the 249. The build and the
    /// simulation both read this file, so a class has the same order in each.
    /// </summary>
    internal static class ChannelOrders
    {
        /// <summary>The pool, in the order the build's assignment looks it up.</summary>
        internal static readonly string[] Pool = new string[]
        {
            "acidbomb", "ambush", "animatedead", "antimagicshell", "attributemodskill", "autodispel", "avatar",
            "banish", "batteringram", "battleroar", "berserk", "blackarrow", "blink", "blizzard", "bloodlust",
            "breathoffire", "cannibalize", "carrionscarabs", "carrionswarm", "chainlightning", "challengingcall",
            "charm", "chemicalrage", "cleansingfire", "cloudoffog", "clusterrockets", "consecration", "controlmagic",
            "corrosivebreath", "creepdevour", "creepthunderbolt", "creepthunderclap", "cripple", "curse", "cyclone",
            "darkconversion", "darkritual", "darksummoning", "deathanddecay", "deathcoil", "deathpact", "detonate",
            "devour", "dispel", "doom", "drunkenhaze", "earthquake", "eattree", "elementalfury", "ensnare",
            "entangle", "entanglingroots", "evileye", "faeriefire", "fanofknives", "farsight", "flamestrike",
            "flare", "forceofnature", "forkedlightning", "freezingbreath", "frenzy", "frostarmor", "frostnova",
            "grabtree", "headsplitter", "heal", "healingspray", "healingward", "healingwave", "heroicchallenge",
            "heroicslash", "hex", "holybolt", "howlofterror", "impale", "incineratearrow", "inferno", "innerfire",
            "inspirecourage", "invisibility", "lightningshield", "locustswarm", "magicleash", "manaburn",
            "massteleport", "metamorphosis", "mindrot", "mirrorimage", "monsoon", "neutralspell", "parasite",
            "phaseshift", "poisonarrowstarg", "polymorph", "possession", "purge", "rainoffire", "raisedead",
            "rejuvination", "renew", "replenish", "replenishlife", "replenishmana", "restoration", "resurrection",
            "righteousfury", "roar", "sacrifice", "scout", "selfdestruct", "sentinel", "shadowstrike", "shockwave",
            "silence", "sleep", "slow", "soulburn", "soulpreservation", "spellshield", "spellsteal", "spiritlink",
            "spiritofvengeance", "spiritwolf", "stampede", "starfall", "stasistrap", "stomp", "summonfactory",
            "summongrizzly", "summonphoenix", "summonquillbeast", "summonwareagle", "sweepingstrike", "taunt",
            "thunderbolt", "thunderclap", "tornado", "tranquility", "transmute", "undeadvengeance", "unholyfrenzy",
            "unholyfrenzyaoe", "unstableconcoction", "unsummon", "valiantcharge", "vengeance", "volcano", "voodoo",
            "warcry", "ward", "waterelemental", "wateryminion", "web", "whirlwind", "windwalk", "witheringfire"
        };

        /// <summary>
        /// Gives each class a string of the pool, none of <paramref name="taken"/> (the orders the map sets and its stock abilities
        /// carry) and none to two classes while the pool lasts: a class starts at its name's hash and takes the next free string, the
        /// classes in name order, so the same class has the same string from build to build unless a class is added or removed that
        /// competed for it. A string an ability of a unit type of the map brings is passed over too (<paramref name="avoided"/>), unless
        /// the pool has no other. When the pool is out, a class takes the string at its hash and is listed in <paramref name="shared"/>.
        /// </summary>
        /// <param name="names">The full names of the classes that set no base order.</param>
        /// <param name="taken">The strings no class is given.</param>
        /// <param name="shared">The classes that share a string with another, as "Class (order)".</param>
        /// <param name="avoided">The strings of the abilities the map's unit types bring by themselves: left out too while the pool has another, and given before any class shares a string; null for none.</param>
        internal static Dictionary<string, string> Assign(IReadOnlyList<string> names, ISet<string> taken, List<string> shared, ISet<string>? avoided = null)
        {
            var sorted = new List<string>(names);
            sorted.Sort(StringComparer.Ordinal);
            var given = new Dictionary<string, string>(StringComparer.Ordinal);
            var used = new HashSet<string>(taken, StringComparer.OrdinalIgnoreCase);
            foreach (var name in sorted)
            {
                var start = (int)(Hash(name) % (uint)Pool.Length);
                string? found = null;
                for (var pass = 0; pass < 2 && found == null; pass++)
                {
                    for (var step = 0; step < Pool.Length && found == null; step++)
                    {
                        var candidate = Pool[(start + step) % Pool.Length];
                        if (!used.Contains(candidate) && (pass == 1 || avoided == null || !avoided.Contains(candidate)))
                        {
                            found = candidate;
                        }
                    }
                }

                if (found == null)
                {
                    found = Pool[start];
                    shared.Add(name + " (" + found + ")");
                }

                used.Add(found);
                given[name] = found;
            }

            return given;
        }

        // FNV-1a over the name's characters: the same on every machine and run.
        private static uint Hash(string name)
        {
            var hash = 2166136261u;
            foreach (var letter in name)
            {
                hash = (hash ^ letter) * 16777619u;
            }

            return hash;
        }
    }
}
#endif
