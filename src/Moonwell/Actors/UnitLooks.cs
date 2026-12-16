using System.Collections.Generic;

namespace Moonwell
{
    public partial class Unit
    {
        /// <summary>The scale last read or set.</summary>
        internal float lastScale = 1.0f;

        /// <summary>Whether the scale has been read or set, so that lastScale holds it.</summary>
        internal bool scaleKnown;

        /// <summary>Whether code set the scale (the setter), not only read it: a pooled unit is given the scale of its type on the machine again only then.</summary>
        internal bool scaleSet;

        /// <summary>The speed AnimationSpeed last set; the game keeps none to read.</summary>
        internal float animationSpeed = 1.0f;

        /// <summary>The size of the unit's model as a factor of its normal size, set on all three axes (SetUnitScale). Until it is set, outside Local.For it reads the scale of the unit's type as Moonwell's data holds it (<c>TypeDefault.Scale</c>: the declared class's, else the standard type's Reforged value, 0.8 for a footman, or its Classic value, 1.0, where the map's <c>StockAssets</c> is Classic and the build writes the Classic model, and 1 where the map has no such data), the same on every machine, and keeps it as the unit's own value; inside Local.For it reads the scale the game gives this machine, which a type's can differ by graphics mode (a footman's is 1.0 in Classic graphics), and keeps nothing. So <c>Scale *= 1.5</c> gives every machine the same number. Once set, both read the value set. Once the game has removed the unit, the last value read or set, and setting does nothing. In a declared class's constructor, the scale every unit of the class starts with (usca); on a default object, its type's.</summary>
        [LocalSafe]
        public float Scale
        {
            get
            {
                if (Handle == null)
                {
                    return lastScale;
                }

                if (IsGone || scaleKnown)
                {
                    CheckKept(Kept.Scale, nameof(Scale));
                    return lastScale;
                }

                if (Local.Depth > 0)
                {
                    var now = Runtime.World.ScaleOf(Handle);
                    if (now == 0.0f && RemovedByGame())
                    {
                        CheckKept(Kept.Scale, nameof(Scale));
                        return lastScale;
                    }

                    return now;
                }

                // The data's value, which no machine's graphics mode changes; 1 for a type the data holds no scale of (every type in a map without Moonwell.Objects).
                var declared = TypeDefault.Scale;
                lastScale = declared > 0.0f ? declared : 1.0f;
                Keep(Kept.Scale);
                scaleKnown = true;
                return lastScale;
            }

            set
            {
                if (Handle == null)
                {
                    return;
                }

                if (InGame())
                {
                    lastScale = value;
                    Keep(Kept.Scale);
                    scaleKnown = true;
                    scaleSet = true;
                    Runtime.World.ScaleUnit(Handle, value);
                }
            }
        }

        /// <summary>Puts an effect of a model on the unit, at an attachment point of its model (AttachPoint.Overhead, or any text the game takes), in a scope, and returns it. It follows the unit, stays over its corpse after a death, and ends when the scope ends or the unit ends, whichever is first; at a point the model lacks the game draws nothing. Given shownTo, only that player sees it. On a unit that is gone it ends at once and the game is not asked to make it.</summary>
        public SpecialEffect AddEffect(string model, string point, Scope scope, Player? shownTo = null)
        {
            return SpecialEffect.On(this, model, point, scope, shownTo);
        }

        /// <summary>Puts an icon of a model (MinimapIcon.Boss, or any model path) on the minimap at the unit, in a colour, in a scope, and returns it. It follows the unit and ends when the scope ends or the unit ends, whichever is first. Given shownTo, only that player sees it. On a unit that is gone it ends at once and the game is not asked to make it.</summary>
        public MinimapIcon AddMinimapIcon(string path, Color color, Scope scope, Player? shownTo = null)
        {
            return MinimapIcon.On(this, path, color, scope, shownTo);
        }

        /// <summary>Plays an effect of a model once on the unit, at an attachment point of its model: it is made and ended at once, so its death animation plays. Given shownTo, only that player sees it. Does nothing once the unit is gone.</summary>
        public void PlayEffectOnce(string model, string point, Player? shownTo = null)
        {
            SpecialEffect.PlayOnceOn(this, model, point, shownTo);
        }

        /// <summary>Puts a text over the unit, above its health bar, in a scope, and returns it. It follows the unit, stays over its corpse after a death, shows only to the players who see the unit, and ends when the scope ends or the unit ends, whichever is first. Given shownTo, only that player sees it. On a unit that is gone it ends at once and the game is not asked to make it.</summary>
        public FloatingText AddText(string text, Scope scope, Player? shownTo = null)
        {
            return FloatingText.On(this, text, scope, shownTo);
        }

        /// <summary>Plays a text once over the unit, as a damage number: it starts above the health bar, rises 64 a second, lasts 2 s and fades over the last 1, shown only to the players who see the unit when it is made. Given shownTo, only that player sees it. Does nothing once the unit is gone.</summary>
        public void PopText(string text, Color? color = null, Player? shownTo = null)
        {
            FloatingText.PopOn(this, text, color, shownTo);
        }

        /// <summary>Puts a looping 3D sound on the unit, in a scope, and returns it. It follows the unit, and ends, fading over its FadeOut, when the scope ends or the unit ends, whichever is first. Given heardBy, only that player hears it. On a unit that is gone it ends at once and the game is not asked to make it.</summary>
        public Sound AddSound(string path, Scope scope, Player? heardBy = null)
        {
            return Sound.On(this, path, scope, heardBy);
        }

        /// <summary>Plays a 3D sound once on the unit, which it follows; volume is 0 to 100. Given heardBy, only that player hears it. Does nothing once the unit is gone.</summary>
        public void PlaySound(string path, Player? heardBy = null, float volume = 100.0f)
        {
            Sound.PlayOn(this, path, heardBy, volume);
        }

        /// <summary>Lists an effect, text or sound on the unit, which ends it when the unit ends.</summary>
        internal void Attach(Scoped thing)
        {
            if (attached == null)
            {
                attached = new List<Scoped>();
            }

            attached.Add(thing);
        }

        /// <summary>Takes an ended effect, text or sound off the unit's list.</summary>
        internal void Detach(Scoped thing)
        {
            if (attached != null)
            {
                attached.Remove(thing);
            }
        }

        /// <summary>Tints the unit's model (SetUnitVertexColor); each value is clamped to 0-255, and an alpha of 0 makes the unit and its shadow invisible, though its selection circle and health bar still show. The game keeps no tint to read back. Does nothing once the unit is gone.</summary>
        public void Tint(int red, int green, int blue, int alpha = 255)
        {
            if (InGame())
            {
                UnitPool.Refuse(this, "Tint");
                Runtime.World.TintUnit(Handle, Clamp(red), Clamp(green), Clamp(blue), Clamp(alpha));
            }
        }

        /// <summary>Draws the model's team-coloured parts in a player colour (SetUnitColor), whoever owns the unit: <c>unit.SetTeamColor(PlayerColor.Blue)</c>. The game keeps no colour to read back. A new <see cref="Owner"/> and a set of the owner's <see cref="Player.Color"/> give the unit that player's colour again. Does nothing once the unit is gone.</summary>
        public void SetTeamColor(PlayerColor color)
        {
            if (InGame())
            {
                Runtime.World.SetUnitTeamColor(Handle, (int)color);
            }
        }

        private static int Clamp(int value)
        {
            return value < 0 ? 0 : value > 255 ? 255 : value;
        }

        /// <summary>Tints the unit's model in a colour, its alpha included; as Tint(red, green, blue, alpha).</summary>
        public void Tint(Color color)
        {
            Tint(color.R, color.G, color.B, color.A);
        }

        /// <summary>Plays an animation of the unit's model by name (SetUnitAnimation): Animation.Attack, or any name the model has with its tags ("attack slam"); a name the model lacks plays its stand. It plays once, then an idle unit stands; a walking unit keeps walking and only stutters. A name picks no variant ("attack 2" is any attack): PlayAnimation(index) does (seen 11-06). Does nothing once the unit is gone.</summary>
        public void PlayAnimation(string name)
        {
            if (InGame())
            {
                Runtime.World.AnimateUnit(Handle, name, false);
            }
        }

        /// <summary>Plays an animation of the unit's model by its index in the model, from 0 (SetUnitAnimationByIndex): the one way to pick a variant, such as the second attack. Indices differ between models. Does nothing once the unit is gone.</summary>
        public void PlayAnimation(int index)
        {
            if (InGame())
            {
                Runtime.World.AnimateUnitByIndex(Handle, index);
            }
        }

        /// <summary>Queues an animation of the unit's model by name, to play after the one playing, a stand's loop included (QueueUnitAnimation, seen 11-06). Does nothing once the unit is gone.</summary>
        public void QueueAnimation(string name)
        {
            if (InGame())
            {
                Runtime.World.AnimateUnit(Handle, name, true);
            }
        }

        /// <summary>The speed of the unit's animations as a factor of the model's own (SetUnitTimeScale): 0.25 plays them at a quarter, 0 holds the unit still mid-animation (seen 11-06). It reads what was set, 1 unless set, as the game keeps none to read. Once the unit is gone, setting does nothing.</summary>
        [LocalSafe]
        public float AnimationSpeed
        {
            get
            {
                return animationSpeed;
            }

            set
            {
                if (InGame())
                {
                    animationSpeed = value;
                    UnitPool.Refuse(this, "AnimationSpeed");
                    Runtime.World.SetUnitAnimationSpeed(Handle, value);
                }
            }
        }

        /// <summary>Adds a tag to the unit's animations (AddUnitAnimationProperties): AnimationTag.Defend, or any the game takes ("upgrade first"). The unit plays its animations with the tag, a standing footman with Defend its shield raised, until RemoveAnimationTag (seen 11-06). Does nothing once the unit is gone.</summary>
        public void AddAnimationTag(string tag)
        {
            if (InGame())
            {
                UnitPool.Refuse(this, "AddAnimationTag");
                Runtime.World.TagUnitAnimation(Handle, tag, true);
            }
        }

        /// <summary>Removes a tag AddAnimationTag added. Does nothing once the unit is gone.</summary>
        public void RemoveAnimationTag(string tag)
        {
            if (InGame())
            {
                UnitPool.Refuse(this, "RemoveAnimationTag");
                Runtime.World.TagUnitAnimation(Handle, tag, false);
            }
        }
    }
}
