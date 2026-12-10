using System;

namespace KittyTarot
{
    // The Swords' number cards: white cats under a windy lavender sky. The hard cards are kept gentle:
    // nobody is hurt, only worried, tired or fast asleep.
    internal static partial class Scenes
    {
        private static Picture SwordsCard(int n)
        {
            switch (n)
            {
                case 2: return TwoOfSwords();
                case 3: return ThreeOfSwords();
                case 4: return FourOfSwords();
                case 5: return FiveOfSwords();
                case 6: return SixOfSwords();
                case 7: return SevenOfSwords();
                case 8: return EightOfSwords();
                case 9: return NineOfSwords();
                default: return TenOfSwords();
            }
        }

        // Two of Swords: a blindfolded cat sits by the sea under a crescent moon, two swords crossed
        // over its chest.
        private static Picture TwoOfSwords()
        {
            var p = new Picture(W, H);
            p.Gradient((0f, Palette.Lav3), (0.5f, Palette.Lav2), (1f, Palette.Lav2));
            p.Dots(Palette.Lav1, (5, 5), (15, 12), (28, 4), (22, 17), (46, 23), (3, 21));
            p.Blob(Circle(40, 10, 5.5f).Minus(Circle(42.5f, 8.5f, 4.8f)), Palette.Butter1, Palette.Ink, border: false);

            // The sea with two rocks in it, and the shore.
            p.Fill(Where((x, y) => y >= 38), Palette.Blue3);
            p.Run(0, 38, W, Palette.Blue4);
            Waves(p, Palette.Blue4, (14, 42, 5), (34, 45, 5), (3, 50, 4), (40, 52, 6));
            Mask rocks = Ellipse(1, 34, 9, 48).Or(Ellipse(40, 32, 48, 48)).And(Where((x, y) => y <= 41));
            p.Blob(rocks, Palette.Lav2, Palette.Lav4);
            p.Fill(Where((x, y) => y >= 60), Palette.Lav1);
            p.Run(0, 60, W, Palette.Lav3);
            p.Blob(Rect(12, 54, 37, 63), Palette.Lav2);
            p.Fill(Rect(13, 55, 36, 55), Palette.Lav1);

            // The cat, its blindfold, and the two swords.
            (int c, int eyeY) = SittingCat(p, 25, 26, Palette.White, Eyes.Sleepy);
            Blindfold(p, c - 8, 26, c + 8, 40, eyeY, Palette.Lav4);
            Sword(p, 2, 28, 31, 57);
            Sword(p, 47, 28, 18, 57);
            p.Blob(Ellipse(26, 51, 31, 56), Palette.White);
            p.Blob(Ellipse(18, 51, 23, 56), Palette.White);
            return p;
        }

        private static void ThreeSwords(Picture p)
        {
            Sword(p, 24.5f, 58, 24.5f, 7);
            Sword(p, 39, 56, 9, 13);
            Sword(p, 10, 56, 40, 13);
        }

        // Three of Swords: three swords stuck in a big plush heart under the rain clouds; a kitten
        // peeks up at it.
        private static Picture ThreeOfSwords()
        {
            var p = new Picture(W, H);
            p.Gradient((0f, Palette.Lav3), (0.4f, Palette.Lav2), (1f, Palette.Lav1));
            ShadedCloud(p, Palette.Lav1, Palette.Lav3, Palette.Lav2, (3, 3, 5f), (12, 1, 6f), (21, 3, 5f), (30, 1, 6f), (39, 3, 5f), (47, 2, 5f));
            foreach ((int x, int y) in new[] { (5, 13), (45, 15), (3, 29), (47, 33), (7, 45), (43, 47), (17, 12), (34, 13), (45, 60), (30, 64) })
            {
                p.Dots(Palette.Blue3, (x, y), (x, y + 1), (x - 1, y + 2));
            }

            // The swords go in at the top of the heart and come out below it.
            ThreeSwords(p);
            Mask heart = Circle(17.5f, 28, 8.5f).Or(Circle(31.5f, 28, 8.5f)).Or(Poly((9.6f, 31.5f), (39.4f, 31.5f), (24.5f, 50)));
            p.Blob(heart, Palette.Pink3);
            Mask plush = heart.Minus(heart.Edge());
            p.Fill(plush.And(Where((x, y) => y >= 42)), Palette.Pink4);
            p.Fill(Circle(13.5f, 24.5f, 2f), Palette.Pink1);
            var front = new Picture(W, H);
            ThreeSwords(front);
            p.Paste(front, 0, 0, Where((x, y) => y <= 25));

            // Its sleepy face, and a plaster.
            p.Dots(Palette.Ink, (17, 33), (18, 34), (19, 33), (29, 33), (30, 34), (31, 33), (23, 37), (24, 36), (25, 36), (26, 37));
            p.Dots(Palette.Pink1, (15, 36), (16, 36), (32, 36), (33, 36));
            p.Blob(Rect(31, 40, 35, 42), Palette.Cream, Palette.Ink2);

            // The kitten peeking up from the corner.
            (int c, _) = CatHead(p, 3, 61, 15, 74, Palette.White, Eyes.Sleepy);
            p.Blob(Ellipse(c + 6, 67, c + 11, 73), Palette.White);
            return p;
        }

        // Four of Swords: a cat fast asleep on a stone bed under a coloured window, three swords hung
        // on the wall and one along the side of the bed.
        private static Picture FourOfSwords()
        {
            var p = new Picture(W, H);
            p.Fill(Palette.Lav1);
            p.Fill(Where((x, y) => y % 9 == 4 || (x + (y + 5) / 9 % 2 * 6) % 12 == 0), Palette.Lav2);

            // The window.
            Mask window = Rect(4, 9, 17, 28).Or(Circle(10.5f, 9, 7f));
            p.Blob(window, Palette.Blue2);
            Mask glass = window.Minus(window.Edge());
            p.Fill(glass.And(Where((x, y) => ((x + 1) / 5 + (y + 2) / 5) % 3 == 0)), Palette.Pink2);
            p.Fill(glass.And(Where((x, y) => ((x + 1) / 5 + (y + 2) / 5) % 3 == 1)), Palette.Butter2);
            p.Fill(glass.And(Where((x, y) => (x + 1) % 5 == 0 || (y + 2) % 5 == 0)), Palette.Ink2);

            // Three swords on the wall.
            foreach (int x in new[] { 26, 34, 42 })
            {
                Sword(p, x, 30, x, 5);
            }

            // The floor, the stone bed with the fourth sword, and the pillow.
            p.Fill(Where((x, y) => y >= 63), Palette.Lav3);
            p.Run(0, 63, W, Palette.Lav4);
            p.Blob(Rect(4, 50, 45, 63), Palette.Lav2);
            p.Fill(Rect(5, 51, 44, 51), Palette.Lav1);
            Sword(p, 10, 57, 40, 57);
            p.Blob(Ellipse(3, 41, 22, 51), Palette.Pink2);

            // The sleeper, curled up under a blanket with its head on the pillow.
            p.Blob(Line(2.6f, (40, 47), (44, 45), (44, 40)), Palette.White);
            Mask body = Ellipse(14, 38, 43, 50);
            p.Blob(body, Palette.White);
            Mask blanket = body.Minus(body.Edge()).And(Where((x, y) => x >= 27));
            p.Fill(blanket, Palette.Blue2);
            p.Fill(blanket.And(Where((x, y) => x <= 28)), Palette.Blue1);
            p.Fill(blanket.And(Where((x, y) => x > 30 && (x + y * 2) % 6 == 0)), Palette.Blue3);
            CatHead(p, 7, 36, 21, 48, Palette.White, Eyes.Sleepy);
            p.Blob(Ellipse(19, 45, 24, 50).Or(Ellipse(23, 46, 28, 50)), Palette.White);
            foreach ((int x, int y) in new[] { (23, 35), (29, 32) })
            {
                p.Dots(Palette.Lav4, (x, y), (x + 1, y), (x + 2, y), (x + 1, y + 1), (x, y + 2), (x + 1, y + 2), (x + 2, y + 2));
            }
            return p;
        }

        // Five of Swords: a cat very pleased with itself keeps three swords while two others walk
        // away, their two swords left on the sand; ragged clouds over the sea.
        private static Picture FiveOfSwords()
        {
            var p = new Picture(W, H);
            p.Gradient((0f, Palette.Lav3), (0.35f, Palette.Lav2), (0.6f, Palette.Lav1), (1f, Palette.Lav1));
            ShadedCloud(p, Palette.Lav2, Palette.Lav4, Palette.Lav3, (22, 5, 3.5f), (28, 3, 4.5f), (35, 6, 4f), (41, 4, 3f));
            ShadedCloud(p, Palette.Lav2, Palette.Lav4, Palette.Lav3, (31, 17, 3f), (37, 15, 4.5f), (44, 17, 4f), (50, 15, 3f));

            // The sea, far hills, the sand.
            Mask far = Poly((26, 41), (34, 33), (40, 38), (47, 31), (53, 37), (53, 41));
            p.Fill(far, Palette.Lav2);
            p.Fill(far.Edge(true), Palette.Lav4);
            p.Fill(Where((x, y) => y >= 40), Palette.Blue2);
            p.Run(0, 40, W, Palette.Blue3);
            Waves(p, Palette.Blue3, (30, 43, 5), (41, 46, 6), (26, 47, 4));
            p.Fill(Where((x, y) => y >= 50), Palette.Butter1);
            p.Run(0, 50, W, Palette.Butter3);

            // The two walking off down the beach.
            FarCat(p, 36, 33, Palette.Lav2, tailRight: false);
            FarCat(p, 45, 37, Palette.Peach1, tailRight: true);

            // The winner: two swords held up in one paw, the third point down in the sand.
            SmallCat(p, 16, 36, Palette.White, Eyes.Happy);
            Sword(p, 1, 15, 7, 55);
            Sword(p, 6, 12, 10, 56);
            p.Blob(Ellipse(6, 51, 11, 56), Palette.White);
            p.Blob(Line(2.6f, (21, 49), (26, 43)), Palette.White);
            Sword(p, 27, 66, 26, 40);
            p.Blob(Ellipse(24, 39, 29, 44), Palette.White);

            // The two swords left behind.
            Sword(p, 32, 61, 48, 59);
            Sword(p, 47, 68, 31, 66);
            return p;
        }

        // Six of Swords: a cat poles a little boat across to a quiet shore, a kitten in a blanket and
        // six swords aboard.
        private static Picture SixOfSwords()
        {
            var p = new Picture(W, H);
            p.Gradient((0f, Palette.Lav2), (0.3f, Palette.Lav1), (1f, Palette.Lav1));
            Sparkles(p, Palette.White, (6, 5), (30, 8));

            // The far shore and the water: choppy behind the boat, calm ahead.
            Mask far = Ellipse(-8, 15, 30, 40).Or(Ellipse(22, 17, 60, 40)).And(Where((x, y) => y < 25));
            p.Fill(far, Palette.Mint2);
            p.Fill(far.Edge(true), Palette.Mint3);
            foreach ((float x, float y) in new[] { (8f, 15f), (13f, 14f), (36f, 16f), (42f, 15f) })
            {
                p.Blob(Circle(x, y, 2.6f), Palette.Mint3, Palette.Mint4);
            }
            p.Fill(Where((x, y) => y >= 25), Palette.Blue2);
            p.Run(0, 25, W, Palette.Blue3);
            Waves(p, Palette.Blue3, (30, 29, 5), (40, 33, 6), (33, 37, 4), (43, 41, 5), (28, 44, 4), (4, 31, 5), (36, 66, 6), (40, 70, 5), (6, 68, 4));

            // The swords standing in the bow, three behind and three in front.
            Picture sword = CardFaces.Sprite(Sprites.PipSword, Key(('k', Palette.Ink), ('w', Palette.White), ('y', Palette.Butter3), ('P', Palette.Pink3), ('p', Palette.Pink3))).Turned();
            foreach (int x in new[] { 2, 8, 14 })
            {
                p.Paste(sword, x, 37);
            }
            foreach (int x in new[] { 5, 11, 17 })
            {
                p.Paste(sword, x, 41);
            }

            // The kitten in its blanket, the ferry cat and its pole.
            (int kc, _) = LittleCat(p, 30, 35, Palette.Lav1, Eyes.Sleepy);
            Mask wrap = Ellipse(kc - 6, 43, kc + 6, 56);
            p.Fill(wrap.Minus(wrap.Edge()), Palette.Pink2);
            p.Fill(wrap.Minus(wrap.Edge()).And(Where((x, y) => (x + y) % 4 == 0)), Palette.Pink3);
            SmallCat(p, 41, 28, Palette.White, Eyes.Open);
            p.Blob(Line(2f, (48, 10), (47, 66)), Palette.Peach3);
            p.Blob(Ellipse(45, 39, 49, 43), Palette.White);

            // The boat.
            Mask hull = Poly((-1, 50), (50, 50), (45, 62), (5, 62));
            p.Blob(hull, Palette.Peach3, Palette.Ink, border: false);
            Mask wood = hull.Minus(hull.Edge());
            p.Fill(wood.And(Where((x, y) => y == 51)), Palette.Peach2);
            p.Fill(wood.And(Where((x, y) => y == 56)), Palette.Peach4);
            p.Run(6, 63, 38, Palette.Blue1);
            return p;
        }

        // Seven of Swords: a cat tiptoes away from the tents with five swords in a basket on its back,
        // grinning; two more are left standing by the tents.
        private static Picture SevenOfSwords()
        {
            var p = new Picture(W, H);
            p.Gradient((0f, Palette.Lav2), (0.45f, Palette.Lav1), (1f, Palette.Butter1));
            p.Fill(Where((x, y) => y >= 40), Palette.Butter1);
            p.Run(0, 40, W, Palette.Butter3);
            GroundBits(p, new[] { (31, 57), (3, 68) }, new[] { (40, 70), (30, 68) });

            // The tents.
            foreach ((int x, int y, uint light, uint dark) in new[] { (32, 42, Palette.Pink1, Palette.Pink3), (39, 46, Palette.Butter1, Palette.Butter3) })
            {
                Mask tent = Poly((x, y - 8), (x + 5, y - 18), (x + 10, y - 8)).Or(Rect(x, y - 8, x + 10, y));
                p.Blob(tent, light, Palette.Ink2);
                p.Fill(tent.Minus(tent.Edge()).And(Where((px, py) => (px - x) % 3 == 2)), dark);
                p.Fill(Rect(x + 4, y - 4, x + 6, y - 1), Palette.Ink2);
                p.Fill(Rect(x + 5, y - 22, x + 5, y - 18), Palette.Ink2);
                p.Fill(Poly((x + 5.5f, y - 22.5f), (x + 9.5f, y - 21), (x + 5.5f, y - 19.5f)), dark);
            }

            // The two swords left standing.
            Sword(p, 36, 67, 36, 49);
            Sword(p, 45, 70, 45, 52);

            // The five it carries stand in a basket on its back, hilts up; then the cat itself.
            foreach (int x in new[] { 14, 22, 10, 18, 26 })
            {
                Sword(p, x, 52, x, x % 8 == 6 ? 29 : 24);
            }
            Mask basket = Poly((8, 42), (29, 42), (27, 57), (10, 57));
            p.Blob(basket, Palette.Peach2);
            Mask weave = basket.Minus(basket.Edge());
            p.Fill(weave.And(Where((x, y) => y % 3 == 0)), Palette.Peach3);
            p.Fill(weave.And(Where((x, y) => y == 43)), Palette.Peach1);
            p.Paste(WalkingCat(Palette.White, Eyes.Happy).Mirrored(), 5, 38);
            return p;
        }

        // Eight of Swords: a blindfolded cat stands among eight swords with a ribbon loosely round it;
        // it only has to step out.
        private static Picture EightOfSwords()
        {
            var p = new Picture(W, H);
            p.Gradient((0f, Palette.Lav2), (0.5f, Palette.Lav1), (1f, Palette.Lav1));
            Cloud(p, Palette.White, Palette.Lav3, (20, 6, 2.5f), (24, 4, 3.5f), (29, 6, 2.5f));

            // The wet ground.
            p.Fill(Where((x, y) => y >= 56), Palette.Lav2);
            p.Run(0, 56, W, Palette.Lav3);
            foreach ((int l, int t, int r, int b) in new[] { (3, 63, 15, 67), (30, 65, 46, 70) })
            {
                Mask puddle = Ellipse(l, t, r, b);
                p.Fill(puddle, Palette.Blue2);
                p.Fill(puddle.Edge(), Palette.Blue3);
            }

            // The eight swords, four on each side.
            foreach ((int x, int top) in new[] { (2, 30), (7, 20), (12, 28), (16, 14), (33, 16), (37, 28), (42, 20), (47, 30) })
            {
                Sword(p, x, 60, x, top);
            }

            // The cat, its blindfold and the ribbon.
            (int c, int eyeY) = SmallCat(p, 25, 38, Palette.White, Eyes.Sleepy);
            Blindfold(p, c - 6, 38, c + 6, 48, eyeY, Palette.Lav4);
            Mask body = Ellipse(c - 7, 46, c + 7, 60);
            p.Fill(body.Minus(body.Edge()).And(Where((x, y) => y == 51 || y == 52)), Palette.Pink3);
            p.Blob(Poly((c, 51.5f), (c - 4, 49), (c - 4, 54)).Or(Poly((c, 51.5f), (c + 4, 49), (c + 4, 54))), Palette.Pink3);
            p.Dots(Palette.Pink4, (c, 51), (c, 52));
            return p;
        }

        // Nine of Swords: a cat sits up in bed in the night, wide awake and clutching its quilt of
        // roses, nine swords on the wall behind.
        private static Picture NineOfSwords()
        {
            var p = new Picture(W, H);
            p.Gradient((0f, Palette.Ink2), (0.6f, Palette.Lav4), (1f, Palette.Lav4));

            // The nine swords on the wall.
            for (int i = 0; i < 9; i++)
            {
                int y = 3 + i * 4;
                if (i % 2 == 0)
                {
                    Sword(p, 3, y, 46, y);
                }
                else
                {
                    Sword(p, 46, y, 3, y);
                }
            }

            // The bed: its head, the pillow, the cat, the quilt and its paws holding the quilt's edge.
            p.Blob(Rect(-1, 43, 4, 73), Palette.Peach3, Palette.Ink, border: false);
            p.Blob(Ellipse(4, 47, 26, 64), Palette.White);
            (int c, _) = SmallCat(p, 19, 44, Palette.White, Eyes.Open);
            p.Dots(Palette.Blue2, (c + 9, 43), (c + 9, 44), (c + 10, 44));
            Mask quilt = Rect(4, 60, 50, 73).Or(Ellipse(8, 55, 62, 75));
            p.Blob(quilt, Palette.Pink2, Palette.Ink, border: false);
            Mask cover = quilt.Minus(quilt.Edge(true));
            p.Fill(cover.And(Where((x, y) => (x / 7 + y / 7) % 2 == 0)), Palette.Lav1);
            for (int y = 58; y < H; y += 7)
            {
                for (int x = 9 + (y / 7 % 2) * 7; x < W; x += 14)
                {
                    if (cover[x, y] && cover[x + 2, y + 2])
                    {
                        p.Stamp(Sprites.Flower, x, y, letter => letter == 'y' ? Palette.Butter3 : Palette.Pink4);
                    }
                }
            }
            p.Blob(Ellipse(c - 7, 54, c - 2, 58).Or(Ellipse(c + 2, 54, c + 7, 58)), Palette.White);
            return p;
        }

        // Ten of Swords: a worn-out cat lies flat on the ground at dawn, ten swords stuck in the earth
        // behind it. The night is over.
        private static Picture TenOfSwords()
        {
            var p = new Picture(W, H);
            p.Gradient((0f, Palette.Ink2), (0.3f, Palette.Lav4), (0.5f, Palette.Lav3), (0.62f, Palette.Pink2), (0.72f, Palette.Butter2), (1f, Palette.Butter2));
            p.Dots(Palette.Lav1, (4, 4), (13, 9), (24, 3), (35, 8), (45, 5), (8, 16), (41, 15));

            // Far mountains, still water, the ground.
            Mask peaks = Poly((-2, 52), (8, 43), (16, 48), (26, 41), (36, 48), (44, 44), (52, 49), (52, 53), (-2, 53));
            p.Fill(peaks, Palette.Lav3);
            p.Fill(peaks.Edge(true), Palette.Lav4);
            p.Fill(Where((x, y) => y >= 52), Palette.Lav2);
            p.Run(0, 52, W, Palette.Lav3);

            // The ten swords.
            for (int i = 0; i < 10; i++)
            {
                int x = 3 + i * 5 - (i > 4 ? 1 : 0);
                Sword(p, x, 60, x, i % 2 == 0 ? 22 : 29);
            }

            FloppedCat(p, 25, 55, Palette.White);
            p.Dots(Palette.Pink3, (25, 64));
            return p;
        }
    }
}
