using System;

namespace KittyTarot
{
    // The Pentacles' number cards: cream cats in the garden and the town, with gold star coins.
    internal static partial class Scenes
    {
        private static Picture PentaclesCard(int n)
        {
            switch (n)
            {
                case 2: return TwoOfPentacles();
                case 3: return ThreeOfPentacles();
                case 4: return FourOfPentacles();
                case 5: return FiveOfPentacles();
                case 6: return SixOfPentacles();
                case 7: return SevenOfPentacles();
                case 8: return EightOfPentacles();
                case 9: return NineOfPentacles();
                default: return TenOfPentacles();
            }
        }

        // A star coin centred on (cx, cy), nine pixels across.
        private static void Coin(Picture p, int cx, int cy) => Pip(p, Pentacles, cx, cy);

        // A wall of stone blocks over the whole mask: fill, and the lines between the blocks.
        private static void Blocks(Picture p, Mask wall, uint fill, uint lines)
        {
            p.Fill(wall, fill);
            p.Fill(wall.And(Where((x, y) => y % 8 == 3 || (x + (y + 4) / 8 % 2 * 5) % 10 == 2)), lines);
        }

        // Two of Pentacles: a cat in a tall hat juggles two coins inside a looping ribbon, while two
        // little ships ride the big waves behind.
        private static Picture TwoOfPentacles()
        {
            var p = new Picture(W, H);
            SuitSky(p, Pentacles);
            Sparkles(p, Palette.White, (5, 7), (44, 10), (33, 4));

            // The sea with its big waves, and the ships.
            Func<int, int> crest = x => 37 + (int)Math.Round(2.6 * Math.Sin(x * 0.5));
            p.Fill(Where((x, y) => y >= crest(x)), Palette.Blue2);
            p.Fill(Where((x, y) => y == crest(x) || (y == crest(x + 6) + 7 && x % 9 < 5)), Palette.Blue3);
            p.Fill(Where((x, y) => y == crest(x) - 1 && crest(x) <= 35), Palette.White);
            Boat(p, 8, crest(8) - 1);
            Boat(p, 41, crest(41) - 1);
            p.Fill(Where((x, y) => y >= 54), Palette.Mint2);
            p.Run(0, 54, W, Palette.Mint3);
            GroundBits(p, new[] { (3, 66), (44, 68) }, new[] { (8, 64), (40, 65), (24, 68) });

            // The cat and its hat.
            (int c, _) = SittingCat(p, 25, 27, Palette.Butter1, Eyes.Happy, Palette.White);
            Mask hat = Poly((c - 4.5f, 29), (c, 13), (c + 4.5f, 29));
            p.Blob(hat, Palette.Pink3);
            p.Fill(hat.Minus(hat.Edge()).And(Where((x, y) => y >= 26)), Palette.Pink4);
            p.Blob(Circle(c, 12, 1.6f), Palette.White);

            // The ribbon in a figure of eight round both coins, and the coins in its paws.
            var loop = new (float x, float y)[49];
            for (int k = 0; k <= 48; k++)
            {
                double t = k * Math.PI / 24, s = Math.Sin(t), d = 1 + s * s;
                loop[k] = ((float)(24.5 + 24 * Math.Cos(t) / d), (float)(50 + 28 * s * Math.Cos(t) / d));
            }
            p.Fill(Line(2f, loop), Palette.Mint4);
            Held(p, Pentacles, 10, 50);
            Held(p, Pentacles, 39, 50);
            p.Blob(Ellipse(14, 48, 19, 53), Palette.Butter1);
            p.Blob(Ellipse(30, 48, 35, 53), Palette.Butter1);
            return p;
        }

        // Three of Pentacles: a cat on a bench carves three coins over a new stone arch, and two more
        // hold up the plans.
        private static Picture ThreeOfPentacles()
        {
            var p = new Picture(W, H);
            SuitSky(p, Pentacles);
            Sparkles(p, Palette.White, (22, 30), (30, 26));
            p.Fill(Where((x, y) => y >= 52), Palette.Mint2);
            p.Run(0, 52, W, Palette.Mint3);

            // The wall with its arch, and the stone floor.
            Mask opening = Ellipse(8, 22, 41, 70).Or(Rect(8, 46, 41, H));
            Mask stone = Where((x, y) => true).Minus(opening);
            Blocks(p, stone, Palette.Peach1, Palette.Peach2);
            p.Fill(stone.Edge(true), Palette.Ink2);
            p.Fill(Where((x, y) => y >= 62), Palette.Peach2);
            p.Run(0, 62, W, Palette.Peach3);
            Coin(p, 25, 9);
            Coin(p, 14, 17);
            Coin(p, 36, 17);

            // The carver on its bench, mallet up.
            p.Blob(Rect(1, 49, 19, 51), Palette.Peach3);
            p.Blob(Rect(3, 52, 5, 62).Or(Rect(15, 52, 17, 62)), Palette.Peach3);
            p.Blob(Line(2.6f, (14, 41), (19, 35)), Palette.Butter1);
            SmallCat(p, 10, 27, Palette.Butter1, Eyes.Happy);
            Rod(p, Palette.Peach3, 19, 35, 21, 28);
            p.Blob(Rect(18, 24, 24, 28), Palette.Lav2);
            p.Blob(Ellipse(17, 33, 21, 37), Palette.Butter1);

            // Two cats with the plans.
            foreach ((int c, int top, uint fur, uint robe) in new[] { (30, 40, Palette.Peach1, Palette.Pink2), (42, 39, Palette.White, Palette.Lav2) })
            {
                SmallCat(p, c, top, fur, Eyes.Open);
                Mask body = Ellipse(c - 7, top + 8, c + 7, top + 22);
                p.Fill(body.Minus(body.Edge()).And(Where((x, y) => y >= top + 11 && y <= top + 18)), robe);
            }
            p.Blob(Rect(31, 52, 42, 59), Palette.White, Palette.Ink2);
            p.Fill(Ellipse(33, 54, 40, 62).Edge().And(Rect(33, 54, 40, 58)), Palette.Blue3);
            p.Blob(Ellipse(28, 53, 32, 57), Palette.Peach1);
            p.Blob(Ellipse(41, 53, 45, 57), Palette.White);
            return p;
        }

        // Four of Pentacles: a cat hugs one coin, balances another on its head and keeps a paw on two
        // more; the town is far behind it.
        private static Picture FourOfPentacles()
        {
            var p = new Picture(W, H);
            SuitSky(p, Pentacles);
            Sparkles(p, Palette.White, (6, 6), (43, 12));

            // The town.
            Cottage(p, 1, 46, Palette.Peach1, Palette.Pink3);
            p.Blob(Rect(11, 31, 15, 46), Palette.Lav1, Palette.Ink2);
            p.Fill(Poly((10, 31.5f), (13, 26), (16, 31.5f)), Palette.Pink3);
            p[13, 36] = Palette.Ink2;
            Castle(p, 36, 46);
            p.Fill(Where((x, y) => y >= 46), Palette.Mint2);
            p.Run(0, 46, W, Palette.Mint3);
            GroundBits(p, new[] { (4, 56), (44, 60) }, new[] { (8, 64), (41, 67), (45, 52) });

            // Two coins under its paws, the cat, the coin it hugs and the one on its head.
            Coin(p, 20, 57);
            Coin(p, 30, 57);
            (int c, _) = SittingCat(p, 25, 24, Palette.Butter1, Eyes.Happy, Palette.White);
            Held(p, Pentacles, c, 44);
            p.Blob(Ellipse(c - 8, 42, c - 3, 47), Palette.Butter1);
            p.Blob(Ellipse(c + 3, 42, c + 8, 47), Palette.Butter1);
            Coin(p, c, 19);
            return p;
        }

        // Five of Pentacles: two cats trudge through the snow past a glowing window with five coins
        // in it, one of them leaning on a little crutch.
        private static Picture FiveOfPentacles()
        {
            var p = new Picture(W, H);
            p.Fill(Palette.Lav3);
            p.Fill(Where((x, y) => y % 9 == 4 || (x + (y + 5) / 9 % 2 * 6) % 12 == 0), Palette.Lav4);

            // The window, its sill under snow.
            Mask window = Rect(11, 15, 39, 40).Or(Ellipse(11, 1, 39, 29));
            p.Blob(window, Palette.Butter1);
            Mask glass = window.Minus(window.Edge());
            p.Fill(glass.And(Where((x, y) => (x + y) % 8 == 0 || (x - y + 80) % 8 == 0)), Palette.Butter2);
            foreach ((int x, int y) in new[] { (25, 8), (18, 19), (32, 19), (18, 31), (32, 31) })
            {
                Coin(p, x, y);
            }
            p.Blob(Rect(9, 40, 41, 42), Palette.White, Palette.Ink2);

            // Snow on the ground and in the air.
            Mask snow = Where((x, y) => y >= 60 + (int)Math.Round(1.5 * Math.Sin(x * 0.4)));
            p.Fill(snow, Palette.White);
            p.Fill(snow.Edge(true), Palette.Blue2);
            p.Dots(Palette.Blue1, (6, 66), (7, 66), (30, 70), (31, 70), (44, 65), (45, 65), (18, 69));
            p.Dots(Palette.White, (3, 6), (7, 20), (4, 34), (44, 5), (46, 22), (43, 35), (47, 45), (20, 46), (40, 48), (2, 46), (22, 52), (45, 55));

            // The two cats in their woolly hats.
            p.Paste(WalkingCat(Palette.Lav1, Eyes.Open).Mirrored(), 24, 43);
            Rod(p, Palette.Peach3, 26, 70, 26, 60);
            Rod(p, Palette.Peach3, 24, 60, 28, 60);
            p.Blob(Ellipse(28, 46, 34, 50), Palette.Blue3);
            p.Dots(Palette.White, (31, 45));
            p.Paste(WalkingCat(Palette.Butter1, Eyes.Sleepy).Mirrored(), 1, 41);
            p.Blob(Ellipse(5, 44, 11, 48), Palette.Pink3);
            p.Dots(Palette.White, (8, 43));
            return p;
        }

        // Six of Pentacles: a cat with a pair of scales shares its coins with two kittens.
        private static Picture SixOfPentacles()
        {
            var p = new Picture(W, H);
            SuitSky(p, Pentacles);
            p.Fill(Where((x, y) => y >= 51), Palette.Mint2);
            p.Run(0, 51, W, Palette.Mint3);
            GroundBits(p, new[] { (22, 66), (27, 60) }, new[] { (24, 70), (20, 58), (30, 66) });
            foreach ((int x, int y) in new[] { (7, 10), (19, 7), (31, 7), (43, 10) })
            {
                Coin(p, x, y);
            }

            // The giver in its cape, an arm out each side.
            p.Blob(Poly((16, 34), (34, 34), (38, 53), (12, 53)), Palette.Pink3);
            p.Blob(Line(3f, (18, 39), (11, 27)), Palette.Butter1);
            p.Blob(Line(3f, (32, 39), (38, 38)), Palette.Butter1);
            SittingCat(p, 25, 21, Palette.Butter1, Eyes.Happy, Palette.White);

            // The scales hanging from one paw.
            p.Fill(Rect(4, 30, 16, 30).Or(Rect(10, 27, 10, 30)), Palette.Ink);
            foreach (int x in new[] { 4, 16 })
            {
                p.Fill(Line(1f, (x, 30), (x - 2, 36)).Or(Line(1f, (x, 30), (x + 2, 36))), Palette.Ink2);
                p.Blob(Poly((x - 3, 36.5f), (x + 3, 36.5f), (x + 1.5f, 39.4f), (x - 1.5f, 39.4f)), Palette.Butter3);
            }
            p.Blob(Ellipse(8, 23, 13, 28), Palette.Butter1);

            // A coin handed down to the kitten reaching up; the other kitten already has its own.
            Coin(p, 42, 40);
            p.Blob(Ellipse(35, 35, 40, 40), Palette.Butter1);
            LittleCat(p, 41, 50, Palette.White, Eyes.Open, armsUp: true);
            LittleCat(p, 9, 50, Palette.Peach1, Eyes.Happy);
            Coin(p, 9, 63);
            p.Blob(Ellipse(2, 61, 6, 65).Or(Ellipse(12, 61, 16, 65)), Palette.Peach1);
            return p;
        }

        // Seven of Pentacles: a cat in a straw hat leans on its hoe and looks at the coins growing on
        // its bush, six ripe and one fallen in the grass.
        private static Picture SevenOfPentacles()
        {
            var p = new Picture(W, H);
            SuitSky(p, Pentacles);
            Sparkles(p, Palette.White, (36, 8), (45, 19));
            Cloud(p, Palette.White, Palette.Mint2, (33, 16, 2.5f), (37, 14, 3.5f), (42, 16, 2.5f));
            p.Fill(Where((x, y) => y >= 56), Palette.Mint2);
            p.Run(0, 56, W, Palette.Mint3);
            GroundBits(p, new[] { (34, 68), (47, 60) }, new[] { (33, 61), (46, 69) });

            // The bush and its coins.
            Mask bush = Circle(6, 22, 8f).Or(Circle(18, 21, 8f)).Or(Circle(20, 34, 7f)).Or(Circle(5, 36, 9f))
                .Or(Circle(19, 48, 8f)).Or(Circle(6, 52, 9f)).Or(Circle(15, 60, 7f)).Or(Rect(0, 22, 18, 62));
            p.Blob(bush, Palette.Mint3, Palette.Mint4, border: false);
            p.Fill(bush.Minus(bush.Edge(true)).And(Where((x, y) => (x * 3 + y * 2) % 7 == 0)), Palette.Mint2);
            foreach ((int x, int y) in new[] { (7, 21), (19, 20), (21, 33), (8, 35), (20, 47), (8, 50) })
            {
                Coin(p, x, y);
            }
            Coin(p, 40, 65);

            // The gardener, its hat and the hoe it leans on.
            (int c, _) = SittingCat(p, 39, 27, Palette.Butter1, Eyes.Sleepy, Palette.White);
            p.Blob(Ellipse(c - 4, 22, c + 4, 28), Palette.Butter3);
            p.Blob(Rect(c - 8, 27, c + 8, 29), Palette.Butter3);
            p.Fill(Rect(c - 3, 26, c + 3, 26), Palette.Pink3);
            Rod(p, Palette.Peach3, 30, 44, 30, 66);
            p.Blob(Poly((30, 64), (30, 68), (25, 68), (27, 64)), Palette.Lav2);
            p.Blob(Ellipse(27, 41, 33, 46), Palette.Butter1);
            return p;
        }

        // Eight of Pentacles: a cat at its workbench carves a star into a coin; six finished ones
        // hang on the board beside it and the next waits under the bench.
        private static Picture EightOfPentacles()
        {
            var p = new Picture(W, H);
            SuitSky(p, Pentacles);
            Sparkles(p, Palette.White, (21, 8), (45, 6));
            Cloud(p, Palette.White, Palette.Mint2, (27, 13, 2.5f), (31, 11, 3.5f), (36, 13, 2.5f));
            p.Fill(Where((x, y) => y >= 62), Palette.Mint2);
            p.Run(0, 62, W, Palette.Mint3);
            GroundBits(p, new[] { (26, 67) }, new[] { (42, 68), (19, 66) });

            // The board with the finished coins.
            Mask board = Rect(2, -1, 16, 64);
            p.Blob(board, Palette.Peach2, Palette.Ink, border: false);
            p.Fill(board.Minus(board.Edge(true)).And(Where((x, y) => x == 5 || x == 13)), Palette.Peach3);
            for (int i = 0; i < 6; i++)
            {
                Coin(p, 9, 6 + i * 10);
            }

            // The cat, the bench, the coin it's working on and its little hammer.
            p.Blob(Line(3f, (41, 42), (45, 40)), Palette.Butter1);
            SittingCat(p, 34, 24, Palette.Butter1, Eyes.Open, Palette.White);
            p.Blob(Rect(21, 55, 23, 66).Or(Rect(45, 55, 47, 66)), Palette.Peach3);
            p.Blob(Rect(19, 51, 49, 54), Palette.Peach3);
            p.Fill(Rect(20, 52, 48, 52), Palette.Peach2);
            Held(p, Pentacles, 29, 45);
            p.Blob(Ellipse(32, 42, 37, 47), Palette.Butter1);
            Rod(p, Palette.Peach3, 45, 40, 46, 31);
            p.Blob(Rect(43, 27, 49, 31), Palette.Lav2);
            p.Blob(Ellipse(42, 38, 47, 43), Palette.Butter1);
            Coin(p, 34, 62);
            return p;
        }

        // Nine of Pentacles: a cat in a flowered gown stands in its garden with a little bird on its
        // paw, grapes and nine coins on the vines all round.
        private static Picture NineOfPentacles()
        {
            var p = new Picture(W, H);
            SuitSky(p, Pentacles);
            p.Fill(Where((x, y) => y >= 58), Palette.Mint2);
            p.Run(0, 58, W, Palette.Mint3);
            GroundBits(p, new[] { (14, 67), (30, 68) }, new[] { (22, 68), (34, 66) });

            // The vines: over the top and down both sides, with grapes.
            Mask vines = Where((x, y) => y < 12 + 2 * Math.Sin(x * 0.7)
                || (y > 10 && x > 37 - 2 * Math.Sin(y * 0.6))
                || (y > 38 && x < 12 + 2 * Math.Sin(y * 0.6)));
            p.Blob(vines, Palette.Mint3, Palette.Mint4, border: false);
            p.Fill(vines.Minus(vines.Edge(true)).And(Where((x, y) => (x * 3 + y * 2) % 7 == 0)), Palette.Mint2);
            foreach ((int x, int y) in new[] { (15, 14), (33, 15), (39, 25), (46, 37), (39, 49), (46, 61), (9, 52), (3, 66) })
            {
                foreach ((float dx, float dy) in new[] { (0f, 0f), (3f, 0f), (1.5f, 2.6f) })
                {
                    p.Blob(Circle(x + dx, y + dy, 1.6f), Palette.Lav3, Palette.Lav4);
                }
            }
            foreach ((int x, int y) in new[] { (8, 6), (25, 5), (42, 6), (44, 19), (44, 31), (44, 43), (44, 55), (6, 46), (6, 59) })
            {
                Coin(p, x, y);
            }

            // The cat in its gown, and the bird on its paw.
            p.Blob(Line(3f, (18, 43), (11, 38)), Palette.Butter1);
            Mask gown = Ellipse(15, 32, 33, 52).Or(Poly((17, 44), (31, 44), (39, 64), (9, 64)));
            p.Blob(gown, Palette.Butter2);
            Mask cloth = gown.Minus(gown.Edge());
            p.Fill(cloth.And(Where((x, y) => y >= 61)), Palette.Butter3);
            foreach ((int x, int y) in new[] { (22, 39), (17, 46), (27, 47), (21, 53), (31, 55), (13, 57), (25, 58) })
            {
                p.Stamp(Sprites.Flower, x, y, letter => letter == 'y' ? Palette.White : Palette.Pink3);
            }
            (int c, _) = CatHead(p, 16, 22, 32, 36, Palette.Butter1, Eyes.Happy);
            p.Stamp(Sprites.Flower, c + 4, 21, letter => letter == 'y' ? Palette.Butter3 : Palette.Pink3);
            p.Stamp(Sprites.TinyBird, 4, 28, Key(('k', Palette.Ink), ('b', Palette.Blue2), ('B', Palette.Blue3), ('y', Palette.Peach3)));
            p.Blob(Ellipse(7, 35, 12, 39), Palette.Butter1);
            return p;
        }

        // Ten of Pentacles: an old cat by the town gate with two puppies at its feet, the young ones
        // under the arch, and ten coins set in the stones.
        private static Picture TenOfPentacles()
        {
            var p = new Picture(W, H);
            SuitSky(p, Pentacles);
            Mask hill = Ellipse(6, 34, 44, 80);
            p.Fill(hill, Palette.Mint2);
            p.Fill(hill.Edge(true), Palette.Mint3);
            Castle(p, 19, 35);

            // The wall, its gateway and the ten coins.
            Mask opening = Ellipse(11, 14, 38, 60).Or(Rect(11, 37, 38, 57));
            Mask stone = Where((x, y) => y < 58).Minus(opening);
            Blocks(p, stone, Palette.Lav1, Palette.Lav2);
            p.Fill(stone.Edge(true), Palette.Ink2);
            p.Fill(Where((x, y) => y >= 58), Palette.Mint2);
            p.Run(0, 58, W, Palette.Mint3);
            foreach ((int x, int y) in new[] { (20, 7), (30, 7), (11, 12), (39, 12), (5, 21), (45, 21), (5, 31), (45, 31), (5, 41), (45, 41) })
            {
                Coin(p, x, y);
            }

            // The young ones under the arch.
            LittleCat(p, 22, 33, Palette.Peach1, Eyes.Happy);
            LittleCat(p, 33, 33, Palette.White, Eyes.Happy);

            // The old cat in its robe, leaning on a stick.
            (int c, _) = SittingCat(p, 9, 41, Palette.Lav2, Eyes.Sleepy, Palette.White);
            Mask body = Ellipse(c - 9, 51, c + 9, 71);
            Mask robe = body.Minus(body.Edge()).And(Where((x, y) => y >= 56 && y <= 66));
            p.Fill(robe, Palette.Pink3);
            p.Fill(robe.And(Where((x, y) => (x * 5 + y * 3) % 11 == 0)), Palette.Butter2);
            Rod(p, Palette.Peach3, 20, 70, 20, 55);
            p.Blob(Ellipse(17, 55, 22, 60), Palette.Lav2);

            // The puppies.
            Puppy(p, 30, 56, Palette.Peach1, Palette.Peach3);
            Puppy(p, 42, 55, Palette.White, Palette.Lav3);
            return p;
        }
    }
}
