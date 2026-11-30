namespace Moonwell
{
    /// <summary>
    /// The game's minimap in a border with a player's gold, lumber and food under it, of the UI kit's HUD (J68).
    /// Follow(player) puts that player's minimap on MapArea, scaled to fit it, and draws the border over it as the minimap's
    /// child, which scales with it; the texts follow the player's resources, read 20 times a second and drawn again only
    /// when they changed. The pieces are frames of their own, which a map may place, size or re-texture. The minimap shows
    /// and hides with the cluster, also over a hidden HUD, and stays where it is once the cluster ends or follows another
    /// player. 0.152 by 0.172 unless sized.
    /// </summary>
    public class MinimapCluster : Panel
    {
        /// <summary>How far the border reaches past each side of the minimap, before the minimap's scale.</summary>
        internal const float Reach = 0.004f;

        internal readonly Image mapArea;

        internal readonly Image goldIcon;

        internal readonly Image lumberIcon;

        internal readonly Image foodIcon;

        internal readonly Label goldLabel;

        internal readonly Label lumberLabel;

        internal readonly Label foodLabel;

        internal Theme theme;

        internal Player? followed;

        /// <summary>The border over the placed minimap; null until a minimap is placed.</summary>
        internal Image? border;

        /// <summary>The border texture the map set; null for the theme's.</summary>
        internal string? borderTexture;

        /// <summary>The border's game frame last given the minimap as its parent; null before the first.</summary>
        internal framehandle? parented;

        /// <summary>The player whose minimap the cluster last placed; null before the first.</summary>
        internal Player? placed;

        /// <summary>The numbers last drawn; -1 before the first.</summary>
        internal int shownGold = -1, shownLumber = -1, shownUsed = -1, shownCap = -1;

        internal bool ticking;

        /// <summary>Makes a cluster in Kit.Theme that follows no one yet, to be added to the screen or to another frame.</summary>
        public MinimapCluster()
        {
            Template = "";
            theme = Kit.Theme;
            width = 0.152f;
            height = 0.172f;
            sized = true;
            mapArea = KitTicks.Place(this, new Image(), 0.007f, 0.007f, 0.138f, 0.138f);
            goldIcon = Icon(0.007f, @"UI\Feedback\Resources\ResourceGold.blp");
            goldLabel = Text(0.022f, 0.035f);
            lumberIcon = Icon(0.058f, @"UI\Feedback\Resources\ResourceLumber.blp");
            lumberLabel = Text(0.073f, 0.03f);
            foodIcon = Icon(0.104f, @"UI\Feedback\Resources\ResourceSupply.blp");
            foodLabel = Text(0.119f, 0.033f);
            Dress();
        }

        /// <summary>The cluster's look, Kit.Theme as it was made unless set: the border, unless the map set BorderTexture, and the texts' colour, size and font, which are read when the labels are made, so set it before the cluster is added.</summary>
        [LocalSafe]
        public Theme Theme
        {
            get { return theme; }
            set
            {
                if (HasEnded)
                {
                    return;
                }

                theme = value;
                Dress();
            }
        }

        /// <summary>The texture over the minimap, which reaches a little past its sides and must be clear where the map shows; the theme's MinimapBorder unless set.</summary>
        [LocalSafe]
        public string BorderTexture
        {
            get { return borderTexture ?? theme.MinimapBorder; }
            set
            {
                if (HasEnded)
                {
                    return;
                }

                borderTexture = value;
                PaintBorder();
            }
        }

        /// <summary>Where the minimap is put: an image with no texture, 0.138 square unless sized. The minimap keeps its shape and fits inside it, within a second of a new size.</summary>
        [LocalSafe]
        public Image MapArea => mapArea;

        /// <summary>The gold's icon.</summary>
        [LocalSafe]
        public Image GoldIcon => goldIcon;

        /// <summary>The lumber's icon.</summary>
        [LocalSafe]
        public Image LumberIcon => lumberIcon;

        /// <summary>The food's icon.</summary>
        [LocalSafe]
        public Image FoodIcon => foodIcon;

        /// <summary>The player's gold.</summary>
        [LocalSafe]
        public Label GoldLabel => goldLabel;

        /// <summary>The player's lumber.</summary>
        [LocalSafe]
        public Label LumberLabel => lumberLabel;

        /// <summary>The food the player's units use out of what their buildings give, as 12/20.</summary>
        [LocalSafe]
        public Label FoodLabel => foodLabel;

        /// <summary>The player followed; null when none.</summary>
        [LocalSafe]
        public Player? Followed => followed;

        /// <summary>Follows a player from now on: shows their gold, lumber and food, and puts their minimap on MapArea, on their screen only, once the cluster is added. Add the cluster for that player only (shownTo). Null follows no one and empties the texts, and the minimap stays where it is.</summary>
        public void Follow(Player? player)
        {
            if (HasEnded)
            {
                return;
            }

            followed = player;
            Read();
            if (player != null && !ticking)
            {
                ticking = true;
                KitTicks.Join(Tick);
            }
        }

        private Image Icon(float x, string texture)
        {
            return KitTicks.Place(this, new Image { Texture = texture }, x, 0.154f, 0.013f, 0.013f);
        }

        private Label Text(float x, float wide)
        {
            return KitTicks.Place(this, new Label { Alignment = FramePoint.Left }, x, 0.154f, wide, 0.013f);
        }

        private void Dress()
        {
            Dress(goldLabel);
            Dress(lumberLabel);
            Dress(foodLabel);
            PaintBorder();
        }

        private void Dress(Label label)
        {
            label.Color = theme.Text;
            theme.Style(label, theme.TextSize);
        }

        private void PaintBorder()
        {
            if (border != null)
            {
                border.Texture = BorderTexture;
            }
        }

        private bool Tick()
        {
            if (HasEnded || followed == null)
            {
                ticking = false;
                return false;
            }

            Read();
            return true;
        }

        /// <summary>Places the minimap once it can be, and draws the numbers that changed.</summary>
        private void Read()
        {
            if (followed == null)
            {
                shownGold = -1;
                shownLumber = -1;
                shownUsed = -1;
                shownCap = -1;
                goldLabel.Text = "";
                lumberLabel.Text = "";
                foodLabel.Text = "";
                return;
            }

            PlaceMinimap(followed);
            var gold = followed.Gold;
            if (gold != shownGold)
            {
                shownGold = gold;
                goldLabel.Text = gold.ToString();
            }

            var lumber = followed.Lumber;
            if (lumber != shownLumber)
            {
                shownLumber = lumber;
                lumberLabel.Text = lumber.ToString();
            }

            var used = followed.FoodUsed;
            var cap = followed.FoodCap;
            if (used != shownUsed || cap != shownCap)
            {
                shownUsed = used;
                shownCap = cap;
                foodLabel.Text = used + "/" + cap;
            }
        }

        /// <summary>Puts the player's minimap on MapArea with the border over it, once the cluster is made, and shows and hides it with the cluster.</summary>
        private void PlaceMinimap(Player player)
        {
            if (mapArea.handle == null)
            {
                return;
            }

            var ui = player.GameUi();
            var minimap = ui.Minimap;
            if (placed != player)
            {
                placed = player;
                minimap.Fill(mapArea);
                border?.End();
                parented = null;

                // As the minimap's child it draws over the map, its dots and its fog, and scales with it (seen 11-29).
                border = new Image { Texture = BorderTexture };
                border.Attach(FramePoint.TopLeft, minimap, FramePoint.TopLeft, -Reach, Reach);
                border.Attach(FramePoint.BottomRight, minimap, FramePoint.BottomRight, Reach, -Reach);
                Screen.AddTo(border, minimap, this, player);
            }

            // A border made before the minimap is moved, as a load makes it, draws squashed at the 4:3 edge until it is given the minimap as its parent and tied again (seen 11-29).
            if (border!.handle != null && border.handle != parented)
            {
                parented = border.handle;
                FramesSystem.World.ParentFrame(border.handle, minimap.Handle);
                border.Place();
            }

            // Hiding the whole HUD hides the minimap until it is set Visible again.
            var shows = Shows();
            if (minimap.visible != shows || (shows && !ui.Shows(minimap)))
            {
                minimap.Visible = shows;
            }
        }

        /// <summary>Whether the cluster and the frames it is in are Visible, as every machine reads it.</summary>
        private bool Shows()
        {
            for (Frame? frame = this; frame != null; frame = frame.Parent as Frame)
            {
                if (!frame.Visible)
                {
                    return false;
                }
            }

            return true;
        }
    }
}
