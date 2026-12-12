namespace Moonwell.Hosting
{
    internal partial interface IWorld
    {
        /// <summary>Makes an effect of a model at a place, on the ground there.</summary>
        effect MakeEffect(string model, float x, float y);

        /// <summary>Makes an effect of a model on a unit, at an attachment point of its model; it follows the unit.</summary>
        effect MakeEffectOn(string model, unit unit, string point);

        /// <summary>Moves an effect to a place and an absolute height.</summary>
        void PlaceEffect(effect fx, float x, float y, float z);

        /// <summary>Turns an effect: yaw, pitch and roll in radians.</summary>
        void TurnEffect(effect fx, float yaw, float pitch, float roll);

        /// <summary>Scales an effect on all three axes.</summary>
        void ScaleEffect(effect fx, float scale);

        /// <summary>Tints an effect: red, green and blue, and its alpha, each 0 to 255.</summary>
        void TintEffect(effect fx, int red, int green, int blue, int alpha);

        /// <summary>Draws an effect's team-coloured parts in a player's colour.</summary>
        void SetEffectTeamColor(effect fx, player player);

        /// <summary>Plays an animation of an effect by name, or queues it after the one playing.</summary>
        void AnimateEffect(effect fx, string name, bool queued);

        /// <summary>Plays an animation of an effect by its kind, the game's number for it (AnimationType).</summary>
        void AnimateEffectByType(effect fx, int type);

        /// <summary>Adds a sub-animation to an effect, or removes it, by the game's number for it (SubAnimation).</summary>
        void SetEffectSubAnimation(effect fx, int subAnimation, bool on);

        /// <summary>Removes every sub-animation of an effect.</summary>
        void ClearEffectSubAnimations(effect fx);

        /// <summary>Sets the speed of an effect's animations; 1 is the model's own.</summary>
        void SetEffectSpeed(effect fx, float speed);

        /// <summary>Ends an effect: with its death animation when asked, else at once.</summary>
        void EndEffect(effect fx, bool playDeath);

        /// <summary>The ground's height at a place, on this machine: it only places what is drawn.</summary>
        float GroundZ(float x, float y);

        /// <summary>The world's bounds, the map's edges included: left, bottom, right and top.</summary>
        float[] WorldBounds();

        /// <summary>Makes a weather effect of a four-letter id over a rect, off until shown.</summary>
        weathereffect MakeWeather(string kind, float left, float bottom, float right, float top);

        /// <summary>Turns a weather effect on or off, on this machine.</summary>
        void ShowWeather(weathereffect weather, bool shown);

        /// <summary>Removes a weather effect.</summary>
        void EndWeather(weathereffect weather);

        /// <summary>Draws a lightning of a code between two points, each at an absolute height.</summary>
        lightning MakeLightning(string kind, float x1, float y1, float z1, float x2, float y2, float z2);

        /// <summary>Moves a lightning's two ends.</summary>
        void MoveBolt(lightning bolt, float x1, float y1, float z1, float x2, float y2, float z2);

        /// <summary>Removes a lightning.</summary>
        void EndLightning(lightning bolt);

        /// <summary>Makes a floating text that stays until it is ended: CreateTextTag, made permanent so the game never frees it (and gives its id to another).</summary>
        texttag MakeText();

        /// <summary>Sets a text's words and its height in the game's units (World Editor's size * 0.023 / 10).</summary>
        void WriteText(texttag text, string words, float height);

        /// <summary>Puts a text at a place, its height above the ground there.</summary>
        void PlaceText(texttag text, float x, float y, float height);

        /// <summary>Puts a text over a unit, its height above the unit's health bar; it does not follow the unit.</summary>
        void PlaceTextOver(texttag text, unit unit, float height);

        /// <summary>Colours a text: red, green and blue, and its alpha, each 0 to 255.</summary>
        void ColorText(texttag text, int red, int green, int blue, int alpha);

        /// <summary>Moves a text on by itself, in the game's units (Blizzard.j's speed * 0.071 / 128 a second).</summary>
        void DriftText(texttag text, float xVelocity, float yVelocity);

        /// <summary>Shows or hides a text on this machine.</summary>
        void ShowText(texttag text, bool shown);

        /// <summary>Ends a text: DestroyTextTag.</summary>
        void EndText(texttag text);

        /// <summary>Sets a lightning's colour and alpha, each 0 to 1 (SetLightningColor), on this machine; whether the game took it.</summary>
        bool ColourBolt(lightning bolt, float red, float green, float blue, float alpha);

        /// <summary>Makes a ground image of a texture by its bottom-left corner and size, of an image type (CreateImage); the game makes it hidden; a size of 0 makes one (seen 12-11), and a texture it cannot read makes one with no handle id (-1) that draws nothing.</summary>
        image MakeImage(string file, float left, float bottom, float width, float height, int layer);

        /// <summary>Moves an image's bottom-left corner (SetImagePosition), at height 0.</summary>
        void PlaceImage(image image, float left, float bottom);

        /// <summary>Shows or hides an image, on this machine (ShowImage).</summary>
        void ImageShown(image image, bool shown);

        /// <summary>Colours an image, each part 0 to 255, alpha 255 solid (SetImageColor).</summary>
        void ColourImage(image image, int red, int green, int blue, int alpha);

        /// <summary>Sets an image's type (SetImageType).</summary>
        void SetImageLayer(image image, int layer);

        /// <summary>Sets whether an image is drawn out of the camera's sight too (SetImageRenderAlways).</summary>
        void ImageRenderAlways(image image, bool always);

        /// <summary>Sets whether an image is drawn above the water, with no water alpha (SetImageAboveWater).</summary>
        void ImageAboveWater(image image, bool above);

        /// <summary>Destroys an image (DestroyImage).</summary>
        void EndImage(image image);
    }
}
