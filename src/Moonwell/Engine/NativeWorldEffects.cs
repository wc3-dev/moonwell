namespace Moonwell.Engine
{
    internal sealed partial class NativeWorld
    {
        /// <summary>The location GroundZ reads the ground through; made on the first read.</summary>
        private location? spot;

        /// <summary>Makes an effect of a model at a place, on the ground there: AddSpecialEffect.</summary>
        public effect MakeEffect(string model, float x, float y)
        {
            return Natives.AddSpecialEffect(model, x, y);
        }

        /// <summary>Makes an effect of a model on a unit, at an attachment point: AddSpecialEffectTarget.</summary>
        public effect MakeEffectOn(string model, unit unit, string point)
        {
            return Natives.AddSpecialEffectTarget(model, unit, point);
        }

        /// <summary>Moves an effect to a place and an absolute height: BlzSetSpecialEffectPosition.</summary>
        public void PlaceEffect(effect fx, float x, float y, float z)
        {
            Natives.BlzSetSpecialEffectPosition(fx, x, y, z);
        }

        /// <summary>Turns an effect, in radians: BlzSetSpecialEffectOrientation.</summary>
        public void TurnEffect(effect fx, float yaw, float pitch, float roll)
        {
            Natives.BlzSetSpecialEffectOrientation(fx, yaw, pitch, roll);
        }

        /// <summary>Scales an effect: BlzSetSpecialEffectScale.</summary>
        public void ScaleEffect(effect fx, float scale)
        {
            Natives.BlzSetSpecialEffectScale(fx, scale);
        }

        /// <summary>Tints an effect: BlzSetSpecialEffectColor and BlzSetSpecialEffectAlpha.</summary>
        public void TintEffect(effect fx, int red, int green, int blue, int alpha)
        {
            Natives.BlzSetSpecialEffectColor(fx, red, green, blue);
            Natives.BlzSetSpecialEffectAlpha(fx, alpha);
        }

        /// <summary>Draws an effect's team-coloured parts in a player's colour: BlzSetSpecialEffectColorByPlayer.</summary>
        public void SetEffectTeamColor(effect fx, player player)
        {
            Natives.BlzSetSpecialEffectColorByPlayer(fx, player);
        }

        /// <summary>Plays an animation of an effect by name, BlzSetSpecialEffectAnimation, or queues it, BlzQueueSpecialEffectAnimation.</summary>
        public void AnimateEffect(effect fx, string name, bool queued)
        {
            if (queued)
            {
                Natives.BlzQueueSpecialEffectAnimation(fx, name);
            }
            else
            {
                Natives.BlzSetSpecialEffectAnimation(fx, name);
            }
        }

        /// <summary>Plays an animation of an effect by its kind: BlzPlaySpecialEffect.</summary>
        public void AnimateEffectByType(effect fx, int type)
        {
            Natives.BlzPlaySpecialEffect(fx, Natives.ConvertAnimType(type));
        }

        /// <summary>Adds a sub-animation to an effect, BlzSpecialEffectAddSubAnimation, or removes it, BlzSpecialEffectRemoveSubAnimation.</summary>
        public void SetEffectSubAnimation(effect fx, int subAnimation, bool on)
        {
            if (on)
            {
                Natives.BlzSpecialEffectAddSubAnimation(fx, Natives.ConvertSubAnimType(subAnimation));
            }
            else
            {
                Natives.BlzSpecialEffectRemoveSubAnimation(fx, Natives.ConvertSubAnimType(subAnimation));
            }
        }

        /// <summary>Removes every sub-animation of an effect: BlzSpecialEffectClearSubAnimations.</summary>
        public void ClearEffectSubAnimations(effect fx)
        {
            Natives.BlzSpecialEffectClearSubAnimations(fx);
        }

        /// <summary>Sets the speed of an effect's animations: BlzSetSpecialEffectTimeScale.</summary>
        public void SetEffectSpeed(effect fx, float speed)
        {
            Natives.BlzSetSpecialEffectTimeScale(fx, speed);
        }

        /// <summary>Ends an effect: DestroyEffect, which plays its death animation, or BlzRemoveEffect, which removes it at once.</summary>
        public void EndEffect(effect fx, bool playDeath)
        {
            if (playDeath)
            {
                Natives.DestroyEffect(fx);
            }
            else
            {
                Natives.BlzRemoveEffect(fx);
            }
        }

        /// <summary>The ground's height at a place, on this machine: GetLocationZ through one location, made on the first read.</summary>
        public float GroundZ(float x, float y)
        {
            if (spot == null)
            {
                spot = Natives.Location(x, y);
            }
            else
            {
                Natives.MoveLocation(spot, x, y);
            }

            return Natives.GetLocationZ(spot);
        }

        /// <summary>GetWorldBounds' edges, read from the rect made once at the start, so the read makes no handle.</summary>
        public float[] WorldBounds()
        {
            return new float[] { Natives.GetRectMinX(bounds), Natives.GetRectMinY(bounds), Natives.GetRectMaxX(bounds), Natives.GetRectMaxY(bounds) };
        }

        /// <summary>AddWeatherEffect over a rect made for it and removed after; the game makes it off (seen 11-06).</summary>
        public weathereffect MakeWeather(string kind, float left, float bottom, float right, float top)
        {
            var where = Natives.Rect(left, bottom, right, top);
            var weather = Natives.AddWeatherEffect(where, Natives.FourCC(kind));
            Natives.RemoveRect(where);
            return weather;
        }

        /// <summary>EnableWeatherEffect.</summary>
        public void ShowWeather(weathereffect weather, bool shown)
        {
            Natives.EnableWeatherEffect(weather, shown);
        }

        /// <summary>RemoveWeatherEffect.</summary>
        public void EndWeather(weathereffect weather)
        {
            Natives.RemoveWeatherEffect(weather);
        }

        /// <summary>AddLightningEx, drawn for every player wherever it is: the visibility check would make it on some machines only.</summary>
        public lightning MakeLightning(string kind, float x1, float y1, float z1, float x2, float y2, float z2)
        {
            return Natives.AddLightningEx(kind, false, x1, y1, z1, x2, y2, z2);
        }

        /// <summary>MoveLightningEx, with no visibility check.</summary>
        public void MoveBolt(lightning bolt, float x1, float y1, float z1, float x2, float y2, float z2)
        {
            Natives.MoveLightningEx(bolt, false, x1, y1, z1, x2, y2, z2);
        }

        /// <summary>DestroyLightning.</summary>
        public void EndLightning(lightning bolt)
        {
            Natives.DestroyLightning(bolt);
        }

        /// <summary>CreateTextTag, permanent.</summary>
        public texttag MakeText()
        {
            var made = Natives.CreateTextTag();
            Natives.SetTextTagPermanent(made, true);
            return made;
        }

        /// <summary>SetTextTagText.</summary>
        public void WriteText(texttag text, string words, float height) => Natives.SetTextTagText(text, words, height);

        /// <summary>SetTextTagPos.</summary>
        public void PlaceText(texttag text, float x, float y, float height) => Natives.SetTextTagPos(text, x, y, height);

        /// <summary>SetTextTagPosUnit.</summary>
        public void PlaceTextOver(texttag text, unit unit, float height) => Natives.SetTextTagPosUnit(text, unit, height);

        /// <summary>SetTextTagColor.</summary>
        public void ColorText(texttag text, int red, int green, int blue, int alpha) => Natives.SetTextTagColor(text, red, green, blue, alpha);

        /// <summary>SetTextTagVelocity.</summary>
        public void DriftText(texttag text, float xVelocity, float yVelocity) => Natives.SetTextTagVelocity(text, xVelocity, yVelocity);

        /// <summary>SetTextTagVisibility.</summary>
        public void ShowText(texttag text, bool shown) => Natives.SetTextTagVisibility(text, shown);

        /// <summary>DestroyTextTag.</summary>
        public void EndText(texttag text) => Natives.DestroyTextTag(text);

        /// <summary>SetLightningColor.</summary>
        public bool ColourBolt(lightning bolt, float red, float green, float blue, float alpha) => Natives.SetLightningColor(bolt, red, green, blue, alpha);

        /// <summary>CreateImage, with no height or origin.</summary>
        public image MakeImage(string file, float left, float bottom, float width, float height, int layer) => Natives.CreateImage(file, width, height, 0.0f, left, bottom, 0.0f, 0.0f, 0.0f, 0.0f, layer);

        /// <summary>SetImagePosition.</summary>
        public void PlaceImage(image image, float left, float bottom) => Natives.SetImagePosition(image, left, bottom, 0.0f);

        /// <summary>ShowImage.</summary>
        public void ImageShown(image image, bool shown) => Natives.ShowImage(image, shown);

        /// <summary>SetImageColor.</summary>
        public void ColourImage(image image, int red, int green, int blue, int alpha) => Natives.SetImageColor(image, red, green, blue, alpha);

        /// <summary>SetImageType.</summary>
        public void SetImageLayer(image image, int layer) => Natives.SetImageType(image, layer);

        /// <summary>SetImageRenderAlways.</summary>
        public void ImageRenderAlways(image image, bool always) => Natives.SetImageRenderAlways(image, always);

        /// <summary>SetImageAboveWater, with no water alpha.</summary>
        public void ImageAboveWater(image image, bool above) => Natives.SetImageAboveWater(image, above, false);

        /// <summary>DestroyImage.</summary>
        public void EndImage(image image) => Natives.DestroyImage(image);
    }
}
