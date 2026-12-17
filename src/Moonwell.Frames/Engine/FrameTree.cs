#if DEBUG
using System.Collections.Generic;
using Moonwell.Hosting;

namespace Moonwell.Engine
{
    /// <summary>The -frames development command: writes the game's frame tree to a file, so a map maker can see what a frame is and where it sits without a run per guess (TheProject feedback 33).</summary>
    internal static class FrameTree
    {
        /// <summary>The file in CustomMapData, beside the profiler's; the log keeps only its last 200 lines, too few for the tree (1,392 frames, seen 11-13).</summary>
        internal const string FilePath = "Moonwell\\frames.txt";

        /// <summary>The most frames written, so a huge tree does not stall the game; a walk of the game's three roots found 1,817 (seen 11-08).</summary>
        private const int MostWritten = 5000;

        /// <summary>
        /// Walks the game UI, the world frame, the simple UI's parent and ConsoleUI, writing each frame's index under its parent,
        /// name, size, whether it shows and its count of children, and tells the typer where. A frame the walk reaches a second
        /// time is written once, where it was first reached. A frame's children are asked for by index, which gives
        /// frames only, never the Strings and Textures the game crashes on (Tasyen's "UI: OriginFrames"; walks of 11-08 and
        /// 11-13 read every one with no crash). Heard on every machine, so each asks for the same frames and the handle ids stay
        /// the same everywhere; each machine writes its own file. A frame in skip is written without its children, and none is asked
        /// for: the children of a command or item button come at a different time on each machine, and asking for one uses up a
        /// handle id (seen 12-17), so in a game of several people the walk leaves those buttons' children out.
        /// </summary>
        internal static void Write(IFramesWorld world, Player typer, HashSet<framehandle>? skip = null)
        {
            var lines = new List<string>();
            var seen = new HashSet<framehandle>();
            leave = skip;
            Root(world, lines, seen, "game UI", world.OriginFrame(0, 0));
            Root(world, lines, seen, "world frame", world.OriginFrame(17, 0));

            // The HUD's simple frames were walked from ConsoleUI alone, as the game gave nil for the simple UI's parent by its
            // origin (seen 11-13); it has since given a frame with 8 children (seen 11-29, Reforged and classic graphics), which
            // is walked too, and ConsoleUI after it, whose frames it may hold.
            Root(world, lines, seen, "simple UI parent", world.OriginFrame(18, 0));
            Root(world, lines, seen, "ConsoleUI", world.GameFrame("ConsoleUI"));
            leave = null;
            var count = lines.Count - 4;
            DebugSession.WriteFile(FilePath, lines);
            typer.Print("-frames: " + count + " frames written to CustomMapData\\" + FilePath + (count >= MostWritten ? ", stopped at the most" : string.Empty));
        }

        /// <summary>Names a root in the file and walks it; "none" when the game gives none.</summary>
        private static void Root(IFramesWorld world, List<string> lines, HashSet<framehandle> seen, string label, framehandle? root)
        {
            lines.Add(label + (root == null ? ": none" : string.Empty));
            if (root != null)
            {
                Walk(world, root, 0, "  ", lines, seen);
            }
        }

        /// <summary>The frames whose children the walk under way does not ask for; null for none.</summary>
        private static HashSet<framehandle>? leave;

        private static void Walk(IFramesWorld world, framehandle frame, int index, string indent, List<string> lines, HashSet<framehandle> seen)
        {
            if (lines.Count >= MostWritten || !seen.Add(frame))
            {
                return;
            }

            var count = leave != null && leave.Contains(frame) ? 0 : world.ChildCount(frame);
            var name = world.NameOf(frame);
            lines.Add(indent + index + " " + (name.Length > 0 ? name : "(no name)") + " " + Round(world.FrameWidth(frame)) + " by " + Round(world.FrameHeight(frame)) + (world.FrameShown(frame) ? string.Empty : " hidden") + (count > 0 ? ", " + count + " children" : string.Empty));
            for (var i = 0; i < count; i++)
            {
                Walk(world, world.ChildAt(frame, i), i, indent + "  ", lines, seen);
            }
        }

        private static string Round(float value)
        {
            return ((int)(value * 10000.0f + 0.5f) / 10000.0f).ToString();
        }
    }
}
#endif
