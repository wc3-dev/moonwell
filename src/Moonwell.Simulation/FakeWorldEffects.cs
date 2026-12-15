using System.Collections.Generic;

namespace Moonwell
{
    /// <summary>The fake world's effects, as IWorldEffects declares them.</summary>
    public sealed partial class FakeWorld
    {
        /// <summary>Makes an effect of a model at a place, on the ground there.</summary>
        public effect MakeEffect(string model, float x, float y)
        {
            var made = new effect();
            var fake = new FakeEffect { Model = model, X = x, Y = y, Z = Ground(x, y) };
            effects[made] = fake;
            Effects.Add(fake);
            return made;
        }

        /// <summary>Makes an effect of a model on a unit, at an attachment point, where the unit is.</summary>
        public effect MakeEffectOn(string model, unit unit, string point)
        {
            var made = new effect();
            var fake = new FakeEffect { Model = model, Unit = unit, Point = point, X = UnitX(unit), Y = UnitY(unit) };
            effects[made] = fake;
            Effects.Add(fake);
            return made;
        }

        /// <summary>Moves an effect to a place and an absolute height, and counts the moves.</summary>
        public void PlaceEffect(effect fx, float x, float y, float z)
        {
            var fake = Live(fx);
            fake.Places++;
            fake.X = x;
            fake.Y = y;
            fake.Z = z;
        }

        /// <summary>Turns an effect, in radians.</summary>
        public void TurnEffect(effect fx, float yaw, float pitch, float roll)
        {
            var fake = Live(fx);
            fake.Yaw = yaw;
            fake.Pitch = pitch;
            fake.Roll = roll;
        }

        /// <summary>Scales an effect.</summary>
        public void ScaleEffect(effect fx, float scale)
        {
            Live(fx).Scale = scale;
        }

        /// <summary>Tints an effect: its red, green, blue and alpha.</summary>
        public void TintEffect(effect fx, int red, int green, int blue, int alpha)
        {
            Live(fx).Tint = new int[] { red, green, blue, alpha };
        }

        /// <summary>Draws an effect's team-coloured parts in a player's colour.</summary>
        public void SetEffectTeamColor(effect fx, player player)
        {
            Live(fx).TeamColor = player;
        }

        /// <summary>Plays an animation of an effect by name, or queues it.</summary>
        public void AnimateEffect(effect fx, string name, bool queued)
        {
            Live(fx).Animations.Add(queued ? "queue " + name : name);
        }

        /// <summary>Plays an animation of an effect by its kind.</summary>
        public void AnimateEffectByType(effect fx, int type)
        {
            Live(fx).Animations.Add("type " + type);
        }

        /// <summary>Adds a sub-animation to an effect, or removes it.</summary>
        public void SetEffectSubAnimation(effect fx, int subAnimation, bool on)
        {
            var held = Live(fx).SubAnimations;
            held.Remove(subAnimation);
            if (on)
            {
                held.Add(subAnimation);
            }
        }

        /// <summary>Removes every sub-animation of an effect.</summary>
        public void ClearEffectSubAnimations(effect fx)
        {
            Live(fx).SubAnimations.Clear();
        }

        /// <summary>Sets the speed of an effect's animations.</summary>
        public void SetEffectSpeed(effect fx, float speed)
        {
            Live(fx).Speed = speed;
        }

        /// <summary>Ends an effect, with its death or at once; a second end fails the case.</summary>
        public void EndEffect(effect fx, bool playDeath)
        {
            var fake = Live(fx);
            fake.Ends++;
            fake.Ended = true;
            fake.Death = playDeath;
        }

        /// <summary>The ground's height at a place, from Ground, and counts the read.</summary>
        public float GroundZ(float x, float y)
        {
            GroundReads++;
            return Ground(x, y);
        }

        private readonly Dictionary<weathereffect, FakeWeather> weathers = new Dictionary<weathereffect, FakeWeather>();

        private readonly Dictionary<lightning, FakeBolt> bolts = new Dictionary<lightning, FakeBolt>();

        private readonly Dictionary<image, FakeImage> images = new Dictionary<image, FakeImage>();

        /// <summary>The world's bounds as set, -4096 to 4096 both ways until then.</summary>
        private float[] worldBounds = new float[] { -4096f, -4096f, 4096f, 4096f };

        /// <summary>The camera bounds the map's script sets, as the left, bottom, right and top edge, which a simulation of a built map takes from the build; null when it has none, and the camera is held in the world less the game's margins.</summary>
        public float[]? MapCameraBounds { get; set; }

        /// <summary>The world's bounds: the left, bottom, right and top edge, -4096 to 4096 both ways unless a start gave the map's own (a simulation of a map takes them from the map's last build, or from StartOptions).</summary>
        public float[] WorldBounds()
        {
            return new float[] { worldBounds[0], worldBounds[1], worldBounds[2], worldBounds[3] };
        }

        /// <summary>Sets the world's bounds, which the input world, the interactions, the physics and the ground read when they are installed: set it before the start of what reads them.</summary>
        public void SetWorldBounds(float minX, float minY, float maxX, float maxY)
        {
            worldBounds = new float[] { minX, minY, maxX, maxY };
        }

        /// <summary>A weather effect over a rect, off.</summary>
        public weathereffect MakeWeather(string kind, float left, float bottom, float right, float top)
        {
            var made = new weathereffect();
            var fake = new FakeWeather { Kind = kind, Left = left, Bottom = bottom, Right = right, Top = top };
            weathers[made] = fake;
            Weathers.Add(fake);
            return made;
        }

        /// <summary>Turns a weather effect on or off.</summary>
        public void ShowWeather(weathereffect weather, bool shown)
        {
            Live(weathers[weather].Ended, "weather");
            weathers[weather].Shown = shown;
        }

        /// <summary>Removes a weather effect; a second removal fails the case.</summary>
        public void EndWeather(weathereffect weather)
        {
            Live(weathers[weather].Ended, "weather");
            weathers[weather].Ended = true;
        }

        /// <summary>A lightning between two points.</summary>
        public lightning MakeLightning(string kind, float x1, float y1, float z1, float x2, float y2, float z2)
        {
            var made = new lightning();
            var fake = new FakeBolt { Kind = kind, X1 = x1, Y1 = y1, Z1 = z1, X2 = x2, Y2 = y2, Z2 = z2 };
            bolts[made] = fake;
            Bolts.Add(fake);
            return made;
        }

        /// <summary>Moves a lightning, and counts the moves.</summary>
        public void MoveBolt(lightning bolt, float x1, float y1, float z1, float x2, float y2, float z2)
        {
            var fake = bolts[bolt];
            Live(fake.Ended, "lightning");
            fake.Moves++;
            fake.X1 = x1;
            fake.Y1 = y1;
            fake.Z1 = z1;
            fake.X2 = x2;
            fake.Y2 = y2;
            fake.Z2 = z2;
        }

        /// <summary>Sets a lightning's colour, as this machine is asked to; a removed one fails the case.</summary>
        public bool ColourBolt(lightning bolt, float red, float green, float blue, float alpha)
        {
            var fake = bolts[bolt];
            Live(fake.Ended, "lightning");
            fake.Red = red;
            fake.Green = green;
            fake.Blue = blue;
            fake.Alpha = alpha;
            fake.Colourings++;
            return true;
        }

        /// <summary>A ground image, hidden as the game makes it; a size below 0 fails the case, as the runtime refuses it.</summary>
        public image MakeImage(string file, float left, float bottom, float width, float height, int layer)
        {
            if (width < 0f || height < 0f)
            {
                throw new ExpectationFailed("the runtime asked for an image of a size of " + width + " by " + height + ", below 0");
            }

            var made = new image();
            var fake = new FakeImage { Texture = file, Left = left, Bottom = bottom, Width = width, Height = height, Layer = layer };
            images[made] = fake;
            Images.Add(fake);
            return made;
        }

        /// <summary>Moves an image, and counts the moves.</summary>
        public void PlaceImage(image image, float left, float bottom)
        {
            var fake = images[image];
            Live(fake.Ended, "image");
            fake.Left = left;
            fake.Bottom = bottom;
            fake.Moves++;
        }

        /// <summary>Shows or hides an image at this machine.</summary>
        public void ImageShown(image image, bool shown)
        {
            Live(images[image].Ended, "image");
            images[image].Shown = shown;
        }

        /// <summary>Colours an image, and counts the colourings.</summary>
        public void ColourImage(image image, int red, int green, int blue, int alpha)
        {
            var fake = images[image];
            Live(fake.Ended, "image");
            fake.Red = red;
            fake.Green = green;
            fake.Blue = blue;
            fake.Alpha = alpha;
            fake.Colourings++;
        }

        /// <summary>Sets an image's type.</summary>
        public void SetImageLayer(image image, int layer)
        {
            Live(images[image].Ended, "image");
            images[image].Layer = layer;
        }

        /// <summary>Sets whether an image is drawn out of sight too.</summary>
        public void ImageRenderAlways(image image, bool always)
        {
            Live(images[image].Ended, "image");
            images[image].RenderAlways = always;
        }

        /// <summary>Sets whether an image is drawn above the water.</summary>
        public void ImageAboveWater(image image, bool above)
        {
            Live(images[image].Ended, "image");
            images[image].AboveWater = above;
        }

        /// <summary>Destroys an image; a second destruction fails the case.</summary>
        public void EndImage(image image)
        {
            Live(images[image].Ended, "image");
            images[image].Ended = true;
        }

        /// <summary>Removes a lightning; a second removal fails the case.</summary>
        public void EndLightning(lightning bolt)
        {
            Live(bolts[bolt].Ended, "lightning");
            bolts[bolt].Ended = true;
        }

        /// <summary>Makes a text that stays until it is ended.</summary>
        public texttag MakeText()
        {
            var made = new texttag();
            var fake = new FakeText();
            texts[made] = fake;
            Texts.Add(fake);
            return made;
        }

        /// <summary>Writes a text's words and height.</summary>
        public void WriteText(texttag text, string words, float height)
        {
            var fake = LiveText(text);
            fake.Words = words;
            fake.LetterHeight = height;
        }

        /// <summary>Puts a text at a place and counts it.</summary>
        public void PlaceText(texttag text, float x, float y, float height)
        {
            var fake = LiveText(text);
            fake.Over = null;
            fake.X = x;
            fake.Y = y;
            fake.Height = height;
            fake.Places++;
        }

        /// <summary>Puts a text over a unit, where the unit is, and counts it.</summary>
        public void PlaceTextOver(texttag text, unit unit, float height)
        {
            var fake = LiveText(text);
            fake.Over = unit;
            fake.X = UnitX(unit);
            fake.Y = UnitY(unit);
            fake.Height = height;
            fake.Places++;
        }

        /// <summary>Colours a text and counts it.</summary>
        public void ColorText(texttag text, int red, int green, int blue, int alpha)
        {
            var fake = LiveText(text);
            fake.Color = new int[] { red, green, blue, alpha };
            fake.Colors++;
        }

        /// <summary>Sets a text's velocity.</summary>
        public void DriftText(texttag text, float xVelocity, float yVelocity)
        {
            var fake = LiveText(text);
            fake.XVelocity = xVelocity;
            fake.YVelocity = yVelocity;
        }

        /// <summary>Shows or hides a text.</summary>
        public void ShowText(texttag text, bool shown)
        {
            LiveText(text).Shown = shown;
        }

        /// <summary>Ends a text; a second end fails the case.</summary>
        public void EndText(texttag text)
        {
            LiveText(text).Ended = true;
        }

        /// <summary>The fake behind a text handle; the runtime asking anything of a text it has ended fails the case, as the game gives its id to the next.</summary>
        private FakeText LiveText(texttag text)
        {
            var fake = texts[text];
            if (fake.Ended)
            {
                throw new ExpectationFailed("the runtime asked the game about a text it had ended");
            }

            return fake;
        }
    }
}
