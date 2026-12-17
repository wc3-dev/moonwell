namespace Moonwell
{
    /// <summary>
    /// A flat picture the game draws on the ground, from a texture: a marker, a shadow, a ring, a floor sign. It is in the
    /// scope it was made in and ends when that scope ends, or by End. Given shownTo, only that player sees it: it is made
    /// on every machine and shown at that player's alone. It is placed by its centre, and every read gives what was set,
    /// the same on every machine. The game makes an image of a size of 0, and one of a texture it cannot read that draws
    /// nothing, with no error (seen 12-11); a texture needs a transparent edge, which is not checked in the game, nor which
    /// layer draws over which, nor whether an image
    /// above the water is drawn there, nor whether a saved game's load keeps the game's image.
    /// </summary>
    public sealed class WorldImage : Scoped
    {
        private readonly string texture;

        private readonly Player? shownTo;

        private image? handle;

        private float x;

        private float y;

        private float width;

        private float height;

        private Color colour = Color.White;

        private WorldImageLayer layer;

        private bool renderAlways = true;

        private bool aboveWater;

        private bool shown = true;

        private WorldImage(string texture, float x, float y, float width, float height, WorldImageLayer layer, Player? shownTo)
        {
            this.texture = texture;
            this.x = x;
            this.y = y;
            this.width = width;
            this.height = height;
            this.layer = layer;
            this.shownTo = shownTo;
        }

        /// <summary>The texture's path, as it was made.</summary>
        [LocalSafe]
        public string Texture => texture;

        /// <summary>The game's image, for anything Moonwell does not do; null for an image that ended before the game made it. Resize makes a new one.</summary>
        [LocalSafe]
        public image? Handle => handle;

        /// <summary>The place of its centre, left to right.</summary>
        [LocalSafe]
        public float X => x;

        /// <summary>The place of its centre, bottom to top.</summary>
        [LocalSafe]
        public float Y => y;

        /// <summary>How wide it is, along x.</summary>
        [LocalSafe]
        public float Width => width;

        /// <summary>How tall it is, along y.</summary>
        [LocalSafe]
        public float Height => height;

        /// <summary>The colour and alpha it is drawn in, each 0 to 255; white and opaque until set (since 0.67.0; <c>Colour</c> before).</summary>
        [LocalSafe]
        public Color Color => colour;

        /// <summary>Whether a player sees the image: the one it was shown to, or everyone. The same on every machine.</summary>
        [LocalSafe]
        public bool IsShownTo(Player player)
        {
            return shownTo == null || shownTo == player;
        }

        /// <summary>Which image type it is drawn as; setting it asks the game to change it.</summary>
        public WorldImageLayer Layer
        {
            get
            {
                return layer;
            }

            set
            {
                layer = value;
                if (handle != null && !HasEnded)
                {
                    Runtime.World.SetImageLayer(handle, (int)layer);
                }
            }
        }

        /// <summary>Whether it is drawn out of the camera's sight too (SetImageRenderAlways); true unless set.</summary>
        public bool RenderAlways
        {
            get
            {
                return renderAlways;
            }

            set
            {
                renderAlways = value;
                if (handle != null && !HasEnded)
                {
                    Runtime.World.ImageRenderAlways(handle, renderAlways);
                }
            }
        }

        /// <summary>Whether it is asked to be drawn above the water (SetImageAboveWater, with no water alpha); false unless set.</summary>
        public bool AboveWater
        {
            get
            {
                return aboveWater;
            }

            set
            {
                aboveWater = value;
                if (handle != null && !HasEnded)
                {
                    Runtime.World.ImageAboveWater(handle, aboveWater);
                }
            }
        }

        /// <summary>Whether it is turned on; setting it shows or hides the image for its viewers (since 0.67.0; <c>Shown</c> before).</summary>
        public bool Visible
        {
            get
            {
                return shown;
            }

            set
            {
                shown = value;
                if (handle != null && !HasEnded)
                {
                    Runtime.World.ImageShown(handle, DrawnHere());
                }
            }
        }

        /// <summary>
        /// Makes an image of a texture, centred on a place, as wide and tall as given, in a scope, which ends it when it ends,
        /// and returns it. Given shownTo, only that player sees it. A width or height below 0 is refused and the image
        /// ends at once, as it does in a scope that has ended; the game is not asked to make it. A size of 0 makes an image
        /// that has no room to draw in (seen 12-11), and a texture the game cannot read makes one that draws nothing, with no error.
        /// </summary>
        public static WorldImage Create(string texture, float x, float y, float width, float height, Scope scope, Player? shownTo = null, WorldImageLayer layer = WorldImageLayer.Selection)
        {
            var image = new WorldImage(texture, x, y, width, height, layer, shownTo);
            scope.Adopt(image);
            if (!image.HasEnded && (width < 0.0f || height < 0.0f))
            {
                Errors.Refuse("WorldImage.Create", "an image of a size of " + width + " by " + height + " is below 0: give a width and a height of 0 or more");
                image.End();
            }

            if (!image.HasEnded)
            {
                image.Make();
            }

            return image;
        }

        /// <summary>Puts the image so that its centre is on a place (since 0.67.0; <c>MoveTo</c> before). Does nothing once it has ended.</summary>
        public void PlaceAt(float x, float y)
        {
            if (HasEnded)
            {
                return;
            }

            this.x = x;
            this.y = y;
            if (handle != null)
            {
                Runtime.World.PlaceImage(handle, x - width / 2.0f, y - height / 2.0f);
            }
        }

        /// <summary>Sets how wide and tall it is, about the same centre. The game has no call to size an image, so Moonwell ends the game's image and makes another, with everything set on it again, and Handle is the new one. A width or height below 0 is refused and nothing changes. Does nothing once it has ended.</summary>
        public void Resize(float width, float height)
        {
            if (HasEnded)
            {
                return;
            }

            if (width < 0.0f || height < 0.0f)
            {
                Errors.Refuse("WorldImage.Resize", "an image of a size of " + width + " by " + height + " is below 0: give a width and a height of 0 or more");
                return;
            }

            this.width = width;
            this.height = height;
            if (handle != null)
            {
                Runtime.World.EndImage(handle);
                Make();
            }
        }

        /// <summary>Asks the game to colour the image, red, green, blue and alpha each 0 to 255, for everyone who sees it. Does nothing once it has ended.</summary>
        public void SetColor(Color color)
        {
            if (HasEnded)
            {
                return;
            }

            colour = color;
            if (handle != null)
            {
                Runtime.World.ColorImage(handle, color.R, color.G, color.B, color.A);
            }
        }

        /// <summary>Sets the colour, as <c>SetColor(color)</c> with a colour of the parts given, each 0 to 255.</summary>
        public void SetColor(int red, int green, int blue, int alpha = 255)
        {
            SetColor(new Color(red, green, blue, alpha));
        }

        /// <summary>Whether this machine's game is asked to show it: it is on, and for everyone or for this machine's player.</summary>
        private bool DrawnHere()
        {
            return shown && (shownTo == null || Runtime.World.IsLocal(shownTo.Handle));
        }

        /// <summary>Asks the game for the image where it is, and gives it all that was set.</summary>
        private void Make()
        {
            handle = Runtime.World.MakeImage(texture, x - width / 2.0f, y - height / 2.0f, width, height, (int)layer);
            Runtime.World.ImageRenderAlways(handle, renderAlways);
            if (aboveWater)
            {
                Runtime.World.ImageAboveWater(handle, true);
            }

            if (!colour.Equals(Color.White))
            {
                Runtime.World.ColorImage(handle, colour.R, colour.G, colour.B, colour.A);
            }

            Runtime.World.ImageShown(handle, DrawnHere());
        }

        /// <summary>Removes the game's image.</summary>
        internal override void Finish()
        {
            if (handle != null)
            {
                Runtime.World.EndImage(handle);
            }
        }
    }
}
