using System;
using System.Collections.Generic;

namespace Moonwell
{
    /// <summary>
    /// A ready talent tree of the UI kit (decision 224), one hero's, or one player's: talents as icons in a TreeView by row and column, with a
    /// line from what each needs, each showing its rank, with a rich tooltip of its name, text, rank and needs, or the map's
    /// own (TooltipFor). A click by the hero's owner (the player's, for a tree of a player), or Learn from code, learns one rank when
    /// there is a point, the talent is below its most rank, enough points are spent for its row and the talent it needs is at
    /// its rank. The map gives the points (Points +=
    /// 1, as in OnLevelUp), shown under the grid; Ranks and Restore keep the ranks in a save, and Reset gives every point
    /// back. Talents that name a Tree go on a tab of that name, the trees sharing the points and each row opening by the
    /// points spent in its own tree.
    /// </summary>
    public class TalentWindow : Window
    {
        /// <summary>The space between the talents and the points' line.</summary>
        internal const float PointsGap = 0.012f;

        internal readonly List<Func<Talent>> makers = new List<Func<Talent>>();

        /// <summary>What each talent is, made once to be read; never added to the hero.</summary>
        internal readonly List<Talent> kinds = new List<Talent>();

        /// <summary>The component each talent is on the hero; null while not learned.</summary>
        internal readonly List<Talent?> learned = new List<Talent?>();

        /// <summary>The player the tree is for when it has no hero; null for a hero's.</summary>
        internal readonly Player? forPlayer;

        /// <summary>The talents' items, each in its tree's view.</summary>
        internal readonly List<TreeItem> buttons = new List<TreeItem>();

        /// <summary>The window's own tooltip on each talent; null for one with the map's.</summary>
        internal readonly List<RichTooltip?> tips = new List<RichTooltip?>();

        /// <summary>What each talent's tooltip from TooltipFor was made for (its rank, whether its row is open and its need met); -1 before one is.</summary>
        internal readonly List<int> tipStates = new List<int>();

        internal readonly List<Label> rankLabels = new List<Label>();

        /// <summary>The unspent points, at the bottom left.</summary>
        internal readonly Label pointsLabel;

        /// <summary>The trees' tabs, made with the first talent that names a tree; null for a window of one tree.</summary>
        internal Tabs? tabs;

        internal readonly List<string> trees = new List<string>();

        /// <summary>Each tree's view, in the order of trees; a window of one tree has one, of no name.</summary>
        internal readonly List<TreeView> views = new List<TreeView>();

        internal Func<Talent, int, Tooltip>? tooltipFor;

        internal Vector2 topLeftInset = new Vector2(0.05f, 0.05f);

        internal Vector2 bottomRightInset = new Vector2(0.05f, 0.035f);

        internal float columnGap = TreeView.DefaultColumnGap;

        internal float tierGap = TreeView.DefaultTierGap;

        internal int points;

        internal int pointsPerRow = 5;

        internal List<Action<Player, Talent>>? learnedHandlers;

        /// <summary>Makes an empty tree of a hero titled Talents, to be given talents with Add and added to the screen for its owner: Screen.Add(tree, hero, shownTo: hero.Owner).</summary>
        public TalentWindow(Hero hero)
        {
            Hero = hero;
            Title = "Talents";
            pointsLabel = Add(new Label { Anchor = FramePoint.BottomLeft });
            theme.Style(pointsLabel, theme.TextSize);
            Refresh();
        }

        /// <summary>Makes an empty tree of a player, who has no hero: the talents are not on a unit, so a talent holds what its RankScope holds, and Hero is null. In every other way it is a hero's tree: Screen.Add(tree, player, shownTo: player).</summary>
        public TalentWindow(Player player)
        {
            forPlayer = player;
            Hero = null!;
            Title = "Talents";
            pointsLabel = Add(new Label { Anchor = FramePoint.BottomLeft });
            theme.Style(pointsLabel, theme.TextSize);
            Refresh();
        }

        /// <summary>The hero the tree is for; null, though the type does not say so, for a tree made for a player.</summary>
        [LocalSafe]
        public Hero Hero { get; }

        /// <summary>The player whose tree it is: the hero's owner, or the player it was made for. Their click learns a talent.</summary>
        [LocalSafe]
        public Player Owner => forPlayer ?? Hero.Owner;

        /// <summary>The points the hero has to spend; 0 unless set. The map gives them.</summary>
        [LocalSafe]
        public int Points
        {
            get { return points; }
            set
            {
                points = value;
                Refresh();
            }
        }

        /// <summary>How many points spent open each row: row r opens at r × this; 5 unless set.</summary>
        [LocalSafe]
        public int PointsPerRow
        {
            get { return pointsPerRow; }
            set
            {
                pointsPerRow = value;
                Refresh();
            }
        }

        /// <summary>
        /// Makes a talent's tooltip in place of the window's own, from the talent (one made to be read, never the hero's) and
        /// its rank on the hero; null, unless set, for the window's. It runs when it is set, when a talent is added, when its
        /// rank changes, when its row opens or shuts or what it needs is met or lost, and when the window's Theme is set. Give
        /// a new tooltip each time, as the one before ends. The map's tooltip keeps its own theme: give it this window's Theme
        /// to match.
        /// </summary>
        [LocalSafe]
        public Func<Talent, int, Tooltip>? TooltipFor
        {
            get { return tooltipFor; }
            set
            {
                tooltipFor = value;
                for (var i = 0; i < tips.Count; i++)
                {
                    tips[i] = null;
                    tipStates[i] = -1;
                }

                Refresh();
            }
        }

        /// <summary>How far the talents, or their tabs, sit in from the window's top left corner, across and down; 0.05 and 0.05, clear of the game's border and title, unless set. The window is sized from it.</summary>
        [LocalSafe]
        public Vector2 TopLeftInset
        {
            get { return topLeftInset; }
            set
            {
                topLeftInset = value;
                Refresh();
            }
        }

        /// <summary>The space right of the talents, and under the points' line, to the window's bottom right corner; 0.05 and 0.035 unless set. The window is sized from it.</summary>
        [LocalSafe]
        public Vector2 BottomRightInset
        {
            get { return bottomRightInset; }
            set
            {
                bottomRightInset = value;
                Refresh();
            }
        }

        /// <summary>The space between two columns of talents; 0.03 unless set. The window is sized from it.</summary>
        [LocalSafe]
        public float ColumnGap
        {
            get { return columnGap; }
            set
            {
                columnGap = value;
                Refresh();
            }
        }

        /// <summary>The space between two rows of talents, where the lines run across; 0.024 unless set, less for a tree of many rows. The window is sized from it.</summary>
        [LocalSafe]
        public float RowGap
        {
            get { return tierGap; }
            set
            {
                tierGap = value;
                Refresh();
            }
        }

        /// <summary>The points spent: every rank learned.</summary>
        [LocalSafe]
        public int Spent
        {
            get
            {
                var spent = 0;
                for (var i = 0; i < learned.Count; i++)
                {
                    spent += learned[i]?.Rank ?? 0;
                }

                return spent;
            }
        }

        /// <summary>Runs when the hero's owner learns a rank, after the talent's OnRankChanged, with the player and the talent on the hero. Synced: a handler may change the game. Not inside Local.For.</summary>
        public event Action<Player, Talent>? Learned
        {
            add
            {
                if (!HasEnded && value != null)
                {
                    (learnedHandlers ??= new List<Action<Player, Talent>>()).Add(value);
                }
            }

            remove { Unsubscribe(learnedHandlers, value); }
        }

        /// <summary>Puts a talent in the tree, made by the maker each time the hero learns it from rank 0 (a Reset removes the last one), as a map's player components are: tree.Add(() => new Cleave()).</summary>
        public void Add(Func<Talent> make)
        {
            if (HasEnded)
            {
                return;
            }

            var kind = make();
            kind.tree = this;
            if (kinds.Count > 0 && (kind.Tree.Length == 0) != (kinds[0].Tree.Length == 0))
            {
                Errors.Refuse(Names.NameOf(this) + ".Add", kind.Name + (kind.Tree.Length == 0 ? " names no tree where the talents before it do" : " names a tree where the talents before it don't") + ": every talent of a window names one, or none does");
                return;
            }

            var at = kinds.Count;
            makers.Add(make);
            kinds.Add(kind);
            learned.Add(null);
            var item = new TreeItem { Icon = kind.Icon, Tier = kind.Row, Column = kind.Column };
            item.Clicked += who => RowClicked(who, at);
            buttons.Add(item);
            tips.Add(null);
            tipStates.Add(-1);
            var rank = new Label { Anchor = FramePoint.TopLeft, Offset = new Vector2(TreeView.DefaultItemSize - 0.012f, -TreeView.DefaultItemSize + 0.008f) };
            theme.Style(rank, theme.TextSize);
            rankLabels.Add(item.Add(rank));
            View(kind.Tree).Add(item);
            Connect();
            Refresh();
        }

        /// <summary>The window's theme passed on to the talents' tooltips and texts, and their colours drawn again.</summary>
        internal override void TakeTheme()
        {
            base.TakeTheme();
            theme.Style(pointsLabel, theme.TextSize);
            for (var i = 0; i < buttons.Count; i++)
            {
                var tip = tips[i];
                if (tip != null)
                {
                    tip.Theme = theme;
                }

                tipStates[i] = -1;
                theme.Style(rankLabels[i], theme.TextSize);
            }

            for (var i = 0; i < views.Count; i++)
            {
                views[i].Theme = theme;
            }

            Refresh();
        }

        /// <summary>The rank of each talent, in the order added, for a [Saved] list of a save class.</summary>
        public List<int> Ranks()
        {
            var ranks = new List<int>();
            for (var i = 0; i < learned.Count; i++)
            {
                ranks.Add(learned[i]?.Rank ?? 0);
            }

            return ranks;
        }

        /// <summary>Brings back ranks Ranks gave, after taking off what the hero learned: each talent runs OnRankChanged once, at its rank. Points stay as they are; a save keeps them itself. A rank past a talent's most is held to it, and ranks past the talents are let be.</summary>
        public void Restore(List<int> ranks)
        {
            TakeOff();
            for (var i = 0; i < ranks.Count && i < kinds.Count; i++)
            {
                var rank = Math.Min(ranks[i], kinds[i].MaxRank);
                if (rank > 0)
                {
                    PutOn(i, rank);
                }
            }

            Refresh();
        }

        /// <summary>Learns one rank of the first talent of class T, as its owner's click does: false, with nothing changed, when the window or the hero has ended, there is no talent of that class, or the click would learn nothing (no point, at its most rank, its row shut, what it needs not at its rank). Runs Learned.</summary>
        public bool Learn<T>()
            where T : Talent
        {
            for (var i = 0; i < kinds.Count; i++)
            {
                if (kinds[i].GetType() == typeof(T))
                {
                    return LearnAt(i);
                }
            }

            return false;
        }

        /// <summary>Learns one rank of the talent whose Key is this, as Learn&lt;T&gt; does; false for a key no talent has, and for an empty one.</summary>
        public bool Learn(string key)
        {
            for (var i = 0; key.Length > 0 && i < kinds.Count; i++)
            {
                if (kinds[i].Key == key)
                {
                    return LearnAt(i);
                }
            }

            return false;
        }

        /// <summary>The talent a talent needs, made to be read and never the hero's, from the window's talents; null when it needs none or the window has none of that class or key. Its rank is the talent's NeedsRank.</summary>
        public Talent? Needed(Talent talent)
        {
            var at = NeededBy(talent);
            return at >= 0 ? kinds[at] : null;
        }

        /// <summary>Takes every rank back, removing the talents from the hero, and gives their points back.</summary>
        public void Reset()
        {
            points += Spent;
            TakeOff();
            Refresh();
        }

        /// <summary>Whether the hero can learn the next rank of a talent now.</summary>
        internal bool CanLearn(int at)
        {
            var kind = kinds[at];
            var rank = learned[at]?.Rank ?? 0;
            return points > 0 && rank < kind.MaxRank && RowOpen(kind) && Met(kind);
        }

        private int SpentIn(string tree)
        {
            var spent = 0;
            for (var i = 0; i < learned.Count; i++)
            {
                spent += kinds[i].Tree == tree ? learned[i]?.Rank ?? 0 : 0;
            }

            return spent;
        }

        // The tree's view, made the first time: on a tab of its name, or on the window for a window of one tree.
        private TreeView View(string tree)
        {
            var at = trees.IndexOf(tree);
            if (at >= 0)
            {
                return views[at];
            }

            Panel parent = this;
            if (tree.Length > 0)
            {
                // Placed and sized by Refresh, which follows.
                tabs ??= Add(new Tabs { Anchor = FramePoint.TopLeft, Width = TreeView.DefaultItemSize, Height = TreeView.DefaultItemSize });
                parent = tabs.Page(tree);
            }

            var view = parent.Add(new TreeView { Theme = theme, Anchor = FramePoint.TopLeft });
            trees.Add(tree);
            views.Add(view);
            return view;
        }

        // Gives each item what its talent needs, for its line, whichever was added first; the view leaves out one of another tree.
        private void Connect()
        {
            for (var i = 0; i < kinds.Count; i++)
            {
                var needed = NeededBy(kinds[i]);
                if (needed >= 0 && buttons[i].needs.Count == 0)
                {
                    buttons[i].Needs = new List<TreeItem> { buttons[needed] };
                }
            }
        }

        // The number of the talent a talent needs; -1 when it needs none or the window has none of that class or key.
        private int NeededBy(Talent kind)
        {
            for (var i = 0; i < kinds.Count && (kind.needs != null || kind.needsKey != null); i++)
            {
                if (kind.needsKey != null ? kinds[i].Key == kind.needsKey && kind.needsKey.Length > 0 : kinds[i].GetType() == kind.needs)
                {
                    return i;
                }
            }

            return -1;
        }

        private bool RowOpen(Talent kind)
        {
            return SpentIn(kind.Tree) >= kind.Row * pointsPerRow;
        }

        private bool Met(Talent kind)
        {
            if (kind.needs == null && kind.needsKey == null)
            {
                return true;
            }

            var needed = NeededBy(kind);
            return needed >= 0 && (learned[needed]?.Rank ?? 0) >= kind.needsRank;
        }

        private void RowClicked(Player who, int at)
        {
            if (who == Owner)
            {
                LearnAt(at);
            }
        }

        // Spends a point on the next rank of a talent when it can be learned, and tells Learned's handlers, the owner being the player.
        private bool LearnAt(int at)
        {
            if (HasEnded || (forPlayer == null && Hero.IsGone) || !CanLearn(at))
            {
                return false;
            }

            points--;
            var talent = PutOn(at, (learned[at]?.Rank ?? 0) + 1);
            Refresh();
            if (talent == null)
            {
                return false;
            }

            Raise(learnedHandlers, Owner, talent, "Learned");
            return true;
        }

        // Adds the talent's component at its first rank, then sets the rank; a player's tree has no unit, so the talent is only the window's.
        private Talent? PutOn(int at, int rank)
        {
            var talent = learned[at];
            if (talent == null)
            {
                talent = makers[at]();
                talent.tree = this;
                if (forPlayer == null)
                {
                    talent = Hero.Add(talent);
                }
                else
                {
                    Adopt(talent);
                }

                if (talent.HasEnded)
                {
                    return null;
                }

                learned[at] = talent;
            }

            talent.ChangeRank(rank);
            return talent;
        }

        private void TakeOff()
        {
            for (var i = 0; i < learned.Count; i++)
            {
                var talent = learned[i];
                learned[i] = null;
                if (talent != null && !talent.HasEnded)
                {
                    if (forPlayer == null)
                    {
                        Hero.Remove(talent);
                    }
                    else
                    {
                        talent.End();
                    }
                }
            }
        }

        // Writes each talent's rank and tooltip and the points, and sizes the window to the trees, the tabs, the points' line and its insets.
        private void Refresh()
        {
            if (HasEnded)
            {
                return;
            }

            for (var i = 0; i < kinds.Count; i++)
            {
                var kind = kinds[i];
                var rank = learned[i]?.Rank ?? 0;
                rankLabels[i].Text = rank + "/" + kind.MaxRank;
                rankLabels[i].Color = CanLearn(i) ? theme.Title : theme.Text;
                ShowTip(i, rank);
            }

            pointsLabel.Text = "Points: " + points;
            pointsLabel.Color = theme.Title;
            pointsLabel.Offset = new Vector2(topLeftInset.X, bottomRightInset.Y);
            var wide = TreeView.DefaultItemSize;
            var high = TreeView.DefaultItemSize;
            for (var i = 0; i < views.Count; i++)
            {
                if (views[i].columnGap != columnGap || views[i].tierGap != tierGap)
                {
                    views[i].columnGap = columnGap;
                    views[i].tierGap = tierGap;
                    views[i].Lay();
                }

                wide = Math.Max(wide, views[i].Width);
                high = Math.Max(high, views[i].Height);
            }

            var corner = new Vector2(topLeftInset.X, -topLeftInset.Y);
            if (tabs != null)
            {
                wide = Math.Max(wide, trees.Count * tabs.TabWidth + (trees.Count - 1) * Tabs.Gap);
                high += Tabs.TabHeight + Tabs.Gap;
                tabs.Offset = corner;
                tabs.Width = wide;
                tabs.Height = high;
            }
            else if (views.Count > 0)
            {
                views[0].Offset = corner;
            }

            Width = topLeftInset.X + wide + bottomRightInset.X;
            Height = topLeftInset.Y + high + PointsGap + Scoreboard.RowHeight + bottomRightInset.Y;
        }

        // Writes the window's own tooltip of a talent, or has TooltipFor make the map's when what it shows may have changed.
        [InStep("writes the tooltip of a talent already added, of which there is none while the constructor runs; the frames it sets one on are the window's, not in the game until it is added to the screen")]
        private void ShowTip(int at, int rank)
        {
            var kind = kinds[at];
            if (tooltipFor == null)
            {
                var tip = tips[at];
                if (tip == null)
                {
                    tip = new RichTooltip { Theme = theme, Icon = kind.Icon, Title = kind.Name };
                    tips[at] = tip;
                    buttons[at].Tooltip = tip;
                }

                tip.Text = TipText(kind, rank);
                return;
            }

            var state = rank * 4 + (RowOpen(kind) ? 2 : 0) + (Met(kind) ? 1 : 0);
            if (state == tipStates[at])
            {
                return;
            }

            tipStates[at] = state;
            try
            {
                buttons[at].Tooltip = tooltipFor(kind, rank);
            }
            catch (Exception error)
            {
                Errors.Report(this, ".TooltipFor", error);
            }
        }

        private string TipText(Talent kind, int rank)
        {
            var text = kind.Text + "\n\nRank " + rank + "/" + kind.MaxRank;
            if (!RowOpen(kind))
            {
                text += "\nNeeds " + kind.Row * pointsPerRow + " points in the tree";
            }

            var needed = NeededBy(kind);
            if (needed >= 0 && !Met(kind))
            {
                text += "\nNeeds " + kinds[needed].Name + " " + kind.needsRank;
            }

            return text;
        }
    }
}
