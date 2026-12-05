using System;
using System.Collections;
using System.Collections.Generic;

namespace Moonwell.AI
{
    /// <summary>
    /// Options a brain picks the best of at each think, by their scores: <c>choice.Run(Blackboard)</c> in <c>Think</c>. The
    /// option picked last stays until another scores more than its score times (1 + <see cref="Keep"/>), so the brain does
    /// not flip between two options scoring about the same. A choice belongs to one brain, as it holds the option it picked:
    /// make it in the brain's constructor, where the options' actions are the brain's methods.
    /// </summary>
    public sealed class Choice : IEnumerable<Option>, IChoice
    {
        /// <summary>The options, in the order added.</summary>
        internal readonly List<Option> options = new List<Option>();

        /// <summary>How much more than the current option's score another needs to win, as a part of it.</summary>
        private float keep = 0.1f;
#if DEBUG

        /// <summary>Whether Pick has the AI tools' work to do: list the choice on the blackboard of its first, then have a forced option win.</summary>
        private bool tooled = true;

        /// <summary>Whether the choice is listed on the blackboard of its first Pick.</summary>
        private bool listed;

        /// <summary>The option the AI tools' -force has win at every Pick, whatever the scores; null for none.</summary>
        private Option? forced;

        /// <summary>The option the AI tools' log last saw as Current.</summary>
        private Option? logged;
#endif

#if !MOONWELL_LUA

        /// <summary>The game each option was added in, in the order of the options; on .NET only.</summary>
        private readonly List<Game?> addedIn = new List<Game?>();

        /// <summary>Whether each option was added while a static constructor ran, which no later add replaces; on .NET only.</summary>
        private readonly List<bool> keptSetup = new List<bool>();
#endif

        /// <summary>
        /// Adds an option, after those added before. On .NET, an option added in an earlier game, and not added again in this
        /// one, that is this option or has its name takes its place in the list instead, as a map keeping the choice in a
        /// static field adds its options in its start code, which a test's second start runs again. Two adds in one game give
        /// two options.
        /// </summary>
        public void Add(Option option)
        {
#if MOONWELL_LUA
            options.Add(option);
#else
            var now = Option.GameNow();
            var kept = Option.InStaticSetup();
            for (var i = 0; i < options.Count; i++)
            {
                if (!keptSetup[i] && addedIn[i] != now && (options[i] == option || options[i].Name == option.Name))
                {
                    options[i] = option;
                    addedIn[i] = now;
                    keptSetup[i] = kept;
                    return;
                }
            }

            options.Add(option);
            addedIn.Add(now);
            keptSetup.Add(kept);
#endif
        }

        /// <summary>How much more than the current option's score another needs to win, as a part of it: 0.1, the default, and a current option at 0.73 stays against 0.80 and gives way to 0.81. Below 0 throws an ArgumentException.</summary>
        [LocalSafe]
        public float Keep
        {
            get { return keep; }
            set
            {
                if (!(value >= 0f))
                {
                    throw new ArgumentException("The keep of a choice must be 0 or more, not " + value + ".");
                }

                keep = value;
            }
        }

        /// <summary>The option the last Pick gave; null before any, or when it gave null.</summary>
        [LocalSafe]
#if MOONWELL_LUA
        public Option? Current { get; private set; }
#else
        public Option? Current
        {
            get { return game == Game.Instance ? current : null; }
            private set { current = value; }
        }

        private Option? current;

        /// <summary>
        /// The game of the last Pick, on .NET only. A test's new game starts the choice afresh, as a map may keep it in a static
        /// field across starts: no current option, and in a development build listed again with nothing forced. The game has
        /// one game, so its script has none of this; the Lua-hosted cases run many games in one script, but none keeps a choice
        /// across them. Null before any Pick.
        /// </summary>
        private Game? game;
#endif

        /// <summary>
        /// Scores every option once, in the order added, and gives the one to run, which becomes <see cref="Current"/>. The
        /// best is the highest score, the one added first on a tie. With no current option, the best wins if it scores above
        /// 0. With one, it stays unless the best scores more than its score times (1 + Keep); a current option scoring 0 gives
        /// way to anything above 0. When every option scores 0, or there are none, it gives null.
        /// </summary>
        public Option? Pick(Blackboard board)
        {
#if !MOONWELL_LUA
            if (game != Game.Instance)
            {
                game = Game.Instance;
                current = null;
#if DEBUG
                tooled = true;
                listed = false;
                forced = null;
                logged = null;
#endif
            }

#endif
            Option? best = null;
            var bestScore = 0f;
            var currentScore = 0f;
            for (var i = 0; i < options.Count; i++)
            {
                var option = options[i];
                var score = option.Score(board);
                if (score > bestScore)
                {
                    best = option;
                    bestScore = score;
                }

                if (option == Current)
                {
                    currentScore = score;
                }
            }

            if (best == null)
            {
                Current = null;
            }
            else if (Current == null || bestScore > currentScore * (1f + keep))
            {
                Current = best;
            }

#if DEBUG
            if (tooled)
            {
                Tool(board);
            }
#endif
            return Current;
        }

        /// <summary>Picks an option, then runs it; nothing when Pick gives null.</summary>
        public void Run(Blackboard board)
        {
            Pick(board)?.Run();
        }

        /// <summary>The options in the order added.</summary>
        public IEnumerator<Option> GetEnumerator()
        {
            return options.GetEnumerator();
        }

        /// <summary>The options in the order added.</summary>
        IEnumerator IEnumerable.GetEnumerator()
        {
            return options.GetEnumerator();
        }
#if DEBUG

        /// <summary>How many options the choice has.</summary>
        int IChoice.OptionCount => options.Count;

        /// <summary>The place of the current option; -1 for none.</summary>
        int IChoice.CurrentIndex => Current != null ? options.IndexOf(Current) : -1;

        /// <summary>The name of the option at a place.</summary>
        string IChoice.OptionName(int index)
        {
            return options[index].Name;
        }

        /// <summary>The last score of the option at a place.</summary>
        float IChoice.OptionScore(int index)
        {
            return options[index].lastScore;
        }

        /// <summary>Whether -force has the option at a place win.</summary>
        bool IChoice.IsForced(int index)
        {
            return forced == options[index];
        }

        /// <summary>-force: has the option at a place win at every Pick whatever the scores, or no longer with -1.</summary>
        void IChoice.Force(int index)
        {
            forced = index >= 0 ? options[index] : null;
            tooled = true;
        }

        /// <summary>"  life 0.20, enemies near 4.00": the current option's inputs with their last values; empty with none.</summary>
        string IChoice.CurrentText()
        {
            var text = string.Empty;
            var inputs = Current != null ? Current.inputs : null;
            for (var k = 0; inputs != null && k < inputs.Count; k++)
            {
                text = text + (k == 0 ? "  " : ", ") + inputs[k].Name + " " + BrainTools.Hundredths(inputs[k].lastValue);
            }

            return text;
        }

        /// <summary>Notes the current option for the log.</summary>
        void IChoice.LogNote()
        {
            logged = Current;
        }

        /// <summary>"flee 0.61 (was fight 0.40)" when the current option changed since it was noted, noting it anew; null when it didn't.</summary>
        string? IChoice.LogChange()
        {
            if (Current == logged)
            {
                return null;
            }

            var text = Picked(Current) + " (was " + Picked(logged) + ")";
            logged = Current;
            return text;
        }

        /// <summary>"flee 0.61" for an option and its last score, "none" for null.</summary>
        private static string Picked(Option? option)
        {
            return option != null ? option.Name + " " + BrainTools.Hundredths(option.lastScore) : "none";
        }

        /// <summary>Lists the choice on the blackboard of its first Pick, for the AI tools' view, and has a forced option win.</summary>
        private void Tool(Blackboard board)
        {
            if (!listed)
            {
                listed = true;
                board.AddChoice(this);
            }

            if (forced != null)
            {
                Current = forced;
            }

            tooled = forced != null;
        }
#endif
    }
}
