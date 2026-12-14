using System;
using System.Collections.Generic;

namespace Moonwell
{
    /// <summary>
    /// How wide and tall a text is drawn, worked out from a width for each letter of its font: Label.Measure, Tooltip.FitText
    /// and Label.Overflow add up letters, which every machine works out alike (a frame's size read from the game is this
    /// machine's own). The game's own font has a table of the widths the game draws (seen 12-11, 12-13); a font of the map's own has
    /// the game's table until it is given its own with Register. The game's font is the font's own widths in thousandths of the em, drawn as the game
    /// draws them: at the text height as a whole number of pixels, each letter's advance rounded up to a whole pixel, with the pairs'
    /// kerning; a registered font's widths are in multiples of the text's height.
    /// </summary>
    public static class TextMetrics
    {
        /// <summary>How tall a line is, in multiples of the text's height; 1 unless set (seen 12-11: a label of 1, 2 and 3 lines is 1, 2 and 3 times its text height).</summary>
        public static float LineSpacing = 1.0f;

        /// <summary>The width of a letter a registered font's table does not list, in multiples of the text's height.</summary>
        private const float UnlistedWidth = 0.55f;

        private static Dictionary<string, Dictionary<string, float>> tables = new Dictionary<string, Dictionary<string, float>>();

        private static Dictionary<string, float> unlisted = new Dictionary<string, float>();

        /// <summary>The window's height the game's widths are worked out for, in pixels: the game draws a text at a whole number of the player's own pixels, a pixel being 0.6 of the game's height over the window's height (seen 12-13: the client window 1013 high drew 16 pixels for the text height 0.0095, 24 for 0.014, 32, 40 and 51 for 0.019, 0.0235 and 0.03). 1080, the commonest, unless a map sets it; set it once, before measuring, to the same value on every machine. Refused unless between 200 and 8640.</summary>
        public static int ScreenHeight
        {
            get { return screenHeight; }
            set
            {
                if (value >= 200 && value <= 8640)
                {
                    screenHeight = value;
                }
                else
                {
                    Errors.Refuse("TextMetrics.ScreenHeight", value + " is not between 200 and 8640: kept at " + screenHeight);
                }
            }
        }

        private static int screenHeight = 1080;

        /// <summary>
        /// The window height a test measured the game's widths in, when the game's own pixel was not exactly 0.6 over the client height (seen 12-13: 0.6 over 1013.25 in
        /// the 1900 by 1013 window the game made, 0.6 over 1056.75 in a client of 1057 the system clamped a window to, and exactly 0.6 over the client height, to 8 digits, in the 720 and 900
        /// high windows the runner set). 0 unless a test sets it; it replaces ScreenHeight in the pixel only, so that the numbers measured can be pinned to the digit. Not for a map: nothing in a
        /// map can know the game's own pixel more exactly than the window's height.
        /// </summary>
        internal static float ExactWindow;

        /// <summary>The heights of window common among players, in pixels; the widest measure counts the widest text over them and ScreenHeight.</summary>
        private static int[] CommonHeights()
        {
            return new[] { 720, 768, 900, 1080, 1200, 1440, 2160 };
        }

        /// <summary>The largest text size in pixels the game rasterises its font at: a text of a larger size (height above about 0.0384, 65 pixels and up) is drawn from the 64-pixel size, every width scaled up by the size over 64 (seen 12-13 at 68: every advance 17/16 of the 64-pixel one).</summary>
        private const int MaxPixels = 64;

        /// <summary>
        /// The game's font's advances of the letters 32 (a space) to 126, in thousandths of the em (seen 12-13 in 3.0.1.24371, probe p43-text-px:
        /// the width of each letter alone at the 35 template sizes from 0.005 to 0.038, in pixels over the pixel size, to the whole thousandth).
        /// A letter's advance in pixels is its size in pixels times this, over 1000, rounded to a sixty-fourth and then up to a whole pixel; a text is
        /// as wide as its letters' advances added up, but for the last letter, whose width is the unrounded size times this over 1000
        /// (seen at all 35 sizes: all 3,325 advances measured and the 3,325 widths alone, to 0.009 of a pixel).
        /// </summary>
        private static readonly int[] GameUnits =
        {
            261, 426, 640, 640, 556, 738, 852, 426, 322, 325, 640, 640, 257, 393, 257, 430, 640, 640, 640,
            640, 640, 640, 640, 640, 640, 640, 257, 257, 521, 640, 521, 532, 889, 767, 633, 670, 743, 550,
            469, 793, 791, 304, 290, 657, 552, 1003, 788, 856, 577, 855, 633, 580, 538, 752, 655, 1002, 722,
            638, 654, 333, 374, 328, 521, 521, 521, 545, 588, 521, 624, 582, 333, 619, 589, 256, 254, 528,
            252, 926, 593, 631, 627, 625, 349, 467, 347, 589, 568, 833, 552, 561, 517, 333, 521, 333, 695,
        };

        /// <summary>
        /// The game's font's advances of U+00A0 to U+00FF, in thousandths of the em as GameUnits (seen 12-14 in 3.0.1.24371, probe p051lat: each letter alone at 40 and 64 pixels, the one value that fits both, 241 characters of all). Every one has a glyph;
        /// an accented letter has exactly its base letter's width (À to Å 767 as A, È to Ë 550 as E, à to å 545 as a), and Æ, Ø, ß, £, ½ and the rest have their own.
        /// </summary>
        private static readonly int[] GameLatin1 =
        {
            261, 426, 542, 563, 640, 640, 521, 640, 521, 814, 426, 381, 521, 393, 814, 521,
            670, 640, 420, 420, 522, 521, 633, 257, 521, 420, 426, 381, 966, 966, 966, 532,
            767, 767, 767, 767, 767, 767, 992, 670, 550, 550, 550, 550, 304, 304, 304, 304,
            743, 788, 856, 856, 856, 856, 856, 640, 857, 752, 752, 752, 752, 638, 577, 596,
            545, 545, 545, 545, 545, 545, 886, 521, 582, 582, 582, 582, 256, 256, 256, 256,
            623, 593, 631, 631, 631, 631, 631, 640, 631, 589, 589, 589, 589, 561, 627, 561,
        };

        /// <summary>The other characters beyond ASCII that have a glyph: the code points, and the same-numbered advance in thousandths of the em. The first 24 were measured (seen 12-14, with GameLatin1: every one of them has the advance of the font file); the 37 after them (ƒ, the modifier letters ˆ ˇ ¯ ˘ ˙ ˚ ˛ ˜ ˝, Δ Ω µ π, a hyphen, a low quote, ‰, the fraction slash and the mathematical signs, a lozenge and three private-use codes) were not: they are the font file's own advances, as the 215 measured ones all are. Every other character measured, 121 of the 241 (the rest of Latin Extended-A, the euro sign, the primes), has none in the font: no width and no advance, as Cyrillic and CJK have none.</summary>
        private static readonly int[] OtherCodes =
        {
            0x131, 0x141, 0x142, 0x152, 0x153, 0x160, 0x161, 0x178, 0x17D, 0x17E,
            0x2013, 0x2014, 0x2018, 0x2019, 0x201C, 0x201D, 0x201E, 0x2020, 0x2021, 0x2022, 0x2026, 0x2039, 0x203A, 0x2122,
            0x192, 0x2C6, 0x2C7, 0x2C9, 0x2D8, 0x2D9, 0x2DA, 0x2DB, 0x2DC, 0x2DD, 0x394, 0x3A9, 0x3BC, 0x3C0, 0x2010, 0x201A, 0x2030, 0x2044, 0x2126,
            0x2202, 0x2206, 0x220F, 0x2211, 0x2212, 0x2219, 0x221A, 0x221E, 0x222B, 0x2248, 0x2260, 0x2264, 0x2265, 0x22F2, 0x25CA, 0xF000, 0xF001, 0xF002,
        };

        private static readonly int[] OtherUnits =
        {
            256, 552, 277, 1118, 1008, 580, 467, 638, 654, 517,
            494, 845, 239, 239, 413, 413, 413, 640, 640, 695, 770, 240, 240, 820,
            584, 521, 521, 521, 521, 521, 521, 521, 521, 521, 612, 768, 521, 549, 393, 239, 1086, 126, 768,
            494, 612, 823, 713, 640, 257, 549, 713, 274, 549, 549, 549, 549, 549, 494, 790, 581, 580,
        };

        /// <summary>
        /// The pairs with a letter beyond ASCII that the game's font draws closer than their advances say, from the font's own kern table (FRIZQT__.TTF, which the game's font is: its 95 ASCII advances are GameUnits, and it has a glyph for each of the 157 characters of GameLatin1 and OtherCodes, the first 120 with the advances measured, and for none of the other 121 measured; seen 12-14, against p051v: of its 418 pairs of ASCII letters 349 are the pairs of GameKerning, 66 loosen a pair and the game draws none of them, and 3 are too small to show at any size,
        /// so the pairs below zero are the ones kept here): 532 pairs, 25 of them with one of the 37 glyphs that were not measured. Seven characters each: the
        /// two letters as their numbers in the order ASCII 32 to 126, GameLatin1, OtherCodes (0 to 251), each in two digits of 0 to 9, A to Z and a to z, and the kerning in thousandths of the em (the font's own units) in three. A pair's kerning in pixels is the font's value in sixty-fourths of a pixel at the size, cut toward zero, taken off the first letter's
        /// advance in sixty-fourths before that is rounded up to a whole pixel: with it the font's own values give the kerning that GameKerning and its readings give (fitted to the game's, 12-13) for 348 of the 349 ASCII
        /// pairs at all 59 sizes of 6 to 64 pixels, to the pixel, with no reading of its own for any size (all but the pair 11, whose 59 sizes the font's value does not explain). These have no per-size readings of the game's own: the value acts alone, at every size.
        /// </summary>
        private const string OtherKerning = "0C3I0260C3K0260D240110D270110D280110D290390E3I0260E3K0260X1i0360X2A0490X2P0510X2S0540X2T0540X2U0540X2V0540X2g0290X3I0790X3K0780X3Q0360X3h0130Y240410Y250410Y260410Y270410Y280410Y290370Y2L0070Y2M0070Y2N0070Y2P0070Y2R0050Y380070Z2M0170Z2P0170a230530a240530a250530a260530a270530a280530c230690c240690c250690c260690c270690c280690c2P0200c2a0500c2d0330c2e0500c2f0520c2i0280c2s0280c2v0280c2x0280c390270c3h0070d230030d240030d250030d260030d270030d280030g270100g280100h2M0540h2P0540h2f0030h2s0340h2v0340h310250h380520h3h0510i2A0160i2L0180i2M0180i2N0180i2O0180i2P0180i2V0200i310080i3I1090i3K1090k240120k270120k280120k290010k2A0070k2M0070k2P0070k2a0130k2d0130k2e0130k2f0150k2i0080k2s0080k2v0080k2x0060k310080l240520l270520l280520l290660m240840m270840m280840m291140m2a0500m2d0480m2e0500m2f0560m2i0390m2s0410m2v0410m2x0410m390400m3h0330o2A0290o2M0310o2P0310o2V0310o2i0250o2s0220o2v0220o2z0100o310100o380290o390230o3h0390p240360p270360p280360p290280q1i0710q230470q240470q250470q260470q270470q280470q290360q2L0310q2M0310q2N0310q2O0310q2P0310q2R0320q2f0760q2x0660q380280q3Q0710q3h0460s1i0500s230750s240750s250750s260750s270750s280750s290900s2L0320s2M0320s2N0320s2O0320s2P0320s2R0270s2f0620s2x0500s3Q0500s3h0260t1i0350t230640t240640t250640t260640t270640t280640t290640t2L0200t2M0200t2N0200t2O0200t2P0200t2R0160t2f0460t2x0340t3Q0350t3h0110u2P0500u3h0470v1i0870v230710v240710v250710v260710v270710v280710v290600v2L0530v2M0530v2N0530v2O0530v2P0530v2R0500v2f0880v2x0780v3Q0870v3h067133I023173I010182a022182d016182e018182f028182i011182s013182v013182x0131839011192d023192e023192f027192i026192s027192v0271A3I0121D2a0071D2d0071D2e0071D2f0121D2i0301D2s0301D2v0301D310101D3h0411G3I0121H3I0161K2Z0231K2a0231K2b0231K2d0231K2e0231K2f0291K2g0131K2h0151K2i0121K2j0121K2r0141K2s0141K2t0141K2v0141K2x0141K390121K3h0331L3I0191M2i0081M2s0101M2v0101N3I0011O2Z0291O2a0291O2b0291O2c0291O2d0291O2e0291O2f0321O2h0241O2i0211O2j0211O2r0221O2s0221O2v0221O2x0191O3h0011P2Z0241P2a0241P2b0241P2c0241P2d0241P2e0241P2f0261P2h0191P2i0151P2j0151P2r0161P2s0161P2v0161P2x0141Q2i0261R2Z0261R2a0261R2b0261R2c0261R2d0261R2e0261R2f0291R2h0221R2i0181R2j0181R2r0191R2s0191R2v0191R2x0171y0X0371y0q0691y0s0531y0t0461y0v0891y240371y270371y280371y29062230Z049230d051230l051230n050230q047230r054230s079230t075230v075240D013240Z049240d051240l051240n050240q047240r054240s079240t075240v07524130082415030241602824170292419051241H029241J030241M035241N029241O056241P043241R059241i036243I079243Q036243h013250Z049250d051250l051250n050250q047250r054250s079250t075250v075260Z049260d051260l051260n050260q047260r054260s079260t075260v075270D013270Z049270d051270l051270n050270q047270r054270s079270t075270v0752713008271503027160282719051271H029271J030271M035271N029271O056271P043271R059271i036273I079273K078273Q036273h013280D013280Z049280d051280l051280n050280q047280r054280s079280t075280v07528130082815030281602828170292819051281H029281J030281M035281N029281O056281P043281R059281i036283I079283K078283Q036283h0132L0q0122L0s0362L0v0592M0X0522M0q0122M0s0362M0t0332M0v0592N0q0122N0s0362N0v0592O0q0122O0s0362O0v0592P0X0522P0q0122P0s0362P0t0332P0u0462P0v0592R0X0502T1F0032T1G0032T1I0012T1K0032V140012V1F0032V1G0032V1I0012V1K0032Z1O0382Z1P0252Z1R0402a1O0382a1P0252a1R0402d1O0382d1P0252d1R0402e1O0382e1P0252e1R0402f1O0322f1P0182f1R0332i1O0322i1P0212i1R0332j1O0322j1P0212j1R0332r1O0342r1P0202r1R0362s1O0342s1P0202s1R0362t1M0142v1M0142v1O0342v1P0202v1Q0262v1R0363H0X0783H240783H270783H280783H291593I0C0383I0E0383I0X0863I160293I1H0323I1K0133I1L0173I1M0113I1O0013I1R0013I240863I270863I280863I291663J0X0783J240783J270783J280783J291593K0X0863K240863K270863K280863K291663L0q0543L0s0733L0t0643L0v0813R0X0373R0q0693R0s0533R0t0473R0v0903R240373R270373R280373R290623h0X0113h0q0423h0s0253h0t0193h0v0663h240113h270113h280113h29039";
        /// <summary>
        /// The pairs of letters the game's font draws closer than their advances say (seen 12-13, probe p44-text-kern: every ordered pair of ASCII 32 to 126 but "|", at 53 pixel sizes from 6 to 66 in 13
        /// windows, and 12-14 at the other eight, 31, 41, 54, 55, 58, 59, 62 and 65, in 3 windows; 349 pairs kern at some size, size 65 being the 64-pixel kerning times 65/64), by the first letter's advance: the game adds the kerning, in thousandths of the em, to the first letter's advance before it rounds, so the
        /// kerning in pixels is the difference of the two rounded advances. The table has each pair's kerning in half thousandths (the value is the middle of the half thousandths that fit every size: 1.6 thousandths wide on average,
        /// up to 16): 325 of the 349 pairs fit all 61 sizes with one value, 24 have readings that do not (GameKernExceptions). Six characters each, the two letters, a sign and three digits (twice the thousandths), as in "AV-146".
        /// </summary>
        private const string GameKerning = ",1-169-A-022-T-083-V-049-W-038-Y-131.1-16901-15504-00807-0911,-1441.-14410-15311-27012-17013-21814-18315-19016-18217-25618-15819-19521-20527-13331-20534-01537-13341-19047-13951-20254-01257-13361-20567-1537,-1957.-19571-18672-11573-11574-18375-10276-13977-09778-0917:-15581-15287-08391-14894-07097-083A--029AC-098AG-102AO-102AQ-099AT-094AU-108AV-157AW-151AY-151Aa-016Ac-059Ad-056Ae-056Ag-102Ao-056Aq-059At-070Au-056Av-112Aw-084Ay-118BA-081BO-012BV-076BW-069BY-106CH-020CK-020CO-034DA-105DJ-013DT-033DV-068DW-060DX-093DY-120F,-133F--012F.-133FA-137FO-038Fa-100Fe-054Fi-006Fj-003Fo-054Fr-072Fu-076GA-006GT-061GV-068GW-068GY-061JA-020K--101KC-101KG-110KO-110KT-018Ke-074Ko-065Ku-049Ky-158LC-029LG-038LO-035LT-150LU-040LV-160LW-141LY-202Lu-014Ly-111NA-022NC-010NG-015NO-014Na-027Ne-015No-015Nu-015OA-103OT-023OV-072OW-066OX-092OY-115P,-208P--064P.-208PA-161PJ-038Pa-100Pe-079Po-081R--077RC-058RG-062RO-062RT-030RU-062RV-097RW-101RY-101Re-049Ro-045Ru-020Ry-025SA-070ST-012SV-019SW-019SY-012St-030T,-109T--092T.-108T:-135T;-133TA-094TC-056TG-066TO-066TS-005Ta-145Tc-137Te-133Tg-174To-135Tr-126Ts-127Tu-132Tv-130Tw-127Ty-130Um-007Un-007Ur-007V,-136V--052V.-132V:-093V;-090VA-150VC-056VG-061VO-061VS-030Va-118Ve-106Vg-132Vi-012Vo-106Vr-052Vu-052Vy-004W,-093W--019W.-089W:-073W;-073WA-127WC-036WG-042WO-040WS-019Wa-086We-071Wg-111Wi-019Wo-073Wr-040Wu-038X--094XC-095XO-100XQ-100Xa-014Xe-100Xo-091Xu-070Xy-138Y,-154Y--135Y.-154Y:-160Y;-154YA-141YC-102YG-107YO-105YS-048Ya-170Ye-156Yg-197Yi-019Yo-160Yp-096Yu-105Yv-052Zv-104Zy-104aj-007av-080aw-050ay-080bv-062bw-035by-066et-034ev-062ew-042ex-004ey-064fa-044fe-022fo-025ga-046ge-052hy-068ij-002k--082ka-013ke-063kg-102ko-063ku-019mp-007mv-067mw-041my-071nT-130np-001nv-061nw-036ny-064oT-134ot-028ov-065ow-041ox-052oy-072pt-021py-064qc-010r,-082r--066r.-082ra-046rc-036rd-024re-024rg-024rh-005rk-005rl-005ro-024rq-036st-020te-016th-002to-020v,-102v--001v.-102v:-009v;-006va-057vc-046ve-042vg-054vo-043vs-022w,-083w.-083w:-008wa-047wc-036we-031wg-049wo-031ws-020xa-002xc-055xe-052xo-054xq-055y,-090y.-090y:-012y;-008ya-051yc-040ye-035yg-051yl-001yo-037ys-024";

        /// <summary>
        /// The readings the value above does not give (47 pair-size readings up to 64 pixels): the pair, the size in pixels (two digits), a sign and the kerning in whole pixels the game drew, six characters each, as in "1119-2". They stand for
        /// that size only; a size between the measured ones takes the pair's thousandths. "11" is the one pair with many (18 of the 61 sizes: the digit 1 beside itself is not the same as beside other digits; no value, rounding or base advance made it one).
        /// </summary>
        private const string GameKernExceptions = "-Y55-40411+01107+01109+01111-11113-11115-11117-11119-21121-21146-71148-71150-71152-81154-81156-81158-91160-91162-91164-97212+07607+0Aw58-3BY38-3DY41-2FA20-2FA25-2FA30-3KT51-1LY40-5T,60-4TA55-2Tg40-4Wu59-1Ye59-5Zy20-2Zy25-2Zy40-3Zy55-3Zy60-4ex38-1ij51+0rh52-1rk52-1rl52-1xa40-1yl50-1";

        /// <summary>The two pairs that are a pixel wider in every size from 6 to 66 pixels, kept in pixels (seen 12-13): "1l" and "l1", four characters each, the two letters, a sign and the pixels.</summary>
        private const string GamePixelKerning = "1l+1l1+1";

        /// <summary>How much more than its drawn width a line may hold before the game breaks it, in multiples of the em (seen 12-12 and 12-13): "aaaaa", drawn 2.825 high, fit a frame of 2.805 and one of 2.8, and "aaaaa aaaaa", drawn 5.983, did not fit one of 5.902, so the slack is between 0.025 and 0.081. 0.05 is the middle of that; where it lies within is not seen.</summary>
        private const float WrapSlack = 0.05f;

        /// <summary>The kerning in thousandths of the em for each ordered pair of letters 32 to 126, by (first - 32) * 95 + (second - 32), read from GameKerning once.</summary>
        private static readonly float[] kerning = Kerning(GameKerning, 6, 3);

        /// <summary>The kerning in pixels of the pairs that have it as a pixel, by the same index.</summary>
        private static readonly float[] kernPixels = Kerning(GamePixelKerning, 4, 1);

        /// <summary>The kerning in pixels of the readings in GameKernExceptions, by pair index times 100 plus the size in pixels.</summary>
        private static readonly Dictionary<int, float> exceptions = Exceptions(GameKernExceptions);

        /// <summary>The kerning in thousandths of the em, as how much closer the pair is drawn, of the pairs in OtherKerning, by first code times 65536 plus second code.</summary>
        private static readonly Dictionary<int, int> beyondAscii = OtherPairs(OtherKerning);

        private static int Base62(int c)
        {
            return c < 58 ? c - 48 : c < 91 ? c - 55 : c - 61;
        }

        /// <summary>The code point of the letter with a number in the order ASCII 32 to 126, GameLatin1, OtherCodes.</summary>
        private static int LetterAt(int number)
        {
            return number < 95 ? 32 + number : number < 191 ? 0xA0 + number - 95 : OtherCodes[number - 191];
        }

        private static Dictionary<int, int> OtherPairs(string source)
        {
            var table = new Dictionary<int, int>();
            for (var i = 0; i + 7 <= source.Length; i += 7)
            {
                var first = LetterAt((Base62((int)source[i]) * 62) + Base62((int)source[i + 1]));
                var second = LetterAt((Base62((int)source[i + 2]) * 62) + Base62((int)source[i + 3]));
                table[(first * 65536) + second] = (((int)source[i + 4] - 48) * 100) + (((int)source[i + 5] - 48) * 10) + (int)source[i + 6] - 48;
            }

            return table;
        }

        private static Dictionary<int, float> Exceptions(string source)
        {
            var table = new Dictionary<int, float>();
            for (var i = 0; i + 6 <= source.Length; i += 6)
            {
                var size = (((int)source[i + 2] - 48) * 10) + (int)source[i + 3] - 48;
                var amount = (int)source[i + 5] - 48;
                table[(((((int)source[i] - 32) * 95) + (int)source[i + 1] - 32) * 100) + size] = source[i + 4] == '-' ? -amount : amount;
            }

            return table;
        }

        /// <summary>Forgets the fonts given with Register, as the frames package is installed: register them in a component's OnGameStart, not before.</summary>
        internal static void Reset()
        {
            tables = new Dictionary<string, Dictionary<string, float>>();
            unlisted = new Dictionary<string, float>();
            screenHeight = 1080;
            ExactWindow = 0.0f;
        }

        /// <summary>
        /// Gives a font of the map's own, by the path its Label.Font takes, the width of each letter in <c>characters</c>: the
        /// same-numbered entry of <c>widths</c> (a letter is a character: its UTF-8 bytes in the game's Lua, one or two chars on .NET), in multiples of the text's height, as the probe prints them. A letter not listed
        /// is <c>unlisted</c> wide. Setting a font again replaces its table.
        /// </summary>
        public static void Register(string font, string characters, float[] widths, float unlistedWidth = UnlistedWidth)
        {
            var table = new Dictionary<string, float>();
            var at = 0;
            for (var i = 0; at < characters.Length && i < widths.Length; i++)
            {
                var length = Utf8.LetterLength(characters, at);
                table[characters.Substring(at, length)] = widths[i];
                at += length;
            }

            var key = font.ToLowerInvariant();
            tables[key] = table;
            unlisted[key] = unlistedWidth;
        }

        /// <summary>A letter's width in multiples of the text's height in a font given to Register: its entry, or the font's unlisted width.</summary>
        internal static float WidthOf(string font, string letter)
        {
            var key = font.ToLowerInvariant();
            if (!tables.ContainsKey(key))
            {
                return UnlistedWidth;
            }

            return tables[key].ContainsKey(letter) ? tables[key][letter] : unlisted[key];
        }

        private static float[] Kerning(string source, int size, int digits)
        {
            var table = new float[95 * 95];
            for (var i = 0; i + size <= source.Length; i += size)
            {
                var amount = 0;
                for (var d = 0; d < digits; d++)
                {
                    amount = (amount * 10) + (int)source[i + 3 + d] - 48;
                }

                table[(((int)source[i] - 32) * 95) + (int)source[i + 1] - 32] = source[i + 2] == '-' ? -amount : amount;
            }

            return table;
        }

        /// <summary>The size in whole pixels the game draws a text height at on a window of a height: the height over a pixel, rounded; at least 1.</summary>
        internal static int Pixels(float height, float window)
        {
            // The game works it out in single precision, as height / 0.6 * window + 0.5, floored (seen 12-13 at 136 sizes in 14 windows, 7 of them exact halves: a half went down 6 times and up once, and this order of
            // steps gives all of them; other orders and rounding do not). A text height of a template is the step over 2000, which a float holds as the game's own parse of it does.
            var steps = Narrow(height * 2000.0f);
            var whole = (float)Math.Floor(steps + 0.5f);
            var exact = Narrow(height);
            if (Math.Abs(steps - whole) < 0.001f)
            {
                exact = Narrow(whole / 2000.0f);
            }

            var x = Narrow(Narrow(exact / Narrow(0.6f)) * Narrow(window));
            var pixels = (int)Math.Floor(Narrow(x + 0.5f));
            return pixels < 1 ? 1 : pixels;
        }

        /// <summary>Whether a float is single precision here (in .NET and in the game's Lua) and not a double (the Lua of a desktop test): 1 plus a billionth is 1 in a float; worked out from fields, as the compiler would work out constants as a double.</summary>
        private static float one = 1.0f;

        private static float billionth = 1.0e-9f;

        private static readonly bool isSingle = one + billionth == one;

        /// <summary>The number rounded to single precision where a float is a double, so that a half is the one the game works out; a float is a float already in .NET and in the game's Lua (Veltkamp's split at 24 bits).</summary>
        private static float Narrow(float x)
        {
            if (isSingle)
            {
                return x;
            }

            var c = (x * 536870912.0f) + x;
            return c - (c - x);
        }

        /// <summary>The window height the pixel is worked out from at a view: the view itself, or ExactWindow for ScreenHeight when a test gave one.</summary>
        private static float WindowOf(int view)
        {
            return ExactWindow > 0.0f && view == screenHeight ? ExactWindow : view;
        }

        /// <summary>A letter's advance in whole pixels at a size: its thousandths of the em times the size in pixels, rounded to a sixty-fourth of a pixel and then up (seen 12-13: no letter of the 3,325 measured differs). Whole numbers all the way but the last division, so the Lua of a map and the .NET one agree.</summary>
        internal static float Advance(float units, int pixels)
        {
            return (float)Math.Ceiling(Drawn(units, pixels));
        }

        /// <summary>A letter's width in pixels at a size, to a sixty-fourth of a pixel: the width the game draws a letter alone, or the last letter of a text, at (seen 12-13, probe p44-text-units: 760 widths at 8 sizes and 24 more at 720 and 900, every one, exact in sixty-fourths).</summary>
        internal static float Drawn(float units, int pixels)
        {
            return (float)Math.Floor(((units * pixels * 64.0f) + 500.0f) / 1000.0f) / 64.0f;
        }

        /// <summary>A piece of a text: a letter, a space, a colour code (|cAARRGGBB or |r, no width) or a line break.</summary>
        private sealed class Atom
        {
            internal string Raw = "";

            /// <summary>The letter as the font's table has it ("|" for a drawn bar).</summary>
            internal string Letter = "";

            /// <summary>The letter's code point (the key of its kerning), or -1 for a colour code and a line break.</summary>
            internal int Code = -1;

            /// <summary>0 for a letter, 1 a space, 2 a colour code, 3 a line break.</summary>
            internal int Kind;
        }

        /// <summary>
        /// What each atom is drawn as at each window height counted (the views), in screen units, one flat array each so a text makes three
        /// of them, not three for each letter: the advance, how far the last letter on a line draws short of it (its trail), and how much wider
        /// the atom is drawn after the atom before it (a kerned pair). Atom i at view v is at i * Views + v.
        /// </summary>
        private sealed class Pass
        {
            internal int Views;

            /// <summary>How many letter advances were worked out (a pair's kerning works out two more): what the cost grows with.</summary>
            internal int Advances;

            internal float[] Advance = new float[0];

            internal float[] Trail = new float[0];

            internal float[] Kern = new float[0];

            /// <summary>The atom each one is kerned with, or -1: the letter or space before it, looking back past colour codes and characters with no glyph; its kerning counts only when that atom is on the same line.</summary>
            internal int[] Partner = new int[0];

            /// <summary>How much more than its drawn width a line may hold at each view, before the game breaks it.</summary>
            internal float[] Slack = new float[0];
        }

        /// <summary>One line of a text laid out: its words with their codes, its width, and the colour code in force where it starts, which the text over it must be given again if the line is shown alone.</summary>
        internal sealed class TextLine
        {
            internal string Raw = "";

            internal float Width;

            internal string Code = "";
        }

        /// <summary>The window heights a layout counts: the one ScreenHeight, or with <c>widest</c> the common ones and ScreenHeight too; a font given to Register has no pixels, so one view.</summary>
        private static int[] Views(string font, bool widest)
        {
            if (!widest || tables.ContainsKey(font.ToLowerInvariant()))
            {
                return new[] { screenHeight };
            }

            var common = CommonHeights();
            var present = false;
            for (var i = 0; i < common.Length; i++)
            {
                present = present || common[i] == screenHeight;
            }

            var views = new int[present ? common.Length : common.Length + 1];
            for (var i = 0; i < common.Length; i++)
            {
                views[i] = common[i];
            }

            if (!present)
            {
                views[common.Length] = screenHeight;
            }

            return views;
        }

        /// <summary>The kerning in pixels of the pair of letters with these codes (ASCII 32 to 126 or beyond) at a size in pixels, for tests.</summary>
        internal static float PairKerning(int first, int second, int pixels)
        {
            return KernPixels(new Atom { Code = first, Kind = 0 }, new Atom { Code = second, Kind = 0 }, pixels);
        }

        /// <summary>The advance of a letter in thousandths of the em: ASCII 32 to 126, U+00A0 to U+00FF and the other characters the font has a glyph for by their tables, 0 for a character with no glyph (the control characters, the tab seen 12-14 among them, and every character the font lacks).</summary>
        internal static int UnitsOf(int code)
        {
            if (code >= 32 && code <= 126)
            {
                return GameUnits[code - 32];
            }

            if (code >= 0xA0 && code <= 0xFF)
            {
                return GameLatin1[code - 0xA0];
            }

            if (code < 128)
            {
                return 0;
            }

            for (var i = 0; i < OtherCodes.Length; i++)
            {
                if (OtherCodes[i] == code)
                {
                    return OtherUnits[i];
                }
            }

            return 0;
        }

        /// <summary>The kerning of a pair in the game's font at a size, in pixels: the difference of the first letter's advance with and without the pair's thousandths, and the pair's own pixels; 0 for most pairs, with no advance worked out for them.</summary>
        private static float KernPixels(Atom before, Atom now, int pixels)
        {
            var first = before.Code;
            if (first < 32 || now.Code < 32)
            {
                return 0.0f;
            }

            if (first > 126 || now.Code > 126)
            {
                int thousandths;
                if (!beyondAscii.TryGetValue((first * 65536) + now.Code, out thousandths))
                {
                    return 0.0f;
                }

                var letter = UnitsOf(first);
                var close = (float)Math.Floor((thousandths * pixels * 64.0f) / 1000.0f);
                return (float)Math.Ceiling(((Drawn(letter, pixels) * 64.0f) - close) / 64.0f) - Advance(letter, pixels);
            }

            var at = ((first - 32) * 95) + now.Code - 32;
            if (exceptions.ContainsKey((at * 100) + pixels))
            {
                return exceptions[(at * 100) + pixels];
            }

            if (kerning[at] == 0.0f && kernPixels[at] == 0.0f)
            {
                return 0.0f;
            }

            var units = GameUnits[first - 32];
            return Advance(units + (kerning[at] * 0.5f), pixels) - Advance(units, pixels) + kernPixels[at];
        }

        /// <summary>Works out every atom's advance, trail and kerning at every view: in the game's font its size in pixels at the window height (the text height over a pixel, rounded, the font taken at 64 pixels at most and its widths scaled from there), in a registered font its width times the height.</summary>
        private static Pass Work(List<Atom> atoms, string font, float height, int[] views)
        {
            var pass = new Pass { Views = views.Length };
            var count = atoms.Count * views.Length;
            pass.Advance = new float[count];
            pass.Trail = new float[count];
            pass.Kern = new float[count];
            pass.Slack = new float[views.Length];
            var registered = tables.ContainsKey(font.ToLowerInvariant());

            // The atom each one is kerned with: the letter or space before it, looking back past colour codes and characters with no glyph (seen 12-14: the game keeps a pair's kerning across a colour code, a tab and U+0085), not past a line break.
            var partner = new int[atoms.Count];
            pass.Partner = partner;
            for (var i = 0; i < atoms.Count; i++)
            {
                var back = i - 1;
                while (back >= 0 && (atoms[back].Kind == 2 || (atoms[back].Kind == 0 && UnitsOf(atoms[back].Code) == 0)))
                {
                    back--;
                }

                partner[i] = back >= 0 && atoms[back].Kind <= 1 ? back : -1;
            }

            for (var v = 0; v < views.Length; v++)
            {
                var window = WindowOf(views[v]);
                var size = Pixels(height, window);
                var pixels = Math.Min(size, MaxPixels);
                var unit = 0.6f / window * size / pixels;
                pass.Slack[v] = registered ? WrapSlack * height : WrapSlack * size * 0.6f / window;
                for (var i = 0; i < atoms.Count; i++)
                {
                    var atom = atoms[i];
                    if (atom.Kind > 1)
                    {
                        continue;
                    }

                    var at = (i * views.Length) + v;
                    if (registered)
                    {
                        pass.Advance[at] = WidthOf(font, atom.Letter) * height;
                        continue;
                    }

                    var units = atom.Code >= 32 && atom.Code <= 126 ? GameUnits[atom.Code - 32] : UnitsOf(atom.Code);
                    var advance = Advance(units, pixels);
                    pass.Advances++;
                    pass.Advance[at] = advance * unit;
                    pass.Trail[at] = (advance - Drawn(units, pixels)) * unit;
                    if (partner[i] >= 0)
                    {
                        pass.Kern[at] = KernPixels(atoms[partner[i]], atom, pixels) * unit;
                    }
                }
            }

            return pass;
        }

        private static List<Atom> Atoms(string text)
        {
            var atoms = new List<Atom>();
            var i = 0;
            while (i < text.Length)
            {
                var first = (int)text[i];
                if (first >= 128)
                {
                    // A letter beyond ASCII is one atom: its code point, from its UTF-8 bytes in the game's Lua and from its one or two chars on .NET, and all its chars as the atom's text.
                    var length = Utf8.LetterLength(text, i);
                    var letter = text.Substring(i, length);
                    atoms.Add(new Atom { Raw = letter, Letter = letter, Code = Utf8.LetterCode(text, i, length), Kind = 0 });
                    i += length;
                    continue;
                }

                var c = text.Substring(i, 1);
                var next = i + 1 < text.Length ? text.Substring(i + 1, 1) : "";
                if (c == "|" && (next == "c" || next == "C") && i + 10 <= text.Length)
                {
                    atoms.Add(new Atom { Raw = text.Substring(i, 10), Kind = 2 });
                    i += 10;
                }
                else if (c == "|" && (next == "r" || next == "R"))
                {
                    atoms.Add(new Atom { Raw = "|r", Kind = 2 });
                    i += 2;
                }
                else if (c == "|" && (next == "n" || next == "N"))
                {
                    atoms.Add(new Atom { Kind = 3 });
                    i += 2;
                }
                else if (c == "|" && next == "|")
                {
                    atoms.Add(new Atom { Raw = "||", Letter = "|", Code = 124 });
                    i += 2;
                }
                else if (c == "\n")
                {
                    atoms.Add(new Atom { Kind = 3 });
                    i++;
                }
                else if (c == "\r")
                {
                    i++;
                }
                else
                {
                    atoms.Add(new Atom { Raw = c, Letter = c, Code = first, Kind = c == " " ? 1 : 0 });
                    i++;
                }
            }

            return atoms;
        }

        /// <summary>
        /// Lays a text out in lines at a font and a text height: broken at its line breaks (a newline, or |n), and, when
        /// <c>maxWidth</c> is above 0, wrapped as the game wraps (seen 12-11 and 12-12): letters, spaces included, are laid on a
        /// line, and when one passes the width the line breaks at the last space on it (a word only fits with the space after
        /// it: "aaaa bbbb cccc dddd" 0.05 wide is 3 lines, "aaaa", "bbbb" and "cccc dddd"), and the spaces after that break are
        /// left off the next line, which is no line at all when nothing else is left. A line with no space to break at
        /// breaks before the letter that passes the width, a space too: "aaaaa " in a width of five letters
        /// is 2 lines, the second a space. A line holds what is drawn within WrapSlack of the width, a text drawn as wide as its
        /// advances added up less the last letter's trail (seen 12-13). Kerning acts between neighbours on a line, not across a break, but across a colour code, which has no width (seen 12-14: "A|cffff0000V|r" is as wide as "AV"). A line that starts with spaces breaks at them (seen 12-13):
        /// "_aaaaa" too narrow for the word is the space alone and then the word. An empty text has no lines. The game's font is laid out as the game draws it on a window ScreenHeight high.
        /// </summary>
        internal static List<TextLine> Layout(string text, string font, float height, float maxWidth)
        {
            return Lay(text, font, height, maxWidth, false);
        }

        /// <summary>The same layout for every window height in the common ones and ScreenHeight at once: a line breaks where it would at any of them, so every line fits the width at all of them, and a line's width is its widest.</summary>
        internal static List<TextLine> LayoutWidest(string text, string font, float height, float maxWidth)
        {
            return Lay(text, font, height, maxWidth, true);
        }

        private static List<TextLine> Lay(string text, string font, float height, float maxWidth, bool widest)
        {
            var atoms = Atoms(text);
            var lines = new List<TextLine>();
            if (atoms.Count == 0)
            {
                return lines;
            }

            var pass = Work(atoms, font, height, Views(font, widest));
            var width = new float[pass.Views];
            var code = "";
            var running = "";
            var before = new List<string>();
            var start = 0;
            var breakAt = -1;
            var skipping = false;
            for (var i = 0; i <= atoms.Count; i++)
            {
                if (i == atoms.Count || atoms[i].Kind == 3)
                {
                    if (!(skipping && start >= i))
                    {
                        lines.Add(Make(atoms, pass, start, i, code));
                    }

                    code = running;
                    start = i + 1;
                    Clear(width);
                    breakAt = -1;
                    skipping = false;
                    if (i < atoms.Count)
                    {
                        before.Add(running);
                    }

                    continue;
                }

                before.Add(running);
                var atom = atoms[i];
                if (atom.Kind == 2)
                {
                    running = atom.Raw == "|r" ? "" : atom.Raw;
                    if (skipping)
                    {
                        start = i + 1;
                        code = running;
                    }

                    continue;
                }

                if (skipping)
                {
                    if (atom.Kind == 1)
                    {
                        start = i + 1;
                        code = running;
                        continue;
                    }

                    skipping = false;
                }

                while (maxWidth > 0.0f && width[0] > 0.0f && Passes(pass, width, i, pass.Partner[i] >= start, maxWidth))
                {
                    if (breakAt >= 0)
                    {
                        var onlySpaces = true;
                        for (var j = start; j < breakAt; j++)
                        {
                            onlySpaces = onlySpaces && atoms[j].Kind != 0;
                        }

                        lines.Add(Make(atoms, pass, start, onlySpaces ? breakAt + 1 : breakAt, code));
                        code = before[breakAt];
                        start = breakAt + 1;
                        while (start <= i && atoms[start].Kind == 1)
                        {
                            start++;
                        }

                        breakAt = -1;
                        for (var j = start; j < i; j++)
                        {
                            if (atoms[j].Kind == 1)
                            {
                                breakAt = j;
                            }
                        }

                        if (start > i)
                        {
                            Clear(width);
                            skipping = true;
                            code = running;
                            break;
                        }

                        Sum(pass, width, start, i);
                    }
                    else
                    {
                        lines.Add(Make(atoms, pass, start, i, code));
                        code = running;
                        start = i;
                        Clear(width);
                    }
                }

                if (skipping)
                {
                    continue;
                }

                if (atom.Kind == 1)
                {
                    breakAt = i;
                }

                for (var v = 0; v < pass.Views; v++)
                {
                    width[v] += pass.Advance[(i * pass.Views) + v] + (pass.Partner[i] >= start ? pass.Kern[(i * pass.Views) + v] : 0.0f);
                }
            }

            return lines;
        }

        private static void Clear(float[] width)
        {
            for (var v = 0; v < width.Length; v++)
            {
                width[v] = 0.0f;
            }
        }

        /// <summary>Whether adding atom i to the line, which is <c>width</c> wide at each view, passes the width at any view (the kerning with the atom before counts when the line has one).</summary>
        private static bool Passes(Pass pass, float[] width, int i, bool kerned, float maxWidth)
        {
            for (var v = 0; v < pass.Views; v++)
            {
                var at = (i * pass.Views) + v;
                if (width[v] + pass.Advance[at] + (kerned ? pass.Kern[at] : 0.0f) - pass.Trail[at] > maxWidth + pass.Slack[v] + 0.00001f)
                {
                    return true;
                }
            }

            return false;
        }

        private static TextLine Make(List<Atom> atoms, Pass pass, int start, int end, string code)
        {
            var line = new TextLine { Code = code };
            for (var i = start; i < end; i++)
            {
                line.Raw += atoms[i].Raw;
            }

            var widths = new float[pass.Views];
            Sum(pass, widths, start, end);
            var last = -1;
            for (var i = start; i < end; i++)
            {
                if (atoms[i].Kind != 2 && !(atoms[i].Kind == 0 && UnitsOf(atoms[i].Code) == 0))
                {
                    last = i;
                }
            }

            for (var v = 0; v < pass.Views; v++)
            {
                var trail = last >= 0 ? pass.Trail[(last * pass.Views) + v] : 0.0f;
                line.Width = Math.Max(line.Width, widths[v] - trail);
            }

            return line;
        }

        /// <summary>The advances of atoms start to end less one, with their kerning, at each view, into <c>width</c>.</summary>
        private static void Sum(Pass pass, float[] width, int start, int end)
        {
            Clear(width);
            for (var i = start; i < end; i++)
            {
                for (var v = 0; v < pass.Views; v++)
                {
                    width[v] += pass.Advance[(i * pass.Views) + v] + (pass.Partner[i] >= start ? pass.Kern[(i * pass.Views) + v] : 0.0f);
                }
            }
        }

        /// <summary>A text's size at a font and text height: the widest line, and the lines' count times the line's height; wrapped at <c>maxWidth</c> when it is above 0. An empty text is 0 by 0. As the game draws it on a window ScreenHeight high.</summary>
        internal static Vector2 Measure(string text, string font, float height, float maxWidth)
        {
            return Size(Layout(text, font, height, maxWidth), height);
        }

        /// <summary>The size a text needs on any window of the common heights and ScreenHeight: its widest line over them, and the lines' count of the layout that fits all of them, wrapped at <c>maxWidth</c> when it is above 0.</summary>
        internal static Vector2 MeasureWidest(string text, string font, float height, float maxWidth)
        {
            return Size(LayoutWidest(text, font, height, maxWidth), height);
        }

        /// <summary>How many letter advances a layout of a text works out, one for each letter at each window height it counts: what the cases pin to keep the cost linear in the letters and the heights.</summary>
        internal static int Cost(string text, string font, float height, bool widest)
        {
            var atoms = Atoms(text);
            return Work(atoms, font, height, Views(font, widest)).Advances;
        }

        private static Vector2 Size(List<TextLine> lines, float height)
        {
            var widest = 0.0f;
            for (var i = 0; i < lines.Count; i++)
            {
                widest = Math.Max(widest, lines[i].Width);
            }

            return new Vector2(widest, lines.Count * height * LineSpacing);
        }
    }
}
