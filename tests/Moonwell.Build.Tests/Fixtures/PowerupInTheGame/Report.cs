using System.Collections.Generic;
using Moonwell;

namespace PowerupInTheGame
{
    /// <summary>A unit component that notes the pick-up reaction it hears.</summary>
    public sealed class Heard : UnitComponent
    {
        /// <summary>The type id of the item last picked up, or 0.</summary>
        public static int TypeId;

        public override void OnItemPickedUp(Item pickedItem)
        {
            TypeId = pickedItem.TypeId;
        }
    }

    /// <summary>Gives a hero a Tome of Agility, which crashed the game while the runtime asked whether the used-up item was in a bag, and writes what it saw.</summary>
    public sealed class Report : GameComponent
    {
        /// <summary>The run's file in CustomMapData.</summary>
        public const string File = "MoonwellTests\\PowerupInTheGame.txt";

        private static readonly List<string> Lines = new List<string>();

        public override void OnGameStart()
        {
            Keep("started");
            var tome = ObjectTypes.FourCC("tdex");
            var hero = Unit.Create(ObjectTypes.FourCC("Hpal"), Player.One, 0f, 0f, Game.Instance);
            hero.Add(new Heard());
            var before = Natives.GetHeroAgi(hero.Handle, false);
            // The native call the game crashed in: the pick-up event runs inside it.
            var item = Natives.UnitAddItemById(hero.Handle, tome);
            var after = Natives.GetHeroAgi(hero.Handle, false);
            Keep("survived");
            Keep("agility rose = " + (after > before));
            Keep("heard pick-up = " + (Heard.TypeId == tome));
            Keep("hero holds it = " + Natives.UnitHasItem(hero.Handle, item));
            Keep("-- run over");
        }

        private static void Keep(string line)
        {
            Lines.Add(line);
            Natives.PreloadGenClear();
            Natives.PreloadGenStart();
            for (var i = 0; i < Lines.Count; i++)
            {
                Natives.Preload("\")\n" + Lines[i] + "\n//");
            }

            Natives.PreloadGenEnd(File);
        }
    }
}
