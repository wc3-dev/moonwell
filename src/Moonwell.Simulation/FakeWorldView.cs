using System.Collections.Generic;

namespace Moonwell
{
    /// <summary>The fake world's vision and fog, as IWorldView declares them.</summary>
    public sealed partial class FakeWorld
    {
        /// <summary>Whether the player sees the unit, as the case hid it or not.</summary>
        public bool Sees(player player, unit unit)
        {
            return Dummies.Sees(player, unit);
        }

        /// <summary>Whether the player sees a place: the first live vision of the player's in the order the game holds them (Moonwell makes the newest request first) that covers it says (visible, or fogged or masked), else it is seen.</summary>
        public bool SeesPlace(player player, float x, float y)
        {
            for (var i = 0; i < Visions.Count; i++)
            {
                var vision = Visions[i];
                if (vision.Ended || vision.Player != player)
                {
                    continue;
                }

                var inside = false;
                if (vision.Radius > 0f)
                {
                    inside = (x - vision.X) * (x - vision.X) + (y - vision.Y) * (y - vision.Y) <= vision.Radius * vision.Radius;
                }
                else
                {
                    inside = x >= vision.Left && x <= vision.Right && y >= vision.Bottom && y <= vision.Top;
                }

                if (inside)
                {
                    return vision.State == 0;
                }
            }

            return true;
        }

        /// <summary>A patch of vision, recorded "made".</summary>
        public fogmodifier SeeAround(player player, float x, float y)
        {
            return Dummies.Patch(player, x, y);
        }

        /// <summary>The patch ended, recorded "stopped".</summary>
        public void StopSeeing(fogmodifier patch)
        {
            Dummies.Unpatch(patch);
        }

        private readonly Dictionary<fogmodifier, FakeVision> visions = new Dictionary<fogmodifier, FakeVision>();

        /// <summary>A fog modifier over a circle.</summary>
        public fogmodifier MakeVision(player player, int state, float x, float y, float radius, bool overUnits)
        {
            return Vision(new FakeVision { Player = player, State = state, X = x, Y = y, Radius = radius, OverUnits = overUnits });
        }

        /// <summary>A fog modifier over a rect.</summary>
        public fogmodifier MakeVisionRect(player player, int state, float left, float bottom, float right, float top, bool overUnits)
        {
            return Vision(new FakeVision { Player = player, State = state, Left = left, Bottom = bottom, Right = right, Top = top, OverUnits = overUnits });
        }

        /// <summary>Ends a fog modifier; a second end fails the case.</summary>
        public void EndVision(fogmodifier vision)
        {
            Live(visions[vision].Ended, "fog modifier");
            visions[vision].Ended = true;
        }

        /// <summary>Whether the fog is on.</summary>
        public bool IsFogOn()
        {
            return FogOn;
        }

        /// <summary>Sets the fog.</summary>
        public void SetFogOn(bool on)
        {
            FogOn = on;
        }

        /// <summary>Whether the black mask is on.</summary>
        public bool IsBlackMaskOn()
        {
            return BlackMaskOn;
        }

        /// <summary>Sets the black mask.</summary>
        public void SetBlackMaskOn(bool on)
        {
            BlackMaskOn = on;
        }

        /// <summary>Records a ping at this machine.</summary>
        public void Ping(float x, float y, float seconds, int red, int green, int blue, bool flashy)
        {
            Pings.Add(new FakePing { X = x, Y = y, Seconds = seconds, Red = red, Green = green, Blue = blue, Flashy = flashy });
        }

        /// <summary>Records a pan at the game's own glide.</summary>
        public void PanCamera(player p, float x, float y)
        {
            CameraPans.Add(new FakeCameraPan { Player = p, X = x, Y = y });
            CameraPanned?.Invoke(p, x, y, 0f);
        }

        /// <summary>Records a pan over some seconds.</summary>
        public void PanCameraTimed(player p, float x, float y, float seconds)
        {
            CameraPans.Add(new FakeCameraPan { Player = p, X = x, Y = y, Timed = true, Seconds = seconds });
            CameraPanned?.Invoke(p, x, y, seconds);
        }

        /// <summary>A minimap icon at a place.</summary>
        public minimapicon MakeIcon(string path, float x, float y, int red, int green, int blue)
        {
            return Icon(new FakeIcon { Path = path, X = x, Y = y, Red = red, Green = green, Blue = blue });
        }

        /// <summary>A minimap icon on a unit.</summary>
        public minimapicon MakeIconOn(string path, unit unit, int red, int green, int blue)
        {
            return Icon(new FakeIcon { Path = path, Unit = unit, Red = red, Green = green, Blue = blue });
        }

        /// <summary>Shows or hides a minimap icon.</summary>
        public void ShowIcon(minimapicon icon, bool shown)
        {
            Live(icons[icon].Ended, "minimap icon");
            icons[icon].Shown = shown;
        }

        /// <summary>Removes a minimap icon; a second removal fails the case.</summary>
        public void EndIcon(minimapicon icon)
        {
            Live(icons[icon].Ended, "minimap icon");
            icons[icon].Ended = true;
        }

        private fogmodifier Vision(FakeVision fake)
        {
            var made = new fogmodifier();
            visions[made] = fake;
            Visions.Add(fake);
            return made;
        }

        /// <summary>Whether the player at this machine sees a unit: every unit not in Unseen.</summary>
        public bool LocalSees(unit unit)
        {
            return !Unseen.Contains(unit);
        }
    }
}
