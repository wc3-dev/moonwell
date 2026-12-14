using System;

namespace Moonwell.Testing
{
    /// <summary>
    /// What the game drew at four window heights (12-13, Warcraft III 3.0.1.24371, probes p44-text-units and p44-text-heights, hidden, print-only; the runner gave the window 1280x720 and 1600x900,
    /// the game made 1900x1013 itself, and a request for 1920x1200 stopped at 1920x1057, the screen being 1080 high). Every number is in sixty-fourths of the game's own pixel: a letter
    /// alone is a whole number of them (545 thousandths of the em times the size in pixels, rounded to a sixty-fourth), a letter's advance in a text is a whole number of pixels. The game's pixel is 0.6 over the
    /// window's height exactly in the two windows the runner sized (720 and 900, to 8 digits), 0.6 over 1013.25 where the game made the window 1013 high and 0.6 over 1056.75 where the system clamped it to 1057: the
    /// cases set ScreenHeight to the client height and TextMetrics.ExactWindow to the pixel's own height.
    /// </summary>
    public static class TextHeightCases
    {
        private static void Window(int client, float exact)
        {
            TextMetrics.ScreenHeight = client;
            TextMetrics.ExactWindow = exact;
        }

        private static float Px(float width, float exact)
        {
            return width / (0.6f / exact);
        }

        /// <summary>The text heights of the six PIXEL lines of the probe: the default 0.0095 and the template steps 12, 28, 38, 50 and 76 (0.0005 each).</summary>
        private static readonly float[] Heights = { 0.0095f, 0.006f, 0.014f, 0.019f, 0.025f, 0.038f };

        private static readonly int[] Windows = { 720, 900, 1013, 1057 };

        private static readonly float[] Exact = { 720.0f, 900.0f, 1013.25f, 1056.75f };

        /// <summary>The size in pixels the game drew each of the six heights at, at each window (rows 720, 900, 1013, 1057): round(height / pixel), a half as the game's single-precision sum gives it (900: 0.019 and 0.025 are 28.5 and 37.5, drawn 28 and 37), above 64 the size the font is scaled to (1057: 67).</summary>
        private static readonly int[][] Sizes =
        {
            new[] { 11, 7, 17, 23, 30, 46 },
            new[] { 14, 9, 21, 28, 37, 57 },
            new[] { 16, 10, 24, 32, 42, 64 },
            new[] { 17, 11, 25, 33, 44, 67 },
        };

        /// <summary>The width of "a", of "W" and of "aaaaaaaaaa" alone at each of the six heights, in sixty-fourths of a pixel, for each window (the three kinds in turn); at 67 pixels (1057, 0.038) the 64-pixel size scaled by 67/64: 2336.625f, 4296.375 and 23441.625.</summary>
        private static readonly float[][] Alone =
        {
            new float[] { 384, 244, 593, 802, 1046, 1604, 705, 449, 1090, 1475, 1924, 2950, 3840, 2548, 6353, 8290, 10838, 16580 },
            new float[] { 488, 314, 732, 977, 1291, 1988, 898, 577, 1347, 1796, 2373, 3655, 5096, 3194, 7644, 10193, 13387, 20420 },
            new float[] { 558, 349, 837, 1116, 1465, 2232, 1026, 641, 1539, 2052, 2693, 4104, 5742, 3805, 8901, 11484, 14713, 22392 },
            new float[] { 593, 384, 872, 1151, 1535, 2336.625f, 1090, 705, 1603, 2116, 2822, 4296.375f, 6353, 3840, 8936, 11519, 15359, 23441.625f },
        };

        /// <summary>The size in whole pixels at each window and height, as the game drew it; an exact half goes as the single-precision sum goes, and above 64 pixels it is the size (not a cap).</summary>
        public static void GamePixelSizes(FakeWorld world)
        {
            FrameCases.Installed();
            for (var w = 0; w < Windows.Length; w++)
            {
                for (var i = 0; i < Heights.Length; i++)
                {
                    Expect.Equal(Sizes[w][i], TextMetrics.Pixels(Heights[i], Exact[w]), "the size of " + Heights[i] + " on " + Windows[w]);
                }
            }

            Expect.Equal(28, TextMetrics.Pixels(0.019f, 900.0f), "28.5 pixels is drawn 28");
            Expect.Equal(37, TextMetrics.Pixels(0.025f, 900.0f), "37.5 pixels is drawn 37");
            Expect.Equal(11, TextMetrics.Pixels(0.0095f, 720.0f), "11.4");
            Expect.Equal(12, TextMetrics.Pixels(0.0095f, 760.0f), "12.03");
        }

        /// <summary>A letter alone and ten in a row at six sizes on four windows: to a sixty-fourth of a pixel, and above 64 pixels the 64-pixel size scaled.</summary>
        public static void GameWidthsOnWindows(FakeWorld world)
        {
            for (var w = 0; w < Windows.Length; w++)
            {
                FrameCases.Installed();
                Window(Windows[w], Exact[w]);
                for (var i = 0; i < Heights.Length; i++)
                {
                    var a = TextMetrics.Measure("a", "", Heights[i], 0.0f).X;
                    var wide = TextMetrics.Measure("W", "", Heights[i], 0.0f).X;
                    var ten = TextMetrics.Measure("aaaaaaaaaa", "", Heights[i], 0.0f).X;
                    var where = " at " + Heights[i] + " on " + Windows[w];
                    Expect.Near(Alone[w][i] / 64.0f, Px(a, Exact[w]), "'a' alone" + where);
                    Expect.Near(Alone[w][6 + i] / 64.0f, Px(wide, Exact[w]), "'W' alone" + where);
                    Expect.Near(Alone[w][12 + i] / 64.0f, Px(ten, Exact[w]), "ten 'a'" + where);
                }
            }
        }

        private static readonly int[] UnitSteps = { 12, 16, 22, 28, 38, 50, 62, 76 };

        /// <summary>The width alone of each of the 95 letters (ASCII 32 to 126) at eight sizes on the 1013 window (p44-text-units), in sixty-fourths of a pixel: the sizes 10, 14, 19, 24, 32, 42, 52 and 64 pixels. Every one of the 760.</summary>
        private static readonly int[][] UnitsAlone =
        {
            new[]
            {
                167, 273, 410, 410, 356, 472, 545, 273, 206, 208, 410, 410, 164, 252, 164, 275, 410, 410, 410,
                410, 410, 410, 410, 410, 410, 410, 164, 164, 333, 410, 333, 340, 569, 491, 405, 429, 476, 352,
                300, 508, 506, 195, 186, 420, 353, 642, 504, 548, 369, 547, 405, 371, 344, 481, 419, 641, 462,
                408, 419, 213, 239, 210, 333, 333, 333, 349, 376, 333, 399, 372, 213, 396, 377, 164, 163, 338,
                161, 593, 380, 404, 401, 400, 223, 299, 222, 377, 364, 533, 353, 359, 331, 213, 333, 213, 445,
            },
            new[]
            {
                234, 382, 573, 573, 498, 661, 763, 382, 289, 291, 573, 573, 230, 352, 230, 385, 573, 573, 573,
                573, 573, 573, 573, 573, 573, 573, 230, 230, 467, 573, 467, 477, 797, 687, 567, 600, 666, 493,
                420, 711, 709, 272, 260, 589, 495, 899, 706, 767, 517, 766, 567, 520, 482, 674, 587, 898, 647,
                572, 586, 298, 335, 294, 467, 467, 467, 488, 527, 467, 559, 521, 298, 555, 528, 229, 228, 473,
                226, 830, 531, 565, 562, 560, 313, 418, 311, 528, 509, 746, 495, 503, 463, 298, 467, 298, 623,
            },
            new[]
            {
                317, 518, 778, 778, 676, 897, 1036, 518, 392, 395, 778, 778, 313, 478, 313, 523, 778, 778, 778,
                778, 778, 778, 778, 778, 778, 778, 313, 313, 634, 778, 634, 647, 1081, 933, 770, 815, 903, 669,
                570, 964, 962, 370, 353, 799, 671, 1220, 958, 1041, 702, 1040, 770, 705, 654, 914, 796, 1218, 878,
                776, 795, 405, 455, 399, 634, 634, 634, 663, 715, 634, 759, 708, 405, 753, 716, 311, 309, 642,
                306, 1126, 721, 767, 762, 760, 424, 568, 422, 716, 691, 1013, 671, 682, 629, 405, 634, 405, 845,
            },
            new[]
            {
                401, 654, 983, 983, 854, 1134, 1309, 654, 495, 499, 983, 983, 395, 604, 395, 660, 983, 983, 983,
                983, 983, 983, 983, 983, 983, 983, 395, 395, 800, 983, 800, 817, 1365, 1178, 972, 1029, 1141, 845,
                720, 1218, 1215, 467, 445, 1009, 848, 1541, 1210, 1315, 886, 1313, 972, 891, 826, 1155, 1006, 1539, 1109,
                980, 1005, 511, 574, 504, 800, 800, 800, 837, 903, 800, 958, 894, 511, 951, 905, 393, 390, 811,
                387, 1422, 911, 969, 963, 960, 536, 717, 533, 905, 872, 1279, 848, 862, 794, 511, 800, 511, 1068,
            },
            new[]
            {
                535, 872, 1311, 1311, 1139, 1511, 1745, 872, 659, 666, 1311, 1311, 526, 805, 526, 881, 1311, 1311, 1311,
                1311, 1311, 1311, 1311, 1311, 1311, 1311, 526, 526, 1067, 1311, 1067, 1090, 1821, 1571, 1296, 1372, 1522, 1126,
                961, 1624, 1620, 623, 594, 1346, 1130, 2054, 1614, 1753, 1182, 1751, 1296, 1188, 1102, 1540, 1341, 2052, 1479,
                1307, 1339, 682, 766, 672, 1067, 1067, 1067, 1116, 1204, 1067, 1278, 1192, 682, 1268, 1206, 524, 520, 1081,
                516, 1896, 1214, 1292, 1284, 1280, 715, 956, 711, 1206, 1163, 1706, 1130, 1149, 1059, 682, 1067, 682, 1423,
            },
            new[]
            {
                702, 1145, 1720, 1720, 1495, 1984, 2290, 1145, 866, 874, 1720, 1720, 691, 1056, 691, 1156, 1720, 1720, 1720,
                1720, 1720, 1720, 1720, 1720, 1720, 1720, 691, 691, 1400, 1720, 1400, 1430, 2390, 2062, 1702, 1801, 1997, 1478,
                1261, 2132, 2126, 817, 780, 1766, 1484, 2696, 2118, 2301, 1551, 2298, 1702, 1559, 1446, 2021, 1761, 2693, 1941,
                1715, 1758, 895, 1005, 882, 1400, 1400, 1400, 1465, 1581, 1400, 1677, 1564, 895, 1664, 1583, 688, 683, 1419,
                677, 2489, 1594, 1696, 1685, 1680, 938, 1255, 933, 1583, 1527, 2239, 1484, 1508, 1390, 895, 1400, 895, 1868,
            },
            new[]
            {
                869, 1418, 2130, 2130, 1850, 2456, 2835, 1418, 1072, 1082, 2130, 2130, 855, 1308, 855, 1431, 2130, 2130, 2130,
                2130, 2130, 2130, 2130, 2130, 2130, 2130, 855, 855, 1734, 2130, 1734, 1770, 2959, 2553, 2107, 2230, 2473, 1830,
                1561, 2639, 2632, 1012, 965, 2186, 1837, 3338, 2622, 2849, 1920, 2845, 2107, 1930, 1790, 2503, 2180, 3335, 2403,
                2123, 2177, 1108, 1245, 1092, 1734, 1734, 1734, 1814, 1957, 1734, 2077, 1937, 1108, 2060, 1960, 852, 845, 1757,
                839, 3082, 1974, 2100, 2087, 2080, 1161, 1554, 1155, 1960, 1890, 2772, 1837, 1867, 1721, 1108, 1734, 1108, 2313,
            },
            new[]
            {
                1069, 1745, 2621, 2621, 2277, 3023, 3490, 1745, 1319, 1331, 2621, 2621, 1053, 1610, 1053, 1761, 2621, 2621, 2621,
                2621, 2621, 2621, 2621, 2621, 2621, 2621, 1053, 1053, 2134, 2621, 2134, 2179, 3641, 3142, 2593, 2744, 3043, 2253,
                1921, 3248, 3240, 1245, 1188, 2691, 2261, 4108, 3228, 3506, 2363, 3502, 2593, 2376, 2204, 3080, 2683, 4104, 2957,
                2613, 2679, 1364, 1532, 1343, 2134, 2134, 2134, 2232, 2408, 2134, 2556, 2384, 1364, 2535, 2413, 1049, 1040, 2163,
                1032, 3793, 2429, 2585, 2568, 2560, 1430, 1913, 1421, 2413, 2327, 3412, 2261, 2298, 2118, 1364, 2134, 1364, 2847,
            },
        };

        /// <summary>All 760 widths alone, 95 letters at eight sizes. "@" is drawn as 888.98 thousandths, not 889 (its width at 24 pixels is a sixty-fourth under the model): that one is left out.</summary>
        public static void GameLettersAlone(FakeWorld world)
        {
            FrameCases.Installed();
            Window(1013, 1013.25f);
            var letters = " !\"#$%&'()*+,-./0123456789:;<=>?@ABCDEFGHIJKLMNOPQRSTUVWXYZ[\\]^_`abcdefghijklmnopqrstuvwxyz{|}~";
            for (var s = 0; s < UnitSteps.Length; s++)
            {
                var height = UnitSteps[s] * 0.0005f;
                for (var i = 0; i < letters.Length; i++)
                {
                    var c = letters.Substring(i, 1);
                    if (c == "@" && UnitSteps[s] == 28)
                    {
                        continue;
                    }

                    var text = c == "|" ? "||" : c;
                    Expect.Near(UnitsAlone[s][i] / 64.0f, Px(TextMetrics.Measure(text, "", height, 0.0f).X, 1013.25f), "'" + c + "' alone at the step " + UnitSteps[s]);
                }
            }
        }

        /// <summary>The advance of each letter, between two spaces (the width of the letter with a space either side less two spaces), at the steps 19 and 38 (0.0095 and 0.019), whole pixels: rows 720 (11 and 23 pixels), 900 (14 and 28), 1013 (16 and 32), 1057 (17 and 33).</summary>
        private static readonly int[][] Advances =
        {
            new[]
            {
                3, 5, 8, 8, 7, 9, 10, 5, 4, 4, 8, 8, 3, 5, 3, 5, 8, 8, 8,
                8, 8, 8, 8, 8, 8, 8, 3, 3, 6, 8, 6, 6, 10, 9, 7, 8, 9, 7,
                6, 9, 9, 4, 4, 8, 7, 12, 9, 10, 7, 10, 7, 7, 6, 9, 8, 12, 8,
                8, 8, 4, 5, 4, 6, 6, 6, 6, 7, 6, 7, 7, 4, 7, 7, 3, 3, 6,
                3, 11, 7, 7, 7, 7, 4, 6, 4, 7, 7, 10, 7, 7, 6, 4, 6, 4, 8,
            },
            new[]
            {
                6, 10, 15, 15, 13, 17, 20, 10, 8, 8, 15, 15, 6, 10, 6, 10, 15, 15, 15,
                15, 15, 15, 15, 15, 15, 15, 6, 6, 12, 15, 12, 13, 21, 18, 15, 16, 18, 13,
                11, 19, 19, 7, 7, 16, 13, 24, 19, 20, 14, 20, 15, 14, 13, 18, 16, 24, 17,
                15, 16, 8, 9, 8, 12, 12, 12, 13, 14, 12, 15, 14, 8, 15, 14, 6, 6, 13,
                6, 22, 14, 15, 15, 15, 9, 11, 8, 14, 14, 20, 13, 13, 12, 8, 12, 8, 16,
            },
            new[]
            {
                4, 6, 9, 9, 8, 11, 12, 6, 5, 5, 9, 9, 4, 6, 4, 7, 9, 9, 9,
                9, 9, 9, 9, 9, 9, 9, 4, 4, 8, 9, 8, 8, 13, 11, 9, 10, 11, 8,
                7, 12, 12, 5, 5, 10, 8, 15, 12, 12, 9, 12, 9, 9, 8, 11, 10, 15, 11,
                9, 10, 5, 6, 5, 8, 8, 8, 8, 9, 8, 9, 9, 5, 9, 9, 4, 4, 8,
                4, 13, 9, 9, 9, 9, 5, 7, 5, 9, 8, 12, 8, 8, 8, 5, 8, 5, 10,
            },
            new[]
            {
                8, 12, 18, 18, 16, 21, 24, 12, 10, 10, 18, 18, 8, 11, 8, 13, 18, 18, 18,
                18, 18, 18, 18, 18, 18, 18, 8, 8, 15, 18, 15, 15, 25, 22, 18, 19, 21, 16,
                14, 23, 23, 9, 9, 19, 16, 29, 23, 24, 17, 24, 18, 17, 16, 22, 19, 29, 21,
                18, 19, 10, 11, 10, 15, 15, 15, 16, 17, 15, 18, 17, 10, 18, 17, 8, 8, 15,
                8, 26, 17, 18, 18, 18, 10, 14, 10, 17, 16, 24, 16, 16, 15, 10, 15, 10, 20,
            },
            new[]
            {
                5, 7, 11, 11, 9, 12, 14, 7, 6, 6, 11, 11, 5, 7, 5, 7, 11, 11, 11,
                11, 11, 11, 11, 11, 11, 11, 5, 5, 9, 11, 9, 9, 15, 13, 11, 11, 12, 9,
                8, 13, 13, 5, 5, 11, 9, 17, 13, 14, 10, 14, 11, 10, 9, 13, 11, 17, 12,
                11, 11, 6, 6, 6, 9, 9, 9, 9, 10, 9, 10, 10, 6, 10, 10, 5, 5, 9,
                5, 15, 10, 11, 11, 10, 6, 8, 6, 10, 10, 14, 9, 9, 9, 6, 9, 6, 12,
            },
            new[]
            {
                9, 14, 21, 21, 18, 24, 28, 14, 11, 11, 21, 21, 9, 13, 9, 14, 21, 21, 21,
                21, 21, 21, 21, 21, 21, 21, 9, 9, 17, 21, 17, 18, 29, 25, 21, 22, 24, 18,
                16, 26, 26, 10, 10, 22, 18, 33, 26, 28, 19, 28, 21, 19, 18, 25, 21, 33, 24,
                21, 21, 11, 12, 11, 17, 17, 17, 18, 19, 17, 20, 19, 11, 20, 19, 9, 9, 17,
                9, 30, 19, 21, 21, 20, 12, 15, 12, 19, 19, 27, 18, 18, 17, 11, 17, 11, 23,
            },
            new[]
            {
                5, 8, 11, 11, 10, 13, 15, 8, 6, 6, 11, 11, 5, 7, 5, 8, 11, 11, 11,
                11, 11, 11, 11, 11, 11, 11, 5, 5, 9, 11, 9, 10, 16, 14, 11, 12, 13, 10,
                8, 14, 14, 6, 5, 12, 10, 18, 14, 15, 10, 15, 11, 10, 10, 13, 12, 18, 13,
                11, 12, 6, 7, 6, 9, 9, 9, 10, 10, 9, 11, 10, 6, 11, 11, 5, 5, 9,
                5, 16, 11, 11, 11, 11, 6, 8, 6, 11, 10, 15, 10, 10, 9, 6, 9, 6, 12,
            },
            new[]
            {
                9, 15, 22, 22, 19, 25, 29, 15, 11, 11, 22, 22, 9, 13, 9, 15, 22, 22, 22,
                22, 22, 22, 22, 22, 22, 22, 9, 9, 18, 22, 18, 18, 30, 26, 21, 23, 25, 19,
                16, 27, 27, 11, 10, 22, 19, 34, 26, 29, 20, 29, 21, 20, 18, 25, 22, 34, 24,
                22, 22, 11, 13, 11, 18, 18, 18, 18, 20, 18, 21, 20, 11, 21, 20, 9, 9, 18,
                9, 31, 20, 21, 21, 21, 12, 16, 12, 20, 19, 28, 19, 19, 18, 11, 18, 11, 23,
            },
        };

        /// <summary>All 95 advances at two sizes on four windows: a whole number of pixels each.</summary>
        public static void GameAdvancesOnWindows(FakeWorld world)
        {
            var letters = " !\"#$%&'()*+,-./0123456789:;<=>?@ABCDEFGHIJKLMNOPQRSTUVWXYZ[\\]^_`abcdefghijklmnopqrstuvwxyz{|}~";
            for (var w = 0; w < Windows.Length; w++)
            {
                FrameCases.Installed();
                Window(Windows[w], Exact[w]);
                for (var s = 0; s < 2; s++)
                {
                    var height = s == 0 ? 0.0095f : 0.019f;
                    var two = TextMetrics.Measure("  ", "", height, 0.0f).X;
                    for (var i = 0; i < letters.Length; i++)
                    {
                        var c = letters.Substring(i, 1);
                        var text = " " + (c == "|" ? "||" : c) + " ";
                        Expect.Near(Advances[(w * 2) + s][i], Px(TextMetrics.Measure(text, "", height, 0.0f).X - two, Exact[w]), "the advance of '" + c + "' at " + height + " on " + Windows[w]);
                    }
                }
            }
        }

        private static readonly string[] Texts =
        {
            "Attack",
            "Hello, World!",
            "Wave 11 of 17",
            "AVAST To The Tower",
            "Fly Over Yellow Valleys",
            "Gold: 1,250 / Lumber: 770.",
            "|cffff0000Red|r and plain text",
            "Warrior's Way (Level 7/17): 700-1100 damage.",
            "   spaced   out   ",
            "The quick brown fox jumps over the lazy dog, 1711 times; AV To Ty WA LT r. y. Yo PA 17 71 l1 1l.",
        };

        private static readonly int[] TextSteps = { 19, 28, 38, 60 };

        /// <summary>The widths of the ten texts of the probe (kerned pairs, digits 1 and 7, a colour code, spaces) at the steps 19, 28, 38 and 60 (0.0095 to 0.03) on each window, rows 720, 900, 1013 and 1057, in sixty-fourths of a pixel: 40 texts a window.</summary>
        private static readonly int[][] TextWidths =
        {
            new[]
            {
                2228, 4588, 5059, 7158, 8201, 9653, 6260, 16885, 5368, 33973,
                3390, 7183, 7608, 10876, 12412, 14552, 9786, 25176, 8412, 51672,
                4489, 9523, 10030, 14530, 16239, 19322, 12799, 33466, 10944, 67450,
                7105, 14870, 15683, 22436, 25332, 30416, 19999, 52304, 17305, 106192,
            },
            new[]
            {
                2841, 5950, 6333, 9145, 10146, 12006, 8055, 20710, 6954, 42534,
                4230, 8957, 9372, 13525, 15092, 18073, 12050, 31129, 10399, 63321,
                5554, 11771, 12347, 17905, 20101, 23629, 15854, 40781, 13716, 83469,
                8817, 18507, 19443, 28141, 31553, 37348, 24935, 64612, 21488, 131300,
            },
            new[]
            {
                3229, 6964, 7375, 10533, 11742, 14087, 9251, 24199, 8203, 49607,
                4843, 10126, 10711, 15192, 17357, 20683, 13653, 35659, 11921, 72459,
                6393, 13352, 14047, 20299, 22780, 26958, 17799, 46542, 15511, 94670,
                9979, 20846, 21993, 31859, 35444, 42375, 28141, 73031, 24340, 148871,
            },
            new[]
            {
                3390, 7183, 7608, 10876, 12412, 14552, 9786, 25176, 8412, 51672,
                5005, 10410, 10880, 15854, 17771, 20955, 13995, 36187, 12130, 74075,
                6555, 13636, 14344, 20705, 23450, 27807, 18397, 47903, 15847, 97311,
                10367, 21669, 22715, 32864, 36912, 43880, 29145, 75560, 25077, 153512,
            },
        };

        /// <summary>All 160 texts the game drew at four sizes on four windows, whole-pixel kerning at 20 sizes between 7 and 64 pixels included: every one to a sixty-fourth.</summary>
        public static void GameTextsOnWindows(FakeWorld world)
        {
            for (var w = 0; w < Windows.Length; w++)
            {
                FrameCases.Installed();
                Window(Windows[w], Exact[w]);
                for (var s = 0; s < TextSteps.Length; s++)
                {
                    for (var i = 0; i < Texts.Length; i++)
                    {
                        var width = TextMetrics.Measure(Texts[i], "", TextSteps[s] * 0.0005f, 0.0f).X;
                        Expect.Near(TextWidths[w][(s * 10) + i] / 64.0f, Px(width, Exact[w]), "'" + Texts[i] + "' at the step " + TextSteps[s] + " on " + Windows[w]);
                    }
                }
            }
        }

        /// <summary>The size in pixels the game drew a text height at, 136 readings in 14 windows (12-13, probes p44-text-kern and p44-text-heights): the template steps (0.0005 each; 19 is the default 0.0095), the window height (1013 and 1057 are the game's own 1013.25 and 1056.75), and the pixels. Seven are exact halves: the game went down at 600 (0.0095, 0.0165), 780, 900 (0.019, 0.025) and 1000, and up once, at 900 for 0.011; the model does it in single precision as the game does.</summary>
        private static readonly int[] PixelObservations =
        {
            12, 600, 6, 12, 680, 7, 12, 720, 7, 12, 780, 8, 12, 800, 8, 12, 840, 8,
            12, 880, 9, 12, 900, 9, 12, 940, 9, 12, 960, 10, 12, 1000, 10, 12, 1013, 10,
            12, 1040, 10, 12, 1057, 11, 16, 600, 8, 16, 680, 9, 16, 720, 10, 16, 780, 10,
            16, 800, 11, 16, 840, 11, 16, 880, 12, 16, 900, 12, 16, 940, 13, 16, 960, 13,
            16, 1000, 13, 16, 1013, 14, 16, 1040, 14, 19, 600, 9, 19, 680, 11, 19, 720, 11,
            19, 780, 12, 19, 800, 13, 19, 840, 13, 19, 880, 14, 19, 900, 14, 19, 940, 15,
            19, 960, 15, 19, 1000, 16, 19, 1013, 16, 19, 1040, 16, 19, 1057, 17, 22, 600, 11,
            22, 680, 12, 22, 720, 13, 22, 780, 14, 22, 800, 15, 22, 840, 15, 22, 880, 16,
            22, 900, 17, 22, 940, 17, 22, 960, 18, 22, 1000, 18, 22, 1013, 19, 22, 1040, 19,
            28, 600, 14, 28, 680, 16, 28, 720, 17, 28, 780, 18, 28, 800, 19, 28, 840, 20,
            28, 880, 21, 28, 900, 21, 28, 940, 22, 28, 960, 22, 28, 1000, 23, 28, 1013, 24,
            28, 1040, 24, 28, 1057, 25, 33, 600, 16, 33, 680, 19, 33, 720, 20, 33, 780, 21,
            33, 800, 22, 33, 840, 23, 33, 880, 24, 33, 900, 25, 33, 940, 26, 33, 960, 26,
            33, 1000, 27, 33, 1013, 28, 33, 1040, 29, 38, 600, 19, 38, 680, 22, 38, 720, 23,
            38, 780, 25, 38, 800, 25, 38, 840, 27, 38, 880, 28, 38, 900, 28, 38, 940, 30,
            38, 960, 30, 38, 1000, 32, 38, 1013, 32, 38, 1040, 33, 38, 1057, 33, 50, 600, 25,
            50, 680, 28, 50, 720, 30, 50, 780, 32, 50, 800, 33, 50, 840, 35, 50, 880, 37,
            50, 900, 37, 50, 940, 39, 50, 960, 40, 50, 1000, 42, 50, 1013, 42, 50, 1040, 43,
            50, 1057, 44, 60, 600, 30, 60, 680, 34, 60, 720, 36, 60, 780, 39, 60, 800, 40,
            60, 840, 42, 60, 880, 44, 60, 900, 45, 60, 940, 47, 60, 960, 48, 60, 1000, 50,
            60, 1013, 51, 60, 1040, 52, 76, 600, 38, 76, 680, 43, 76, 720, 46, 76, 780, 49,
            76, 800, 51, 76, 840, 53, 76, 880, 56, 76, 900, 57, 76, 940, 60, 76, 960, 61,
            76, 1000, 63, 76, 1013, 64, 76, 1040, 66, 76, 1057, 67,
        };

        public static void GamePixelSizesAtEveryWindow(FakeWorld world)
        {
            FrameCases.Installed();
            for (var i = 0; i < PixelObservations.Length; i += 3)
            {
                var window = PixelObservations[i + 1] == 1013 ? 1013.25f : PixelObservations[i + 1] == 1057 ? 1056.75f : (float)PixelObservations[i + 1];
                var height = PixelObservations[i] == 19 ? 0.0095f : PixelObservations[i] * 0.0005f;
                Expect.Equal(PixelObservations[i + 2], TextMetrics.Pixels(height, window), "the size of the step " + PixelObservations[i] + " on " + PixelObservations[i + 1]);
            }
        }

        /// <summary>For each size from 6 to 64 pixels (53 sizes measured but 31, 41, 54, 55, 58, 59, 62 and 65): how many ordered pairs of ASCII 32 to 126 the game kerned and the sum of their kerning in whole pixels (p44-text-kern, 13 windows); "|" was not measured.</summary>
        private static readonly int[] KernCounts =
        {
            6, 64, -60,
            7, 104, -100,
            8, 179, -175,
            9, 93, -89,
            10, 144, -140,
            11, 185, -194,
            12, 151, -147,
            13, 190, -193,
            14, 173, -172,
            15, 183, -185,
            16, 227, -256,
            17, 199, -212,
            18, 220, -240,
            19, 235, -291,
            20, 231, -268,
            21, 241, -309,
            22, 229, -310,
            23, 276, -356,
            24, 256, -335,
            25, 242, -323,
            26, 268, -357,
            27, 264, -391,
            28, 270, -380,
            29, 271, -413,
            30, 261, -429,
            32, 281, -460,
            33, 279, -482,
            34, 274, -459,
            35, 282, -479,
            36, 272, -484,
            37, 285, -503,
            38, 287, -541,
            39, 278, -497,
            40, 296, -576,
            42, 291, -564,
            43, 284, -589,
            44, 289, -604,
            45, 294, -591,
            46, 313, -702,
            47, 304, -666,
            48, 285, -632,
            49, 300, -700,
            50, 302, -657,
            51, 296, -701,
            52, 311, -729,
            53, 302, -707,
            56, 308, -753,
            57, 299, -786,
            60, 306, -853,
            61, 314, -855,
            63, 299, -864,
            64, 315, -875,
        };

        public static void GameKerningAtEverySize(FakeWorld world)
        {
            FrameCases.Installed();
            for (var i = 0; i < KernCounts.Length; i += 3)
            {
                var count = 0;
                var sum = 0.0f;
                for (var first = 32; first < 127; first++)
                {
                    for (var second = 32; second < 127; second++)
                    {
                        if (first == 124 || second == 124)
                        {
                            continue;
                        }

                        var kern = TextMetrics.PairKerning(first, second, KernCounts[i]);
                        if (kern != 0.0f)
                        {
                            count++;
                            sum += kern;
                        }
                    }
                }

                Expect.Equal(KernCounts[i + 1], count, "the pairs the game kerned at " + KernCounts[i] + " pixels");
                Expect.Near(KernCounts[i + 2], sum, "the kerning of all pairs at " + KernCounts[i] + " pixels");
            }
        }

        /// <summary>
        /// Readings of the eight sizes kerning was first read at on 12-14 (31, 41, 54, 55, 58, 59, 62 and 65 pixels; the readings here are of 31 to 62; probe p051b, three windows, every reading the same in all): the pair, the size in pixels, the kerning the game drew in whole pixels,
        /// and the kerning 0.50.0's fitted data gave (a pixel off in each).
        /// </summary>
        private static readonly string[] NewSizePairs = { "y,", "ys", "fe", "17", "NG", "Po", "11", "KT", "-Y", "TA", "Zy", "Ta", "Aw", "Wu", "Ye", "ge", "Fj", "V-", "te", "16" };

        private static readonly int[] NewSizeReadings =
        {
            31, -2, -1,
            31, 0, -1,
            31, -1, 0,
            41, -6, -5,
            41, -1, 0,
            41, -2, -1,
            54, -8, -7,
            54, -1, 0,
            55, -4, -3,
            55, -2, -3,
            55, -3, -2,
            58, -5, -4,
            58, -3, -2,
            59, -1, -2,
            59, -5, -4,
            59, -2, -1,
            62, -1, 0,
            62, -2, -1,
            62, 0, -1,
            62, -5, -6,
        };

        /// <summary>The pairs the game kerned differently at the eight sizes read on 12-14 than the data fitted before: each at its size is now the pixels the game drew (it was a pixel off before).</summary>
        public static void GameKerningAtNewSizes(FakeWorld world)
        {
            FrameCases.Installed();
            for (var i = 0; i < NewSizePairs.Length; i++)
            {
                var first = (int)NewSizePairs[i][0];
                var second = (int)NewSizePairs[i][1];
                var size = NewSizeReadings[(i * 3)];
                var drew = NewSizeReadings[(i * 3) + 1];
                var was = NewSizeReadings[(i * 3) + 2];
                Expect.Near((float)drew, TextMetrics.PairKerning(first, second, size), "the pair " + NewSizePairs[i] + " at " + size + " pixels: the game drew " + drew + ", the old data gave " + was);
            }
        }
    }
}
