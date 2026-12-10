using System;

namespace KittyTarot
{
    // Cats, suit things and bits of scenery that the suits' number cards share.
    internal static partial class Scenes
    {
        // ---- Cats ----

        // A kitten sitting up and facing you, smaller than SmallCat: head eleven pixels across with its
        // top at top. armsUp: both paws in the air. Returns the head's middle column and eye row.
        private static (int c, int eyeY) LittleCat(Picture p, int c, int top, uint fur, Eyes eyes, bool armsUp = false)
        {
            if (armsUp)
            {
                p.Blob(Line(2.6f, (c - 4, top + 12), (c - 8, top + 6)).Or(Line(2.6f, (c + 4, top + 12), (c + 8, top + 6))), fur);
            }
            p.Blob(Ellipse(c - 6, top + 8, c + 6, top + 21), fur);
            p.Blob(Ellipse(c - 4, top + 17, c - 1, top + 20).Or(Ellipse(c + 1, top + 17, c + 4, top + 20)), fur);
            return CatHead(p, c - 5, top, c + 5, top + 9, fur, eyes);
        }

        // A cat sitting with its back to you: head fifteen pixels across, its middle column at c and its
        // top at top, the tail curling up on one side. cloak: a cape over its back (0 = none).
        private static void BackCat(Picture p, int c, int top, uint fur, bool tailRight, uint cloak = 0)
        {
            int side = tailRight ? 1 : -1;
            p.Blob(Line(3f, (c + side * 6, top + 26), (c + side * 11, top + 23), (c + side * 11.5f, top + 17)), fur);
            p.Blob(Ellipse(c - 8, top + 9, c + 8, top + 28), cloak != 0 ? cloak : fur);
            p.Blob(Poly((c - 7.5f, top + 6), (c - 6.5f, top - 5), (c - 1, top + 1)).Or(Poly((c + 7.5f, top + 6), (c + 6.5f, top - 5), (c + 1, top + 1))), fur);
            p.Blob(Ellipse(c - 7, top, c + 7, top + 12), fur);
        }

        // A far-off cat with its back to you: head nine pixels across, its middle column at c and its
        // top at top, seventeen pixels tall.
        private static void FarCat(Picture p, int c, int top, uint fur, bool tailRight)
        {
            int side = tailRight ? 1 : -1;
            p.Blob(Line(2.6f, (c + side * 3, top + 14), (c + side * 7, top + 12), (c + side * 7.5f, top + 8)), fur);
            p.Blob(Ellipse(c - 5, top + 6, c + 5, top + 16), fur);
            p.Blob(Poly((c - 4.5f, top + 4), (c - 4, top - 3.5f), (c - 0.5f, top + 1)).Or(Poly((c + 4.5f, top + 4), (c + 4, top - 3.5f), (c + 0.5f, top + 1))), fur);
            p.Blob(Ellipse(c - 4, top, c + 4, top + 8), fur);
        }

        // A puppy sitting up and facing you: head nine pixels across with floppy ears, its middle column
        // at c and its top at top, sixteen pixels tall.
        private static void Puppy(Picture p, int c, int top, uint fur, uint ears)
        {
            p.Blob(Line(2.6f, (c + 4, top + 13), (c + 8, top + 10), (c + 8.5f, top + 6)), fur);
            p.Blob(Ellipse(c - 5, top + 6, c + 5, top + 15), fur);
            p.Blob(Ellipse(c - 4, top + 12, c - 1, top + 15).Or(Ellipse(c + 1, top + 12, c + 4, top + 15)), fur);
            p.Blob(Ellipse(c - 4, top, c + 4, top + 8), fur);
            p.Blob(Ellipse(c - 6, top + 1, c - 3, top + 8).Or(Ellipse(c + 3, top + 1, c + 6, top + 8)), ears);
            p.Dots(Palette.Ink, (c - 2, top + 4), (c + 2, top + 4), (c, top + 6));
            p[c, top + 7] = Palette.Pink3;
        }

        // A cat walking to the right with its face turned to you, on its own picture (24 x 27) to paste
        // or mirror: paws on the bottom row, head thirteen pixels across at the right.
        private static Picture WalkingCat(uint fur, Eyes eyes)
        {
            var k = new Picture(24, 27);
            k.Blob(Line(2.6f, (3, 17), (1.5f, 13), (2.5f, 9)), fur);
            foreach (int x in new[] { 6, 15 })
            {
                k.Blob(Mask.RoundedRect(W, H, x, 19, x + 2, 26, 1), fur);
            }
            k.Blob(Ellipse(1, 13, 19, 23), fur);
            foreach (int x in new[] { 3, 18 })
            {
                k.Blob(Mask.RoundedRect(W, H, x, 19, x + 2, 26, 1), fur);
            }
            CatHead(k, 10, 6, 22, 16, fur, eyes);
            return k;
        }

        // ---- The suits' things ----

        // A heart-tipped wand from its foot to its tip, at any slant.
        private static void Wand(Picture p, float footX, float footY, float tipX, float tipY)
        {
            WandStick(p, footX, footY, tipX, tipY);
            WandHeart(p, tipX, tipY);
        }

        // A straight rod with an outline: a thin line of colour inside a thicker one of ink, which keeps
        // its colour showing at any slant (a Blob of a thin slanted line comes out nearly all outline).
        private static void Rod(Picture p, uint colour, float x0, float y0, float x1, float y1)
        {
            p.Fill(Line(3f, (x0, y0), (x1, y1)), Palette.Ink);
            p.Fill(Line(1.2f, (x0, y0), (x1, y1)), colour);
        }

        private static void WandStick(Picture p, float footX, float footY, float tipX, float tipY)
        {
            Rod(p, Palette.Peach3, footX, footY, tipX, tipY);
            float dx = footX - tipX, dy = footY - tipY, length = (float)Math.Sqrt(dx * dx + dy * dy);
            if (length > 16f)
            {
                float lx = tipX + dx * 0.4f + dy / length * 3f, ly = tipY + dy * 0.4f - dx / length * 3f;
                p.Fill(Ellipse(lx - 1, ly - 0.5f, lx + 1, ly + 0.5f), Palette.Mint3);
            }
        }

        private static void WandHeart(Picture p, float tipX, float tipY)
        {
            p.Stamp(Sprites.Heart7, (int)Math.Round(tipX) - 3, (int)Math.Round(tipY) - 3, Sprites.Two(Palette.Pink3));
        }

        // A sword from its point to the end of its grip, at any slant.
        private static void Sword(Picture p, float tipX, float tipY, float endX, float endY)
        {
            float dx = endX - tipX, dy = endY - tipY, length = (float)Math.Sqrt(dx * dx + dy * dy);
            float ux = dx / length, uy = dy / length;
            float gx = endX - ux * 4.5f, gy = endY - uy * 4.5f;
            p.Fill(Line(1f, (tipX, tipY), (tipX + ux * 2, tipY + uy * 2)), Palette.Ink);
            Rod(p, Palette.White, tipX + ux * 2.5f, tipY + uy * 2.5f, gx, gy);
            Rod(p, Palette.Pink3, gx, gy, endX - ux, endY - uy);
            Rod(p, Palette.Butter3, gx - uy * 2.4f, gy + ux * 2.4f, gx + uy * 2.4f, gy - ux * 2.4f);
        }

        // A blindfold across a head drawn in the box (left, top)-(right, bottom), with its eyes on eyeY.
        private static void Blindfold(Picture p, int left, int top, int right, int bottom, int eyeY, uint cloth)
        {
            Mask head = Ellipse(left, top, right, bottom);
            p.Fill(head.Minus(head.Edge()).And(Rect(0, eyeY - 1, W, eyeY + 2)), cloth);
            p.Blob(Poly((right, eyeY + 0.5f), (right + 3.5f, eyeY - 2), (right + 3.5f, eyeY + 3)), cloth);
        }

        // A worn-out cat lying flat on its tummy, facing you: head thirteen pixels across, its middle
        // column at c and its top at top, paws and tail spread out.
        private static void FloppedCat(Picture p, int c, int top, uint fur)
        {
            p.Blob(Line(2.6f, (c + 13, top + 13), (c + 18, top + 12), (c + 20, top + 8)), fur);
            p.Blob(Ellipse(c - 15, top + 6, c + 15, top + 16), fur);
            p.Blob(Ellipse(c - 13, top + 11, c - 7, top + 16).Or(Ellipse(c + 7, top + 11, c + 13, top + 16)), fur);
            CatHead(p, c - 6, top, c + 6, top + 10, fur, Eyes.Sleepy);
        }

        // ---- Scenery ----

        // A little castle: two towers with pink roofs and the wall between them, 12 pixels across.
        private static void Castle(Picture p, int left, int ground)
        {
            foreach (int x in new[] { left, left + 7 })
            {
                p.Blob(Rect(x, ground - 10, x + 4, ground), Palette.Lav1);
                p.Blob(Poly((x - 1.5f, ground - 9.5f), (x + 2, ground - 15.5f), (x + 5.5f, ground - 9.5f)), Palette.Pink3);
                p[x + 2, ground - 6] = Palette.Ink2;
            }
            p.Blob(Rect(left + 2, ground - 6, left + 9, ground), Palette.Lav1);
            p.Fill(Rect(left + 5, ground - 3, left + 6, ground - 1), Palette.Ink2);
        }

        // The Cups' teacup, as a picture to turn or mirror.
        private static Picture CupPicture()
        {
            return CardFaces.Sprite(Sprites.PipCup, Key(('k', Palette.Ink), ('T', Palette.Peach2), ('w', Palette.White), ('P', Palette.Pink3), ('b', Palette.Blue2)));
        }

        // A flower standing in a cup whose middle is (cx, cy).
        private static void CupFlower(Picture p, int cx, int cy, uint petals)
        {
            p.Fill(Rect(cx - 1, cy - 5, cx - 1, cy - 4), Palette.Mint4);
            p.Stamp(Sprites.Flower, cx - 2, cy - 8, letter => letter == 'y' ? Palette.Butter3 : petals);
        }

        // A cottage eight pixels across with a pointed roof.
        private static void Cottage(Picture p, int left, int ground, uint wall, uint roof)
        {
            p.Blob(Rect(left, ground - 7, left + 7, ground), wall, Palette.Ink2);
            p.Fill(Poly((left - 1, ground - 6.5f), (left + 3.5f, ground - 11), (left + 8, ground - 6.5f)), roof);
        }

        // A little ship with a white sail, its waterline at y.
        private static void Boat(Picture p, int x, int y)
        {
            Mask sail = Poly((x + 0.5f, y - 8), (x + 0.5f, y - 2), (x + 5, y - 2));
            p.Fill(sail, Palette.White);
            p.Fill(sail.Edge(), Palette.Lav2);
            p.Fill(Rect(x, y - 8, x, y - 1), Palette.Ink2);
            p.Blob(Poly((x - 3, y - 1), (x + 5, y - 1), (x + 3.5f, y + 1.5f), (x - 1.5f, y + 1.5f)), Palette.Peach3, Palette.Ink2);
        }

        // Ripples on water: short darker runs (x, y, length).
        private static void Waves(Picture p, uint colour, params (int x, int y, int length)[] runs)
        {
            foreach ((int x, int y, int length) in runs)
            {
                p.Run(x, y, length, colour);
            }
        }
    }
}
