namespace Moonwell
{
    /// <summary>
    /// A model standing on the middle of the frame's bottom edge, as high as the frame and as wide as it is, so a weapon or a
    /// wing can reach past the sides. It takes the copies the build makes of the models a .models.csv lists, as
    /// Models.Portraits.Footman: the game draws any other model from straight above, at a size of its own, and some of them
    /// over the whole screen (seen 11-29). The copies are the game's Classic models, with no light on them, in Classic and
    /// Reforged graphics alike, and which way one faces and its team colour are set in the table. The frames added to the
    /// model view draw over the model, and clicks go through it to what is under it. Its height is the map's: the view's
    /// Height, or that of the frame it covers with Fill, at that frame's scale and that of the frames it is in. The model
    /// plays its Stand, and fades with the frames it is in (seen 11-29).
    /// </summary>
    public class ModelView : Frame
    {
        internal string model = "";

        /// <summary>The frame that draws the model; null until the view is made.</summary>
        internal framehandle? sprite;

        /// <summary>The size given to the frame that draws the model, which draws from its point and at its scale whatever its size (seen 11-29).</summary>
        private const float SpriteSize = 0.001f;

        /// <summary>Makes an empty view, to be added to the screen or to another frame, then sized.</summary>
        public ModelView()
        {
        }

        /// <summary>The path of the copy it shows, as Models.Portraits.Footman; empty unless set, which draws nothing. It can be set again while it shows.</summary>
        [LocalSafe]
        public string Model
        {
            get { return model; }
            set
            {
                if (HasEnded)
                {
                    return;
                }

                model = value;
                if (sprite != null)
                {
                    FramesSystem.World.ShowModel(sprite, value);
                    Fit();
                }
            }
        }

        /// <summary>A BACKDROP painted blank, which draws nothing and lets the mouse through.</summary>
        internal override string GameType => "BACKDROP";

        internal override bool DrawnFromParts()
        {
            return true;
        }

        /// <summary>Paints the view blank and makes the frame that draws the model, its bottom left, which the model stands on, on the middle of the view's bottom edge.</summary>
        internal override void MakeParts()
        {
            var world = FramesSystem.World;
            world.PaintFrame(handle!, Image.Blank);
            sprite = world.MakeFrame("SPRITE", "", handle!)!;
            world.PlaceFrame(sprite, (int)FramePoint.BottomLeft, handle!, (int)FramePoint.Bottom, 0.0f, 0.0f);
            world.SizeFrame(sprite, SpriteSize, SpriteSize);
        }

        /// <summary>Takes an ended view's parts with its frame.</summary>
        internal override void TakeOver(Frame old)
        {
            sprite = ((ModelView)old).sprite;
            base.TakeOver(old);
        }

        /// <summary>Gives the game the points and looks, then the model and its size, which a scale given to the view could change.</summary>
        internal override void Place()
        {
            base.Place();
            FramesSystem.World.ShowModel(sprite!, model);
            Fit();
        }

        /// <summary>The model follows a new height, the view's own or that of the frame it covers.</summary>
        internal override void Resized()
        {
            Fit();
            base.Resized();
        }

        /// <summary>The model follows a new scale, the view's own or that of a frame it is in or covers.</summary>
        internal override void Rescaled()
        {
            Fit();
            base.Rescaled();
        }

        /// <summary>Scales the model to the view's height on the screen, as the build's copies are 1 high and a model does not follow the scale of the frames it is in (seen 11-29); hidden when there is no height.</summary>
        private void Fit()
        {
            if (sprite == null)
            {
                return;
            }

            var size = SizedBy();
            var tall = size.height * size.DrawnScale();
            FramesSystem.World.ShowFrame(sprite, tall > 0.0f);
            if (tall > 0.0f)
            {
                FramesSystem.World.ScaleFrame(sprite, tall);
            }
        }
    }
}
