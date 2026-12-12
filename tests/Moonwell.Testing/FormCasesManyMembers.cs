using System;

namespace Moonwell.Testing
{
    /// <summary>
    /// A class with well over Lua's 200 locals in members written with <c>=></c>, indexers and event accessors (CSharp.lua
    /// 2.0.4-moonwell.40): it failed to load with "too many local variables" where methods spilled into the class table.
    /// </summary>
    public static partial class FormCases
    {
        /// <summary>Members written with => , indexers, events and a hoisted static local function of a class with 260 of them read right.</summary>
        public static void ManyMembers(FakeWorld world)
        {
            var big = new ManyMembersHolder();
            Expect.Equal(1, big.P0, "the first property");
            Expect.Equal(301, big.P100, "a property in the middle");
            Expect.Equal(778, big.P259, "the last property");
            Expect.Equal("s19", big.S19, "a text property");
            var sum = 0;
            sum += big.P0 + big.P1 + big.P2 + big.P3 + big.P4 + big.P5 + big.P6 + big.P7 + big.P8 + big.P9 + big.P10 + big.P11 + big.P12 + big.P13 + big.P14 + big.P15 + big.P16 + big.P17 + big.P18 + big.P19;
            sum += big.P20 + big.P21 + big.P22 + big.P23 + big.P24 + big.P25 + big.P26 + big.P27 + big.P28 + big.P29 + big.P30 + big.P31 + big.P32 + big.P33 + big.P34 + big.P35 + big.P36 + big.P37 + big.P38 + big.P39;
            sum += big.P40 + big.P41 + big.P42 + big.P43 + big.P44 + big.P45 + big.P46 + big.P47 + big.P48 + big.P49 + big.P50 + big.P51 + big.P52 + big.P53 + big.P54 + big.P55 + big.P56 + big.P57 + big.P58 + big.P59;
            sum += big.P60 + big.P61 + big.P62 + big.P63 + big.P64 + big.P65 + big.P66 + big.P67 + big.P68 + big.P69 + big.P70 + big.P71 + big.P72 + big.P73 + big.P74 + big.P75 + big.P76 + big.P77 + big.P78 + big.P79;
            sum += big.P80 + big.P81 + big.P82 + big.P83 + big.P84 + big.P85 + big.P86 + big.P87 + big.P88 + big.P89 + big.P90 + big.P91 + big.P92 + big.P93 + big.P94 + big.P95 + big.P96 + big.P97 + big.P98 + big.P99;
            sum += big.P100 + big.P101 + big.P102 + big.P103 + big.P104 + big.P105 + big.P106 + big.P107 + big.P108 + big.P109 + big.P110 + big.P111 + big.P112 + big.P113 + big.P114 + big.P115 + big.P116 + big.P117 + big.P118 + big.P119;
            sum += big.P120 + big.P121 + big.P122 + big.P123 + big.P124 + big.P125 + big.P126 + big.P127 + big.P128 + big.P129 + big.P130 + big.P131 + big.P132 + big.P133 + big.P134 + big.P135 + big.P136 + big.P137 + big.P138 + big.P139;
            sum += big.P140 + big.P141 + big.P142 + big.P143 + big.P144 + big.P145 + big.P146 + big.P147 + big.P148 + big.P149 + big.P150 + big.P151 + big.P152 + big.P153 + big.P154 + big.P155 + big.P156 + big.P157 + big.P158 + big.P159;
            sum += big.P160 + big.P161 + big.P162 + big.P163 + big.P164 + big.P165 + big.P166 + big.P167 + big.P168 + big.P169 + big.P170 + big.P171 + big.P172 + big.P173 + big.P174 + big.P175 + big.P176 + big.P177 + big.P178 + big.P179;
            sum += big.P180 + big.P181 + big.P182 + big.P183 + big.P184 + big.P185 + big.P186 + big.P187 + big.P188 + big.P189 + big.P190 + big.P191 + big.P192 + big.P193 + big.P194 + big.P195 + big.P196 + big.P197 + big.P198 + big.P199;
            sum += big.P200 + big.P201 + big.P202 + big.P203 + big.P204 + big.P205 + big.P206 + big.P207 + big.P208 + big.P209 + big.P210 + big.P211 + big.P212 + big.P213 + big.P214 + big.P215 + big.P216 + big.P217 + big.P218 + big.P219;
            sum += big.P220 + big.P221 + big.P222 + big.P223 + big.P224 + big.P225 + big.P226 + big.P227 + big.P228 + big.P229 + big.P230 + big.P231 + big.P232 + big.P233 + big.P234 + big.P235 + big.P236 + big.P237 + big.P238 + big.P239;
            sum += big.P240 + big.P241 + big.P242 + big.P243 + big.P244 + big.P245 + big.P246 + big.P247 + big.P248 + big.P249 + big.P250 + big.P251 + big.P252 + big.P253 + big.P254 + big.P255 + big.P256 + big.P257 + big.P258 + big.P259;
            Expect.Equal(101270, sum, "all the properties");
            Expect.Equal(1005, big[5], "an indexer");
            Expect.Equal(5, big["hello"], "an indexer on text");
            Expect.Equal(7, big[3, 4], "an indexer on two numbers");
            var heard = 0;
            Action<int> listener = x => heard += x;
            big.Fired += listener;
            big.Fire(4);
            big.Fired -= listener;
            big.Fire(100);
            Expect.Equal(4, heard, "an event with accessors, added and removed");
            big.Other += listener;
            big.FireOther(6);
            Expect.Equal(10, heard, "a second event");
            Expect.Equal(12, big.Doubled(6), "a method with a static local function");
        }

        private sealed class ManyMembersHolder
        {
            private Action<int>? handler;
            private Action<int>? other;

        public int P0 => 1;
        public int P1 => 4;
        public int P2 => 7;
        public int P3 => 10;
        public int P4 => 13;
        public int P5 => 16;
        public int P6 => 19;
        public int P7 => 22;
        public int P8 => 25;
        public int P9 => 28;
        public int P10 => 31;
        public int P11 => 34;
        public int P12 => 37;
        public int P13 => 40;
        public int P14 => 43;
        public int P15 => 46;
        public int P16 => 49;
        public int P17 => 52;
        public int P18 => 55;
        public int P19 => 58;
        public int P20 => 61;
        public int P21 => 64;
        public int P22 => 67;
        public int P23 => 70;
        public int P24 => 73;
        public int P25 => 76;
        public int P26 => 79;
        public int P27 => 82;
        public int P28 => 85;
        public int P29 => 88;
        public int P30 => 91;
        public int P31 => 94;
        public int P32 => 97;
        public int P33 => 100;
        public int P34 => 103;
        public int P35 => 106;
        public int P36 => 109;
        public int P37 => 112;
        public int P38 => 115;
        public int P39 => 118;
        public int P40 => 121;
        public int P41 => 124;
        public int P42 => 127;
        public int P43 => 130;
        public int P44 => 133;
        public int P45 => 136;
        public int P46 => 139;
        public int P47 => 142;
        public int P48 => 145;
        public int P49 => 148;
        public int P50 => 151;
        public int P51 => 154;
        public int P52 => 157;
        public int P53 => 160;
        public int P54 => 163;
        public int P55 => 166;
        public int P56 => 169;
        public int P57 => 172;
        public int P58 => 175;
        public int P59 => 178;
        public int P60 => 181;
        public int P61 => 184;
        public int P62 => 187;
        public int P63 => 190;
        public int P64 => 193;
        public int P65 => 196;
        public int P66 => 199;
        public int P67 => 202;
        public int P68 => 205;
        public int P69 => 208;
        public int P70 => 211;
        public int P71 => 214;
        public int P72 => 217;
        public int P73 => 220;
        public int P74 => 223;
        public int P75 => 226;
        public int P76 => 229;
        public int P77 => 232;
        public int P78 => 235;
        public int P79 => 238;
        public int P80 => 241;
        public int P81 => 244;
        public int P82 => 247;
        public int P83 => 250;
        public int P84 => 253;
        public int P85 => 256;
        public int P86 => 259;
        public int P87 => 262;
        public int P88 => 265;
        public int P89 => 268;
        public int P90 => 271;
        public int P91 => 274;
        public int P92 => 277;
        public int P93 => 280;
        public int P94 => 283;
        public int P95 => 286;
        public int P96 => 289;
        public int P97 => 292;
        public int P98 => 295;
        public int P99 => 298;
        public int P100 => 301;
        public int P101 => 304;
        public int P102 => 307;
        public int P103 => 310;
        public int P104 => 313;
        public int P105 => 316;
        public int P106 => 319;
        public int P107 => 322;
        public int P108 => 325;
        public int P109 => 328;
        public int P110 => 331;
        public int P111 => 334;
        public int P112 => 337;
        public int P113 => 340;
        public int P114 => 343;
        public int P115 => 346;
        public int P116 => 349;
        public int P117 => 352;
        public int P118 => 355;
        public int P119 => 358;
        public int P120 => 361;
        public int P121 => 364;
        public int P122 => 367;
        public int P123 => 370;
        public int P124 => 373;
        public int P125 => 376;
        public int P126 => 379;
        public int P127 => 382;
        public int P128 => 385;
        public int P129 => 388;
        public int P130 => 391;
        public int P131 => 394;
        public int P132 => 397;
        public int P133 => 400;
        public int P134 => 403;
        public int P135 => 406;
        public int P136 => 409;
        public int P137 => 412;
        public int P138 => 415;
        public int P139 => 418;
        public int P140 => 421;
        public int P141 => 424;
        public int P142 => 427;
        public int P143 => 430;
        public int P144 => 433;
        public int P145 => 436;
        public int P146 => 439;
        public int P147 => 442;
        public int P148 => 445;
        public int P149 => 448;
        public int P150 => 451;
        public int P151 => 454;
        public int P152 => 457;
        public int P153 => 460;
        public int P154 => 463;
        public int P155 => 466;
        public int P156 => 469;
        public int P157 => 472;
        public int P158 => 475;
        public int P159 => 478;
        public int P160 => 481;
        public int P161 => 484;
        public int P162 => 487;
        public int P163 => 490;
        public int P164 => 493;
        public int P165 => 496;
        public int P166 => 499;
        public int P167 => 502;
        public int P168 => 505;
        public int P169 => 508;
        public int P170 => 511;
        public int P171 => 514;
        public int P172 => 517;
        public int P173 => 520;
        public int P174 => 523;
        public int P175 => 526;
        public int P176 => 529;
        public int P177 => 532;
        public int P178 => 535;
        public int P179 => 538;
        public int P180 => 541;
        public int P181 => 544;
        public int P182 => 547;
        public int P183 => 550;
        public int P184 => 553;
        public int P185 => 556;
        public int P186 => 559;
        public int P187 => 562;
        public int P188 => 565;
        public int P189 => 568;
        public int P190 => 571;
        public int P191 => 574;
        public int P192 => 577;
        public int P193 => 580;
        public int P194 => 583;
        public int P195 => 586;
        public int P196 => 589;
        public int P197 => 592;
        public int P198 => 595;
        public int P199 => 598;
        public int P200 => 601;
        public int P201 => 604;
        public int P202 => 607;
        public int P203 => 610;
        public int P204 => 613;
        public int P205 => 616;
        public int P206 => 619;
        public int P207 => 622;
        public int P208 => 625;
        public int P209 => 628;
        public int P210 => 631;
        public int P211 => 634;
        public int P212 => 637;
        public int P213 => 640;
        public int P214 => 643;
        public int P215 => 646;
        public int P216 => 649;
        public int P217 => 652;
        public int P218 => 655;
        public int P219 => 658;
        public int P220 => 661;
        public int P221 => 664;
        public int P222 => 667;
        public int P223 => 670;
        public int P224 => 673;
        public int P225 => 676;
        public int P226 => 679;
        public int P227 => 682;
        public int P228 => 685;
        public int P229 => 688;
        public int P230 => 691;
        public int P231 => 694;
        public int P232 => 697;
        public int P233 => 700;
        public int P234 => 703;
        public int P235 => 706;
        public int P236 => 709;
        public int P237 => 712;
        public int P238 => 715;
        public int P239 => 718;
        public int P240 => 721;
        public int P241 => 724;
        public int P242 => 727;
        public int P243 => 730;
        public int P244 => 733;
        public int P245 => 736;
        public int P246 => 739;
        public int P247 => 742;
        public int P248 => 745;
        public int P249 => 748;
        public int P250 => 751;
        public int P251 => 754;
        public int P252 => 757;
        public int P253 => 760;
        public int P254 => 763;
        public int P255 => 766;
        public int P256 => 769;
        public int P257 => 772;
        public int P258 => 775;
        public int P259 => 778;

        public string S0 => "s0";
        public string S1 => "s1";
        public string S2 => "s2";
        public string S3 => "s3";
        public string S4 => "s4";
        public string S5 => "s5";
        public string S6 => "s6";
        public string S7 => "s7";
        public string S8 => "s8";
        public string S9 => "s9";
        public string S10 => "s10";
        public string S11 => "s11";
        public string S12 => "s12";
        public string S13 => "s13";
        public string S14 => "s14";
        public string S15 => "s15";
        public string S16 => "s16";
        public string S17 => "s17";
        public string S18 => "s18";
        public string S19 => "s19";

            public int this[int i] => i + 1000;

            public int this[string text] => text.Length;

            public int this[int a, int b] => a + b;

            public event Action<int> Fired
            {
                add { handler += value; }
                remove { handler -= value; }
            }

            public event Action<int> Other
            {
                add { other += value; }
                remove { other -= value; }
            }

            public void Fire(int x) => handler?.Invoke(x);

            public void FireOther(int x) => other?.Invoke(x);

            public int Doubled(int x)
            {
                static int Twice(int y) => y * 2;
                return Twice(x);
            }
        }
    }
}
