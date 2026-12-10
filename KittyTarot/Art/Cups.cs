using System;

namespace KittyTarot
{
    // The Cups' number cards: grey-blue cats and their friends by the water, with white teacups.
    internal static partial class Scenes
    {
        private static Picture CupsCard(int n)
        {
            switch (n)
            {
                case 2: return TwoOfCups();
                case 3: return ThreeOfCups();
                case 4: return FourOfCups();
                case 5: return FiveOfCups();
                case 6: return SixOfCups();
                case 7: return SevenOfCups();
                case 8: return EightOfCups();
                case 9: return NineOfCups();
                default: return TenOfCups();
            }
        }

        // Two of Cups: two cats share their teacups under a winged heart, a cottage on the hill behind.
        private static Picture TwoOfCups()
        {
            var p = new Picture(W, H);
            SuitSky(p, Cups);
            Sparkles(p, Palette.White, (5, 8), (44, 6), (7, 28), (43, 30));

            // The hills, the cottage and the grass.
            Mask hills = Ellipse(-12, 40, 34, 80).Or(Ellipse(18, 43, 64, 80));
            p.Fill(hills, Palette.Mint2);
            p.Fill(hills.Edge(true), Palette.Mint3);
            Cottage(p, 21, 43, Palette.Peach1, Palette.Pink3);
            GroundBits(p, new[] { (23, 62), (27, 68) }, new[] { (22, 67), (26, 58) });

            // The winged heart.
            Picture wing = CardFaces.Sprite(Sprites.Wing, Sprites.Two(Palette.White));
            p.Paste(wing, 10, 12);
            p.Paste(wing.Mirrored(), 33, 12);
            Mask heart = Circle(21.5f, 13, 3.8f).Or(Circle(27.5f, 13, 3.8f)).Or(Poly((18, 14.5f), (31, 14.5f), (24.5f, 22)));
            p.Blob(heart, Palette.Pink3);
            p.Fill(Circle(20.5f, 12, 1.1f), Palette.Pink1);

            // The two cats, a cup held out in each one's paw.
            SittingCat(p, 10, 37, Palette.Lav1, Eyes.Happy, Palette.White);
            SittingCat(p, 39, 37, Palette.Peach1, Eyes.Happy, Palette.White);
            p.Paste(CupPicture(), 14, 47);
            p.Paste(CupPicture().Mirrored(), 25, 47);
            p.Blob(Ellipse(14, 53, 19, 57), Palette.Lav1);
            p.Blob(Ellipse(30, 53, 35, 57), Palette.Peach1);
            Hearts(p, Palette.Pink3, (22, 41));
            return p;
        }

        // Three of Cups: three kittens in a garden lift their teacups high together.
        private static Picture ThreeOfCups()
        {
            var p = new Picture(W, H);
            SuitSky(p, Cups);
            Sparkles(p, Palette.White, (4, 6), (45, 8), (15, 16), (34, 14));
            Hearts(p, Palette.Pink3, (14, 26), (32, 24));
            p.Fill(Where((x, y) => y >= 58), Palette.Mint2);
            p.Run(0, 58, W, Palette.Mint3);
            GroundBits(p, new[] { (2, 61), (46, 62) }, new[] { (16, 60), (33, 61) });

            // Each holds its cup up over its head, a paw either side of the saucer.
            foreach ((int c, int top, uint fur) in new[] { (8, 48, Palette.Lav1), (42, 48, Palette.White), (25, 44, Palette.Blue2) })
            {
                int cy = top - 10;
                SmallCat(p, c, top, fur, Eyes.Happy);
                Pip(p, Cups, c, cy);
                p.Blob(Ellipse(c - 9, cy + 1, c - 5, cy + 5).Or(Ellipse(c + 4, cy + 1, c + 8, cy + 5)), fur);
            }

            // Fruit at their feet.
            p.Blob(Ellipse(14, 64, 20, 69), Palette.Peach3);
            p.Fill(Rect(17, 62, 17, 63), Palette.Mint4);
            foreach ((float x, float y) in new[] { (31f, 65f), (33.5f, 65f), (36f, 65f), (32f, 67.5f), (35f, 67.5f), (33.5f, 70f) })
            {
                p.Blob(Circle(x, y, 1.5f), Palette.Lav3);
            }
            return p;
        }

        // Four of Cups: a grumpy cat sits under a tree with its arms folded, three cups in front of it,
        // and doesn't see the paw from a cloud holding out a fourth.
        private static Picture FourOfCups()
        {
            var p = new Picture(W, H);
            SuitSky(p, Cups);
            Sparkles(p, Palette.White, (22, 5), (5, 46));

            // The tree and the grass.
            p.Blob(Rect(38, 26, 43, 58), Palette.Peach3);
            p.Fill(Rect(41, 27, 42, 57), Palette.Peach4);
            Mask leaves = Circle(40, 11, 9f).Or(Circle(31, 16, 6.5f)).Or(Circle(47, 19, 7f)).Or(Circle(37, 21, 6f));
            p.Blob(leaves, Palette.Mint3, Palette.Mint4, border: false);
            p.Fill(leaves.Minus(leaves.Edge(true)).And(Where((x, y) => (x * 3 + y * 2) % 7 == 0)), Palette.Mint2);
            p.Fill(Where((x, y) => y >= 54), Palette.Mint2);
            p.Run(0, 54, W, Palette.Mint3);
            GroundBits(p, new[] { (3, 58), (45, 62) }, new[] { (14, 57), (46, 68) });

            // The cat with its arms folded.
            SittingCat(p, 29, 30, Palette.Lav1, Eyes.Stern, Palette.White);
            p.Blob(Line(3.4f, (23, 49), (35, 49)), Palette.Lav1);

            // Three cups on the grass, and the fourth held out from the cloud.
            Pip(p, Cups, 9, 65);
            Pip(p, Cups, 21, 67);
            Pip(p, Cups, 33, 65);
            Pip(p, Cups, 16, 21);
            PawFromCloud(p, 13, 28);
            return p;
        }

        // Five of Cups: a cat in a dark cloak hangs its head over three spilt cups and hasn't noticed
        // the two still standing behind it; a river, a bridge and a little castle beyond.
        private static Picture FiveOfCups()
        {
            var p = new Picture(W, H);
            p.Gradient((0f, Palette.Lav2), (0.4f, Palette.Blue1), (1f, Palette.Blue1));

            // The far bank with its castle, the river and the bridge.
            Mask far = Ellipse(-12, 15, 28, 40).Or(Ellipse(20, 18, 64, 40)).And(Where((x, y) => y < 28));
            p.Fill(far, Palette.Lav1);
            p.Fill(far.Edge(true), Palette.Lav3);
            Castle(p, 33, 27);
            p.Fill(Where((x, y) => y >= 27 && y < 39), Palette.Blue2);
            p.Run(0, 27, W, Palette.Blue3);
            Waves(p, Palette.Blue3, (20, 31, 5), (38, 34, 6), (24, 36, 4));
            Mask bridge = Rect(-1, 28, 15, 34).Minus(Circle(3, 35, 3.6f)).Minus(Circle(11, 35, 3.6f));
            p.Blob(bridge, Palette.Lav1, Palette.Ink2, border: false);
            p.Fill(Where((x, y) => y >= 39), Palette.Mint2);
            p.Run(0, 39, W, Palette.Mint3);

            // The two cups still standing.
            Pip(p, Cups, 37, 47);
            Pip(p, Cups, 44, 55);

            // The cat, from behind.
            BackCat(p, 19, 30, Palette.Lav1, tailRight: false, cloak: Palette.Ink2);

            // The three knocked over, their tea spilt.
            foreach ((int x, int y) in new[] { (8, 57), (21, 62), (35, 59) })
            {
                Mask puddle = Ellipse(x - 7, y + 4, x + 3, y + 9);
                p.Fill(puddle, Palette.Peach2);
                p.Fill(puddle.Edge(), Palette.Peach3);
                p.Stamp(Sprites.CupTipped, x, y, Key(('k', Palette.Ink), ('T', Palette.Peach2), ('w', Palette.White), ('P', Palette.Pink3)));
            }
            return p;
        }

        // Six of Cups: in an old village a kitten gives a smaller one a teacup full of flowers; five
        // more cups of flowers stand about.
        private static Picture SixOfCups()
        {
            var p = new Picture(W, H);
            SuitSky(p, Cups);
            Sparkles(p, Palette.White, (4, 5), (22, 9));

            // The village: a tower and two cottages.
            p.Blob(Rect(39, 12, 46, 40), Palette.Lav1, Palette.Ink2);
            p.Blob(Poly((37.5f, 12.5f), (42.5f, 4), (47.5f, 12.5f)), Palette.Pink3, Palette.Ink2);
            p.Fill(Rect(42, 18, 43, 21).Or(Rect(42, 28, 43, 31)), Palette.Ink2);
            Cottage(p, 28, 40, Palette.Peach1, Palette.Pink3);
            Cottage(p, 17, 40, Palette.Cream, Palette.Blue3);
            p.Fill(Where((x, y) => y >= 40), Palette.Mint2);
            p.Run(0, 40, W, Palette.Mint3);
            p.Fill(Poly((30, 41), (34, 41), (40, 73), (22, 73)), Palette.Butter1);

            // A cup on the old stone post.
            p.Blob(Rect(1, 41, 10, 58), Palette.Lav2);
            p.Fill(Rect(2, 42, 9, 43), Palette.Lav1);
            Pip(p, Cups, 6, 37);
            CupFlower(p, 6, 37, Palette.White);

            // The big kitten hands the little one a cup of flowers.
            SmallCat(p, 19, 33, Palette.Lav1, Eyes.Happy);
            LittleCat(p, 41, 40, Palette.White, Eyes.Open, armsUp: true);
            Pip(p, Cups, 31, 47);
            CupFlower(p, 31, 47, Palette.White);
            CupFlower(p, 34, 48, Palette.Pink3);
            p.Blob(Line(3f, (23, 47), (26, 49)), Palette.Lav1);
            p.Blob(Ellipse(24, 48, 28, 52), Palette.Lav1);

            // Four more along the front.
            foreach ((int x, uint petals) in new[] { (7, Palette.Pink3), (19, Palette.White), (31, Palette.Pink3), (43, Palette.White) })
            {
                Pip(p, Cups, x, 67);
                CupFlower(p, x, 67, petals);
            }
            return p;
        }

        // Seven of Cups: a cat gazes up at seven teacups floating on clouds, each with a different
        // daydream in it: a castle, a star, a heart, a fish, jewels, a mouse and a wreath.
        private static Picture SevenOfCups()
        {
            var p = new Picture(W, H);
            p.Gradient((0f, Palette.Lav3), (0.45f, Palette.Lav2), (1f, Palette.Blue1));
            p.Dots(Palette.Lav1, (3, 3), (17, 2), (33, 3), (47, 5), (25, 20), (3, 30), (46, 31), (25, 36));

            (int x, int y)[] cups = { (9, 13), (25, 11), (41, 13), (16, 28), (34, 28), (7, 43), (43, 43) };
            for (int i = 0; i < cups.Length; i++)
            {
                (int x, int y) = cups[i];
                Cloud(p, Palette.White, Palette.Lav2, (x - 5, y + 5, 3f), (x, y + 6, 3.5f), (x + 5, y + 5, 3f));
                switch (i)
                {
                    case 0:   // a castle tower
                        p.Blob(Rect(x - 2, y - 9, x + 1, y - 3), Palette.Lav1);
                        p.Blob(Poly((x - 3.5f, y - 8.5f), (x - 0.5f, y - 13), (x + 2.5f, y - 8.5f)), Palette.Pink3);
                        break;
                    case 1:   // a star
                        p.Blob(Mask.Star(W, H, x - 0.5f, y - 7, 4.2f, 1.9f, 5), Palette.Butter2);
                        break;
                    case 2:   // a heart
                        p.Stamp(Sprites.Heart7, x - 4, y - 10, Sprites.Two(Palette.Pink3));
                        break;
                    case 3:   // a fish
                        p.Blob(Ellipse(x - 5, y - 11, x + 1, y - 6).Or(Poly((x + 1, y - 8.5f), (x + 4.5f, y - 12), (x + 4.5f, y - 5))), Palette.Peach2);
                        p.Dots(Palette.Ink, (x - 3, y - 9));
                        break;
                    case 4:   // jewels
                        p.Stamp(Sprites.Gem4, x - 4, y - 8, letter => letter == 'w' ? Palette.White : Palette.Pink3);
                        p.Stamp(Sprites.Gem4, x, y - 9, letter => letter == 'w' ? Palette.White : Palette.Blue3);
                        p.Stamp(Sprites.Gem4, x - 2, y - 12, letter => letter == 'w' ? Palette.White : Palette.Butter3);
                        break;
                    case 5:   // a mouse
                        p.Blob(Circle(x - 3.5f, y - 9, 1.8f).Or(Circle(x + 2.5f, y - 9, 1.8f)), Palette.Pink2);
                        p.Blob(Ellipse(x - 4, y - 9, x + 3, y - 3), Palette.Lav1);
                        p.Dots(Palette.Ink, (x - 2, y - 6), (x + 1, y - 6));
                        p.Dots(Palette.Pink3, (x - 1, y - 5), (x, y - 5));
                        break;
                    default:  // a wreath
                        Mask wreath = Circle(x - 0.5f, y - 7.5f, 4.2f).Minus(Circle(x - 0.5f, y - 7.5f, 1.8f));
                        p.Blob(wreath, Palette.Mint3, Palette.Mint4);
                        p.Dots(Palette.Pink3, (x - 3, y - 10), (x + 2, y - 6));
                        break;
                }
                Pip(p, Cups, x, y);
            }

            // The dreamer, from behind.
            BackCat(p, 25, 49, Palette.Ink2, tailRight: true);
            return p;
        }

        // Eight of Cups: under a sleepy moon a cat in a red cloak walks off with its stick towards the
        // mountains, leaving eight stacked teacups behind.
        private static Picture EightOfCups()
        {
            var p = new Picture(W, H);
            p.Gradient((0f, Palette.Lav4), (0.35f, Palette.Lav3), (0.7f, Palette.Lav2), (1f, Palette.Lav2));
            p.Dots(Palette.Lav1, (4, 4), (14, 10), (24, 5), (46, 20), (5, 20), (30, 15));

            // The moon.
            p.Fill(Circle(39, 10, 8.5f).And(Where((x, y) => (x + y) % 2 == 0)), Palette.Lav2);
            p.Blob(Circle(39, 10, 6.2f), Palette.Butter1);
            p.Dots(Palette.Ink, (36, 10), (37, 11), (38, 10), (41, 10), (42, 11), (43, 10));
            p.Dots(Palette.Pink2, (35, 12), (44, 12));

            // The mountains, the water and the shore.
            Mask peaks = Poly((-2, 46), (6, 29), (12, 37), (20, 24), (28, 37), (36, 28), (44, 38), (52, 30), (52, 46));
            p.Fill(peaks, Palette.Lav2);
            (int x, int y)[] tops = { (6, 29), (20, 24), (36, 28) };
            p.Fill(peaks.And(Where((x, y) => Array.Exists(tops, k => y <= k.y + 3 + (x + y) % 2 && Math.Abs(x - k.x) <= 4))), Palette.White);
            p.Fill(peaks.Edge(true), Palette.Lav4);
            p.Fill(Where((x, y) => y >= 44), Palette.Blue3);
            p.Run(0, 44, W, Palette.Blue4);
            Waves(p, Palette.Blue4, (3, 48, 5), (14, 51, 4));
            Mask shore = Poly((22, 46), (52, 42), (52, 73), (-2, 73), (-2, 55), (10, 53));
            p.Fill(shore, Palette.Lav1);
            p.Fill(shore.Edge(true), Palette.Lav3);

            // The cat walking away with its stick.
            p.Blob(Line(2f, (44, 30), (43, 51)), Palette.Peach3);
            KittenBack(p, 30, 33, Palette.Lav1, Palette.Pink4, Palette.Pink3, tailRight: false);
            p.Blob(Ellipse(41, 39, 45, 43), Palette.Lav1);

            // The eight cups left behind: five and three, with a gap.
            foreach (int x in new[] { 10, 19, 37 })
            {
                Pip(p, Cups, x, 59);
            }
            foreach (int x in new[] { 6, 15, 24, 33, 42 })
            {
                Pip(p, Cups, x, 67);
            }
            return p;
        }

        // Nine of Cups: a very pleased round cat in a red cap sits with its arms folded in front of
        // nine teacups set out on a blue cloth.
        private static Picture NineOfCups()
        {
            var p = new Picture(W, H);
            p.Gradient((0f, Palette.Butter1), (0.6f, Palette.Butter1), (1f, Palette.Peach1));
            p.Fill(Where((x, y) => y >= 64), Palette.Peach2);
            p.Run(0, 64, W, Palette.Peach3);

            // The cloth over two shelves, and the nine cups on them.
            Mask cloth = Rect(-1, 14, 50, 36);
            for (int x = 2; x < W; x += 6)
            {
                cloth = cloth.Or(Circle(x + 0.5f, 36, 3f));
            }
            p.Blob(cloth, Palette.Blue2, Palette.Ink, border: false);
            p.Fill(cloth.Minus(cloth.Edge(true)).And(Where((x, y) => x % 6 == 5 && y > 29)), Palette.Blue3);
            p.Fill(Rect(0, 15, 49, 15).Or(Rect(0, 28, 49, 28)), Palette.Blue1);
            p.Fill(Rect(0, 29, 49, 29), Palette.Blue3);
            foreach (int x in new[] { 5, 15, 25, 35, 45 })
            {
                Pip(p, Cups, x, 10);
            }
            foreach (int x in new[] { 10, 20, 30, 40 })
            {
                Pip(p, Cups, x, 24);
            }

            // The cat on its bench.
            p.Blob(Rect(8, 60, 41, 66), Palette.Peach3);
            p.Fill(Rect(9, 61, 40, 61), Palette.Peach2);
            (int c, _) = SittingCat(p, 25, 37, Palette.Lav1, Eyes.Happy, Palette.White);
            p.Blob(Line(3.4f, (19, 56), (31, 56)), Palette.Lav1);
            p.Blob(Ellipse(c - 6, 32, c + 6, 39).And(Where((x, y) => y <= 37)), Palette.Pink4);
            p.Blob(Line(2f, (c + 4, 33), (c + 8, 28)), Palette.White);
            return p;
        }

        // Ten of Cups: a cat family under a rainbow of ten teacups, their cottage behind them.
        private static Picture TenOfCups()
        {
            var p = new Picture(W, H);
            SuitSky(p, Cups);

            // The rainbow.
            uint[] bands = { Palette.Pink2, Palette.Peach2, Palette.Butter2, Palette.Mint2, Palette.Blue3, Palette.Lav3 };
            for (int k = 0; k < bands.Length; k++)
            {
                Mask ring = Ellipse(k * 2, 4 + k * 2, 49 - k * 2, 80 - k * 2).Minus(Ellipse(k * 2 + 2, 6 + k * 2, 47 - k * 2, 78 - k * 2));
                p.Fill(ring.And(Where((x, y) => y < 46)), bands[k]);
            }

            // The meadow and the cottage.
            p.Fill(Where((x, y) => y >= 45), Palette.Mint2);
            p.Run(0, 45, W, Palette.Mint3);
            Cottage(p, 21, 45, Palette.Peach1, Palette.Pink3);
            GroundBits(p, new[] { (2, 50), (45, 68) }, new[] { (38, 66), (4, 68), (46, 52) });

            // Ten cups along the rainbow.
            (int x, int y)[] cups = { (21, 11), (28, 11), (15, 15), (34, 15), (11, 21), (38, 21), (8, 27), (41, 27), (7, 34), (42, 34) };
            foreach ((int x, int y) in cups)
            {
                Pip(p, Cups, x, y);
            }

            // The family: the parents with their backs to us and a paw each in the air, two kittens dancing.
            p.Blob(Line(3f, (5, 60), (2, 50)), Palette.Lav1);
            p.Blob(Line(3f, (35, 60), (38, 50)), Palette.White);
            BackCat(p, 12, 45, Palette.Lav1, tailRight: false);
            BackCat(p, 28, 45, Palette.White, tailRight: true);
            LittleCat(p, 43, 50, Palette.Blue2, Eyes.Happy, armsUp: true);
            LittleCat(p, 20, 56, Palette.Lav2, Eyes.Happy, armsUp: true);
            return p;
        }
    }
}
