namespace Moonwell.Testing
{
    /// <summary>
    /// A <c>goto</c> label named as a word Lua keeps for itself (<c>end:</c> and <c>goto end;</c>) made Lua that did not load until
    /// the compiler fork's 2.0.4-moonwell.53, and so did a label named as one the compiler writes (<c>out</c>, <c>caseLabel1</c>,
    /// <c>defaultLabel</c>).
    /// </summary>
    public static class GotoLabelCases
    {
        /// <summary>Each word of Lua that C# allows as a label runs a loop of two turns, jumping back to it.</summary>
        public static void WordsOfLua(FakeWorld world)
        {
            var s = "";
            var n = 0;
            and: s += "a"; if (++n < 2) goto and;
            elseif: s += "b"; if (++n < 4) goto elseif;
            end: s += "c"; if (++n < 6) goto end;
            function: s += "d"; if (++n < 8) goto function;
            local: s += "e"; if (++n < 10) goto local;
            nil: s += "f"; if (++n < 12) goto nil;
            not: s += "g"; if (++n < 14) goto not;
            or: s += "h"; if (++n < 16) goto or;
            repeat: s += "i"; if (++n < 18) goto repeat;
            then: s += "j"; if (++n < 20) goto then;
            until: s += "k"; if (++n < 22) goto until;
            Expect.Equal("aabbccddeeffgghhiijjkk", s, "each label ran twice");
        }

        /// <summary>The same with the words that are C# keywords too, written with an @.</summary>
        public static void KeywordsOfLua(FakeWorld world)
        {
            var s = "";
            var n = 0;
            @break: s += "a"; if (++n < 2) goto @break;
            @do: s += "b"; if (++n < 4) goto @do;
            @else: s += "c"; if (++n < 6) goto @else;
            @false: s += "d"; if (++n < 8) goto @false;
            @for: s += "e"; if (++n < 10) goto @for;
            @goto: s += "f"; if (++n < 12) goto @goto;
            @if: s += "g"; if (++n < 14) goto @if;
            @in: s += "h"; if (++n < 16) goto @in;
            @return: s += "i"; if (++n < 18) goto @return;
            @true: s += "j"; if (++n < 20) goto @true;
            @while: s += "k"; if (++n < 22) goto @while;
            Expect.Equal("aabbccddeeffgghhiijjkk", s, "each label ran twice");
        }

        /// <summary>A label named as one of the compiler's own, in a method that has a goto case and a goto default.</summary>
        public static void LabelsOfTheCompiler(FakeWorld world)
        {
            Expect.Equal("01d4|1d4|d4", Run(0) + "|" + Run(1) + "|" + Run(5), "the labels and the switch's jumps");
        }

        private static string Run(int v)
        {
            var s = "";
            switch (v)
            {
                case 0: s += "0"; goto case 1;
                case 1: s += "1"; goto default;
                default: s += "d"; break;
            }

            var n = 0;
            caseLabel1: n++; if (n < 2) goto caseLabel1;
            defaultLabel: n++; if (n < 3) goto defaultLabel;
            @out: n++; if (n < 4) goto @out;
            return s + n;
        }
    }
}
