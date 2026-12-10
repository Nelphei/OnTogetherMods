using System;

namespace KittyTarot
{
    // The Wands' number cards: ginger cats in a warm country of dunes, green hills and castles.
    internal static partial class Scenes
    {
        private static Picture WandsCard(int n)
        {
            switch (n)
            {
                case 2: return TwoOfWands();
                case 3: return ThreeOfWands();
                case 4: return FourOfWands();
                case 5: return FiveOfWands();
                case 6: return SixOfWands();
                case 7: return SevenOfWands();
                case 8: return EightOfWands();
                case 9: return NineOfWands();
                default: return TenOfWands();
            }
        }

        // Two of Wands: a cat in a cape looks out from a castle wall with the world in one paw and a wand
        // in the other, a second wand fixed to the wall; the sea beyond.
        private static Picture TwoOfWands()
        {
            var p = new Picture(W, H);
            SuitSky(p, Wands);
            Sparkles(p, Palette.White, (16, 5), (30, 9));

            // The sea, and a far shore.
            p.Fill(Where((x, y) => y >= 34), Palette.Blue2);
            Mask shore = Ellipse(26, 27, 62, 41).And(Where((x, y) => y < 34));
            p.Fill(shore, Palette.Mint2);
            p.Fill(shore.Edge(true), Palette.Mint3);
            p.Run(0, 34, W, Palette.Blue3);
            Waves(p, Palette.Blue3, (2, 38, 5), (38, 39, 6), (9, 43, 4), (42, 44, 5));

            // The wand fixed to the wall, and the one in its paw.
            Held(p, Wands, 5, 14, 40);
            Held(p, Wands, 42, 9, 44);

            // The cat in its cape, the world in one paw.
            p.Blob(Ellipse(14, 32, 36, 56), Palette.Peach4);
            SittingCat(p, 25, 21, Palette.Peach2, Eyes.Open, Palette.Cream);
            p.Blob(Line(3.4f, (33, 41), (38, 39)), Palette.Peach2);
            p.Blob(Ellipse(39, 36, 44, 41), Palette.Peach2);
            p.Blob(Line(3.4f, (17, 41), (13, 42)), Palette.Peach2);
            p.Blob(Circle(11, 35.5f, 5.4f), Palette.Blue2);
            p.Dots(Palette.Mint3, (8, 34), (9, 34), (9, 35), (8, 35), (13, 36), (13, 37), (12, 37), (14, 37), (11, 32), (12, 32), (12, 33));
            p.Blob(Ellipse(9, 40, 14, 44), Palette.Peach2);

            // The castle wall in front.
            Mask wall = Rect(-1, 51, 50, 73);
            for (int x = -3; x < W; x += 10)
            {
                wall = wall.Or(Rect(x, 46, x + 5, 51));
            }
            p.Blob(wall, Palette.Lav1, Palette.Ink, border: false);
            Mask stone = wall.Minus(wall.Edge());
            p.Fill(stone.And(Where((x, y) => y == 58 || y == 65 || (y > 52 && (x + (y > 58 ? 4 : 0) + (y > 65 ? 4 : 0)) % 8 == 0))), Palette.Lav2);
            Roses(p, (20, 60));
            Lilies(p, (27, 60));
            return p;
        }

        // Three of Wands: a cat in a cloak, seen from behind, watches three little ships from a hilltop,
        // one paw on a wand and two more planted beside it.
        private static Picture ThreeOfWands()
        {
            var p = new Picture(W, H);
            p.Gradient((0f, Palette.Butter2), (0.3f, Palette.Butter1), (0.62f, Palette.Peach1), (1f, Palette.Peach1));
            Sun(p, 40, 10, 5f);
            Cloud(p, Palette.White, Palette.Peach2, (7, 12, 2.5f), (11, 10, 3.5f), (15, 12, 2.5f));

            // The sea with three little ships, and a far shore.
            Mask far = Ellipse(-12, 23, 18, 39).And(Where((x, y) => y < 31));
            p.Fill(far, Palette.Lav2);
            p.Fill(far.Edge(true), Palette.Lav3);
            p.Fill(Where((x, y) => y >= 31), Palette.Blue2);
            p.Run(0, 31, W, Palette.Blue3);
            Waves(p, Palette.Blue3, (3, 42, 5), (36, 41, 6), (20, 36, 4), (44, 46, 4));
            Boat(p, 9, 38);
            Boat(p, 40, 37);
            Boat(p, 26, 34);

            // The hilltop.
            Mask hill = Ellipse(-14, 48, 64, 120);
            p.Fill(hill, Palette.Mint2);
            p.Fill(hill.Edge(true), Palette.Mint3);
            GroundBits(p, new[] { (3, 62), (43, 64), (14, 68) }, new[] { (10, 66), (40, 68), (46, 60) });

            // Three wands planted; the cat has a paw on one.
            Held(p, Wands, 7, 22, 38);
            Held(p, Wands, 45, 25, 36);
            BackCat(p, 23, 37, Palette.Peach2, tailRight: false, cloak: Palette.Peach4);
            Held(p, Wands, 36, 14, 48);
            p.Blob(Line(3.4f, (30, 51), (34, 49)), Palette.Peach4);
            p.Blob(Ellipse(34, 46, 39, 51), Palette.Peach2);
            return p;
        }

        // Four of Wands: two kittens dance with flowers under a garland strung between four wands, a
        // castle behind them.
        private static Picture FourOfWands()
        {
            var p = new Picture(W, H);
            p.Gradient((0f, Palette.Butter2), (0.35f, Palette.Butter1), (1f, Palette.Peach1));
            Sparkles(p, Palette.White, (24, 4), (2, 32), (46, 30));
            Mask far = Ellipse(9, 40, 40, 60);
            p.Fill(far, Palette.Mint2);
            p.Fill(far.Edge(true), Palette.Mint3);
            Castle(p, 19, 42);
            p.Fill(Where((x, y) => y >= 47), Palette.Mint2);
            p.Run(0, 47, W, Palette.Mint3);
            GroundBits(p, new[] { (24, 55), (1, 67) }, new[] { (24, 68), (20, 50), (29, 51) });

            // The four wands and the garland between them.
            Held(p, Wands, 12, 12, 40);
            Held(p, Wands, 37, 12, 40);
            Held(p, Wands, 5, 6, 58);
            Held(p, Wands, 44, 6, 58);
            Mask swag = Line(3f, (6, 14), (14, 20), (24.5f, 22), (35, 20), (43, 14));
            p.Blob(swag, Palette.Mint3, Palette.Mint4);
            foreach ((int x, int y, bool pink) in new[] { (9, 16, true), (16, 20, false), (23, 21, true), (30, 20, false), (38, 16, true) })
            {
                p.Stamp(Sprites.Flower, x, y, letter => letter == 'y' ? Palette.Butter3 : pink ? Palette.Pink3 : Palette.White);
            }
            p.Blob(Line(1.6f, (4, 14), (2, 22)).Or(Line(1.6f, (45, 14), (47, 22))), Palette.Pink3, Palette.Pink4);

            // The two kittens, paws in the air, a flower in each one's paw.
            LittleCat(p, 16, 45, Palette.Peach2, Eyes.Happy, armsUp: true);
            LittleCat(p, 34, 45, Palette.Cream, Eyes.Happy, armsUp: true);
            Roses(p, (7, 47));
            Lilies(p, (41, 47));
            return p;
        }

        // Five of Wands: five kittens play-fighting, three waving their wands behind and two in front
        // with theirs crossed.
        private static Picture FiveOfWands()
        {
            var p = new Picture(W, H);
            SuitSky(p, Wands);
            Sparkles(p, Palette.White, (8, 4), (25, 12), (40, 3));
            Mask dunes = Ellipse(-25, 50, 30, 96).Or(Ellipse(18, 52, 75, 96));
            p.Fill(dunes, Palette.Peach2);
            p.Fill(dunes.Edge(true), Palette.Peach3);

            // The three behind, waving theirs.
            Wand(p, 15, 42, 17, 8);
            Wand(p, 31, 42, 34, 5);
            Wand(p, 47, 42, 46, 11);
            LittleCat(p, 9, 24, Palette.White, Eyes.Open);
            LittleCat(p, 25, 24, Palette.Butter1, Eyes.Happy);
            LittleCat(p, 41, 24, Palette.Peach1, Eyes.Open);
            p.Blob(Ellipse(13, 34, 17, 38), Palette.White);
            p.Blob(Ellipse(29, 34, 33, 38), Palette.Butter1);
            p.Blob(Ellipse(44, 34, 48, 38), Palette.Peach1);

            // The two in front, theirs crossed between them.
            LittleCat(p, 8, 47, Palette.Peach2, Eyes.Happy);
            LittleCat(p, 42, 47, Palette.Cream, Eyes.Open);
            Wand(p, 13, 64, 32, 50);
            Wand(p, 37, 64, 18, 51);
            p.Blob(Ellipse(12, 60, 16, 64), Palette.Peach2);
            p.Blob(Ellipse(34, 60, 38, 64), Palette.Cream);
            return p;
        }

        // Six of Wands: a cat with a wreath on its head rides the pony home, a wreath on its wand too;
        // five more wands wave from the crowd, and two kittens cheer.
        private static Picture SixOfWands()
        {
            var p = new Picture(W, H);
            SuitSky(p, Wands);
            Sparkles(p, Palette.White, (27, 3), (14, 8));
            p.Fill(Where((x, y) => y >= 61), Palette.Peach2);
            p.Run(0, 61, W, Palette.Peach3);

            // The crowd's wands behind.
            foreach ((int x, int y) in new[] { (3, 19), (9, 11), (20, 2), (40, 12), (46, 19) })
            {
                Held(p, Wands, x, y, 61 - y);
            }

            // The pony and its rider.
            p.Paste(Pony(Palette.Peach3), 0, 5);
            Mask blanket = Rect(13, 41, 27, 49);
            p.Blob(blanket, Palette.Pink3);
            p.Fill(blanket.Minus(blanket.Edge()).And(Where((x, y) => y == 48 && x % 2 == 0)), Palette.White);
            p.Blob(Ellipse(14, 30, 26, 45), Palette.Cream);
            p.Fill(Rect(16, 36, 24, 37), Palette.Pink3);
            (int c, _) = CatHead(p, 14, 18, 26, 30, Palette.Peach2, Eyes.Happy);
            Mask wreath = Ellipse(c - 5, 15, c + 5, 20).Minus(Ellipse(c - 5, 17, c + 5, 23));
            p.Fill(wreath, Palette.Mint3);
            p.Dots(Palette.Mint4, (c - 3, 16), (c, 15), (c + 3, 16));
            p.Blob(Line(3.4f, (24, 36), (30, 33)), Palette.Cream);
            Held(p, Wands, 32, 6, 32);
            Mask ring = Circle(32, 17, 3.6f).Minus(Circle(32, 17, 1.5f));
            p.Blob(ring, Palette.Mint3, Palette.Mint4);
            p.Dots(Palette.Pink3, (32, 21), (31, 22), (33, 22));
            p.Blob(Ellipse(30, 31, 34, 35), Palette.Peach2);

            // Two kittens cheering in front.
            foreach ((int x, uint fur) in new[] { (0, Palette.White), (39, Palette.Butter1) })
            {
                p.Stamp(Sprites.TinyCat, x, 64, Key(('k', Palette.Ink), ('e', Palette.Pink2), ('w', fur), ('b', Palette.Pink2), ('n', Palette.Pink4)));
            }
            Hearts(p, Palette.Pink3, (41, 46), (2, 54));
            return p;
        }

        // Seven of Wands: a cat on a hilltop holds its wand across itself and stands its ground against
        // six wands poking up from below.
        private static Picture SevenOfWands()
        {
            var p = new Picture(W, H);
            SuitSky(p, Wands);
            Sparkles(p, Palette.White, (5, 8), (44, 6), (40, 30), (7, 28));
            Mask hill = Ellipse(3, 40, 46, 120);
            p.Fill(hill, Palette.Mint2);
            p.Fill(hill.Edge(true), Palette.Mint3);
            GroundBits(p, new[] { (21, 48), (30, 52) }, new[] { (25, 50) });

            // The cat and its wand.
            SittingCat(p, 25, 13, Palette.Peach2, Eyes.Stern, Palette.Cream);
            Wand(p, 8, 39, 43, 25);
            p.Blob(Ellipse(14, 34, 19, 39), Palette.Peach2);
            p.Blob(Ellipse(31, 27, 36, 32), Palette.Peach2);

            // The six wands coming up at it.
            foreach ((int x, int y) in new[] { (4, 49), (11, 56), (19, 60), (31, 60), (39, 56), (46, 49) })
            {
                Held(p, Wands, x, y, 30);
            }
            return p;
        }

        // Eight of Wands: eight wands fly across the sky over a quiet country, a kitten watching them go.
        private static Picture EightOfWands()
        {
            var p = new Picture(W, H);
            SuitSky(p, Wands);
            Cloud(p, Palette.White, Palette.Peach2, (38, 44, 2.5f), (42, 42, 3.5f), (46, 44, 2.5f));

            // The country below: hills, a river, a cottage.
            Mask hills = Ellipse(-20, 56, 30, 96).Or(Ellipse(16, 59, 75, 96));
            p.Fill(hills, Palette.Mint2);
            p.Fill(hills.Edge(true), Palette.Mint3);
            Mask river = Poly((12, 58), (15, 58), (20, 64), (16, 68), (22, 73), (6, 73), (9, 68), (14, 64));
            p.Fill(river.And(hills), Palette.Blue2);
            p.Fill(river.And(hills).Edge(), Palette.Blue3);
            Cottage(p, 0, 60, Palette.Peach1, Palette.Pink3);

            // The eight wands, flying down to the right.
            for (int k = 0; k < 8; k++)
            {
                float tx = 10 + k * 5, ty = 51 - k * 5.6f;
                WandStick(p, tx - 12.5f, ty - 9.2f, tx, ty);
                p.Dots(Palette.White, ((int)tx - 16, (int)ty - 12), ((int)tx - 19, (int)ty - 14));
            }
            for (int k = 0; k < 8; k++)
            {
                WandHeart(p, 10 + k * 5, 51 - k * 5.6f);
            }

            p.Stamp(Sprites.CatBack, 31, 54, Key(('k', Palette.Ink), ('g', Palette.Peach2), ('P', Palette.Pink3)));
            return p;
        }

        // Nine of Wands: a tired cat with a plaster on its head leans on its wand and keeps watch, a
        // fence of eight wands behind it.
        private static Picture NineOfWands()
        {
            var p = new Picture(W, H);
            SuitSky(p, Wands);
            Mask dunes = Ellipse(-25, 56, 30, 96).Or(Ellipse(18, 58, 75, 96));
            p.Fill(dunes, Palette.Peach2);
            p.Fill(dunes.Edge(true), Palette.Peach3);

            // The fence.
            for (int i = 0; i < 8; i++)
            {
                int y = i % 2 == 0 ? 4 : 9;
                Held(p, Wands, 3 + i * 6, y, 60 - y);
            }

            // The cat, its plaster, and the wand it leans on.
            (int c, _) = SittingCat(p, 21, 32, Palette.Peach2, Eyes.Sleepy, Palette.Cream);
            p.Blob(Rect(c + 1, 33, c + 6, 35), Palette.Cream, Palette.Ink2);
            p.Dots(Palette.Pink3, (c + 3, 34), (c + 4, 34));
            Held(p, Wands, 37, 20, 44);
            p.Blob(Line(3.4f, (29, 50), (34, 48)), Palette.Peach2);
            p.Blob(Ellipse(34, 45, 39, 50), Palette.Peach2);
            return p;
        }

        // Ten of Wands: a tired cat hugs a huge bundle of ten wands, on its way to a cottage.
        private static Picture TenOfWands()
        {
            var p = new Picture(W, H);
            SuitSky(p, Wands);
            p.Fill(Where((x, y) => y >= 63), Palette.Peach2);
            p.Run(0, 63, W, Palette.Peach3);
            Cottage(p, 39, 63, Palette.Peach1, Palette.Pink3);
            p.Fill(Rect(42, 60, 43, 62), Palette.Peach4);

            // The bundle: ten wands fanning out from the cat's arms.
            const float bx = 27, by = 59;
            var tips = new (float x, float y)[10];
            for (int k = 0; k < 10; k++)
            {
                double angle = (105 - k * 5) * Math.PI / 180;
                float r = k % 2 == 0 ? 45 : 35;
                tips[k] = (bx + r * (float)Math.Cos(angle), by - r * (float)Math.Sin(angle));
            }
            Mask sticks = new Mask(W, H);
            foreach ((float x, float y) in tips)
            {
                sticks = sticks.Or(Line(2f, (bx, by), (x, y)));
            }
            p.Blob(sticks, Palette.Peach3);
            for (int k = 0; k < 9; k++)
            {
                double angle = (102.5 - k * 5) * Math.PI / 180;
                p.Fill(Line(0.8f, (bx, by), (bx + 31 * (float)Math.Cos(angle), by - 31 * (float)Math.Sin(angle))).And(sticks.Erode()), Palette.Peach4);
            }
            foreach ((float x, float y) in tips)
            {
                WandHeart(p, x, y);
            }

            // The cat carrying it, and the ribbon round the bundle.
            (int c, int eyeY) = SmallCat(p, 15, 43, Palette.Peach2, Eyes.Sleepy);
            p.Blob(Line(3f, (25, 53), (30, 51)), Palette.Pink3, Palette.Pink4);
            p.Blob(Line(3.4f, (19, 56), (24, 57)), Palette.Peach2);
            p.Blob(Ellipse(23, 55, 28, 60), Palette.Peach2);
            p.Dots(Palette.Blue3, (c - 8, eyeY - 3), (c - 8, eyeY - 2));
            return p;
        }
    }
}
