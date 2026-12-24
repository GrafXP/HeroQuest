using System;
using System.Collections.Generic;
using Godot;
using static Godot.Mathf;

namespace HeroQuest.World.Island.Trails;

/// <summary>
/// Small carved pictures: the signs of the trails and the places they lead to. Everything is a few strokes on a flat
/// board, in a square from -0.5 to 0.5, X to the right and Y up, standing out towards +Z.
/// </summary>
public static class Signs
{
    /// <summary>The strokes of one picture, in two colours.</summary>
    public sealed class Pen
    {
        private readonly Painter _paint;
        private readonly Vector3 _at;
        private readonly float _size, _deep;
        private readonly Color _a, _b;
        private readonly bool _flip;
        public Pen(Painter paint, Vector3 at, float size, Color a, Color b, bool flip, float deep) => (_paint, _at, _size, _a, _b, _flip, _deep) = (paint, at, size, a, b, flip, deep);
        public Vector3 P(float x, float y, float z = 0f) => _at + new Vector3((_flip ? -x : x) * _size, y * _size, z);

        public void Line(float x, float y, float u, float v, float width = .07f, bool second = false)
        {
            var (p, q) = (P(x, y), P(u, v));
            if (p.DistanceSquaredTo(q) < 1e-8f) return;
            _paint.Beam(p, q, width * _size, _deep, second ? _b : _a, (q - p).Cross(Vector3.Back));
        }

        public void Path(float width, bool second, params float[] xy)
        {
            for (int i = 0; i + 3 < xy.Length; i += 2) Line(xy[i], xy[i + 1], xy[i + 2], xy[i + 3], width, second);
        }

        public void Dot(float x, float y, float r, bool second = false) => _paint.Shaft(P(x, y, -_deep / 2f), P(x, y, _deep * .55f), r * _size, r * _size * .92f, second ? _b : _a, 12);

        public void Arc(float x, float y, float r, float from, float to, float width = .07f, bool second = false, int n = 0)
        {
            if (n == 0) n = Max(4, RoundToInt(Abs(to - from) * 3f));
            for (int i = 0; i < n; i++)
            {
                float a = Lerp(from, to, i / (float)n), b = Lerp(from, to, (i + 1f) / n);
                Line(x + Cos(a) * r, y + Sin(a) * r, x + Cos(b) * r, y + Sin(b) * r, width, second);
            }
        }

        public void Leaf(bool second, params float[] xy)
        {
            var behind = P(0, 0, -1f);
            for (int i = 2; i + 3 < xy.Length; i += 2)
                _paint.Face(P(xy[0], xy[1], _deep * .5f), P(xy[i], xy[i + 1], _deep * .5f), P(xy[i + 2], xy[i + 3], _deep * .5f), behind, second ? _b : _a);
        }
    }

    private static readonly Dictionary<string, Action<Pen>> All = new()
    {
        // ---- the trails -----------------------------------------------------------------------------
        ["fork"] = p =>         // a baker's fork over a loaf
        {
            p.Line(0, -.5f, 0, .06f, .08f);
            p.Path(.075f, false, -.17f, .5f, -.17f, .14f, 0, .05f, .17f, .14f, .17f, .5f);
            p.Line(0, .05f, 0, .5f, .06f);
        },
        ["feather"] = p =>      // a feather that has been split
        {
            p.Line(-.34f, -.48f, .3f, .46f, .045f);
            for (int i = 0; i < 7; i++)
            {
                if (i == 3) continue;
                float t = .24f + i * .115f, x = -.34f + .64f * t, y = -.48f + .94f * t, w = .28f * Sin(Pi * (.14f + .72f * i / 6f));
                p.Line(x, y, x - w, y + w * .25f, .062f);
                p.Line(x, y, x + w * .5f, y - w * .85f, .062f, true);
            }
        },
        ["hands"] = p =>        // two hands and a bowl between them
        {
            p.Arc(0, .06f, .25f, Pi, Tau, .08f);
            p.Line(-.28f, .07f, .28f, .07f, .06f);
            p.Path(.1f, true, -.5f, -.36f, -.3f, -.24f, -.18f, -.24f);
            p.Path(.1f, true, .5f, -.36f, .3f, -.24f, .18f, -.24f);
            for (int i = -1; i <= 1; i++) p.Line(i * .12f, .16f, i * .12f + .04f, .36f, .04f, true);
        },
        // ---- wheat ----------------------------------------------------------------------------------
        ["wheat"] = p => Ear(p, 5),
        ["half"] = p => Ear(p, 2),
        ["stalk"] = p => Ear(p, 0),
        // ---- places and things --------------------------------------------------------------------------
        ["oak"] = p =>
        {
            p.Path(.13f, true, 0, -.46f, 0, .02f);
            p.Path(.07f, true, 0, -.1f, -.24f, .1f);
            p.Path(.07f, true, 0, -.1f, .24f, .1f);
            p.Dot(-.24f, .16f, .2f); p.Dot(.24f, .16f, .2f); p.Dot(0, .3f, .22f);
            Bell(p, .33f, -.2f, .5f);
        },
        ["bell"] = p => Bell(p, 0, .05f, 1.5f),
        ["barrow"] = p =>
        {
            p.Arc(0, -.34f, .47f, .06f, Pi - .06f, .08f);
            p.Line(-.5f, -.36f, .5f, -.36f, .06f);
            p.Path(.09f, true, -.13f, -.36f, -.13f, -.08f);
            p.Path(.09f, true, .13f, -.36f, .13f, -.08f);
            p.Line(-.22f, -.06f, .22f, -.06f, .1f, true);
        },
        ["wheel"] = p =>
        {
            p.Arc(0, 0, .4f, 0, Tau, .09f, false, 16);
            for (int i = 0; i < 3; i++) p.Line(Cos(i * Pi / 3f) * .38f, Sin(i * Pi / 3f) * .38f, -Cos(i * Pi / 3f) * .38f, -Sin(i * Pi / 3f) * .38f, .06f, true);
            p.Dot(0, 0, .1f);
        },
        ["ramp"] = p =>         // a signpost whose lowest arm lies on the ground, and a wheel on it
        {
            p.Line(-.2f, -.44f, -.2f, .46f, .08f);
            p.Line(-.2f, .36f, .14f, .36f, .09f);
            p.Line(-.2f, .2f, -.46f, .2f, .09f);
            p.Line(-.2f, .04f, .46f, -.4f, .08f, true);
            p.Dot(.13f, -.05f, .11f, true);
        },
        ["sign"] = p =>
        {
            p.Line(0, -.46f, 0, .46f, .09f);
            p.Line(0, .32f, .4f, .32f, .12f, true);
            p.Line(0, .12f, -.4f, .12f, .12f, true);
            p.Line(0, -.08f, .4f, -.08f, .12f, true);
        },
        ["loaf"] = p =>
        {
            p.Leaf(false, 0, -.2f, -.44f, -.2f, -.46f, 0, -.3f, .2f, 0, .27f, .3f, .2f, .46f, 0, .44f, -.2f);
            for (int i = -1; i <= 1; i++) p.Line(i * .2f - .06f, -.04f, i * .2f + .06f, .16f, .05f, true);
        },
        ["jar"] = p =>
        {
            p.Leaf(false, 0, -.42f, -.18f, -.42f, -.3f, -.12f, -.26f, .1f, -.12f, .24f, .12f, .24f, .26f, .1f, .3f, -.12f, .18f, -.42f);
            p.Line(-.17f, .34f, .17f, .34f, .1f);
        },
        ["child"] = p =>        // a child with a loaf under the arm
        {
            p.Dot(0, .32f, .13f);
            p.Leaf(false, 0, .2f, -.17f, -.24f, .17f, -.24f);
            p.Line(-.08f, -.24f, -.08f, -.46f, .06f);
            p.Line(.08f, -.24f, .08f, -.46f, .06f);
            p.Line(-.08f, .1f, .2f, -.04f, .06f);
            p.Dot(.22f, 0, .13f, true);
        },
        ["seats"] = p =>
        {
            for (int i = -1; i <= 1; i++) { p.Dot(i * .3f, .22f, .1f); p.Line(i * .3f, .1f, i * .3f, -.16f, .13f); }
            p.Line(-.48f, -.24f, .48f, -.24f, .08f, true);
            p.Line(-.4f, -.24f, -.4f, -.46f, .06f, true);
            p.Line(.4f, -.24f, .4f, -.46f, .06f, true);
        },
        ["cart"] = p =>
        {
            p.Path(.08f, false, -.42f, .2f, -.36f, -.12f, .36f, -.12f, .42f, .2f);
            p.Arc(-.2f, -.28f, .13f, 0, Tau, .06f, true, 10);
            p.Arc(.2f, -.28f, .13f, 0, Tau, .06f, true, 10);
        },
        ["carts"] = p =>        // two carts on one rope, up a bank
        {
            p.Line(-.5f, -.42f, .5f, .22f, .06f);
            p.Line(.24f, .28f, .42f, .4f, .16f, true);
            p.Line(-.42f, -.16f, -.24f, -.04f, .16f, true);
            p.Path(.03f, false, -.24f, -.04f, .3f, .32f);
            p.Arc(.38f, .3f, .1f, 0, Tau, .03f, false, 8);
        },
        ["toll"] = p =>         // a house over a pair of scales
        {
            p.Path(.08f, false, -.46f, .1f, 0, .46f, .46f, .1f);
            p.Line(-.34f, .12f, -.34f, -.42f, .08f);
            p.Line(.34f, .12f, .34f, -.42f, .08f);
            p.Line(-.2f, -.04f, .2f, .04f, .05f, true);
            p.Line(0, .16f, 0, -.42f, .05f, true);
            p.Arc(-.2f, -.12f, .09f, Pi, Tau, .05f, true);
            p.Arc(.2f, -.04f, .09f, Pi, Tau, .05f, true);
        },
        ["kite"] = p =>
        {
            p.Leaf(false, 0, .5f, -.26f, .16f, 0, -.22f, .26f, .16f);
            p.Line(0, .5f, 0, -.22f, .035f, true);
            p.Line(-.26f, .16f, .26f, .16f, .035f, true);
            p.Path(.035f, true, 0, -.22f, .1f, -.32f, -.06f, -.4f, .06f, -.5f);
        },
        ["spire"] = p =>        // the lighthouse on its needle of rock
        {
            p.Leaf(true, 0, .1f, -.3f, -.5f, .3f, -.5f);
            p.Line(0, -.02f, 0, .3f, .15f);
            p.Line(-.12f, .32f, .12f, .32f, .05f);
            p.Dot(0, .4f, .08f);
            for (int s = -1; s <= 1; s += 2) p.Line(s * .14f, .4f, s * .38f, .46f, .04f);
        },
        ["lamp"] = p =>
        {
            p.Path(.06f, false, -.36f, .44f, .1f, .44f, .1f, .28f);
            p.Path(.06f, false, -.06f, .24f, .26f, .24f, .22f, -.14f, -.02f, -.14f, -.06f, .24f);
            p.Dot(.1f, .04f, .1f, true);
            p.Line(-.36f, .5f, -.36f, -.2f, .08f);
        },
        ["skerry"] = p =>       // rocks in the sea, and a breath out of them
        {
            p.Leaf(false, -.3f, -.3f, -.44f, -.3f, -.38f, .02f, -.24f, .06f, -.16f, -.3f);
            p.Leaf(false, .3f, -.3f, .14f, -.3f, .22f, .1f, .36f, .04f, .46f, -.3f);
            for (int i = -1; i <= 1; i++) p.Path(.045f, true, i * .09f, -.3f, i * .12f, .0f, i * .09f, .24f, i * .15f, .46f);
            p.Path(.05f, false, -.5f, -.4f, -.25f, -.46f, 0, -.4f, .25f, -.46f, .5f, -.4f);
        },
        ["crane"] = p =>
        {
            p.Line(-.14f, -.48f, -.14f, .42f, .09f);
            p.Line(-.36f, .36f, .44f, .44f, .07f);
            p.Line(-.14f, .06f, .14f, .4f, .05f);
            p.Line(.38f, .42f, .38f, .08f, .035f, true);
            p.Leaf(true, .38f, .1f, .24f, .06f, .28f, -.16f, .48f, -.16f, .52f, .06f);
        },
        ["terrace"] = p =>      // where the leap to the lighthouse begins: a wing over an edge
        {
            p.Path(.09f, false, .5f, -.1f, .02f, -.1f, .02f, -.46f);
            p.Leaf(true, -.22f, .22f, -.5f, .06f, -.22f, .32f, .1f, .14f);
        },
        ["bag"] = p =>
        {
            p.Leaf(false, 0, -.44f, -.28f, -.34f, -.3f, .02f, -.1f, .2f, .1f, .2f, .3f, .02f, .28f, -.34f);
            p.Line(-.12f, .24f, .12f, .24f, .06f, true);
            p.Leaf(true, -.14f, -.02f, .14f, -.02f, .14f, -.22f, -.14f, -.22f);
        },
        ["yard"] = p =>         // the forecourt: a gate in a wall, and a flag
        {
            p.Path(.08f, false, -.46f, -.42f, -.46f, .04f, -.2f, .04f, -.2f, -.42f);
            p.Path(.08f, false, .46f, -.42f, .46f, .04f, .2f, .04f, .2f, -.42f);
            p.Path(.08f, false, -.28f, .1f, 0, .34f, .28f, .1f);
            p.Line(0, .32f, 0, .5f, .04f, true);
            p.Leaf(true, 0, .5f, .2f, .44f, 0, .38f);
        },
        ["drum"] = p =>
        {
            p.Line(-.28f, .3f, -.28f, -.3f, .09f);
            p.Line(.28f, .3f, .28f, -.3f, .09f);
            for (int i = 0; i < 5; i++) p.Line(-.22f, .2f - i * .1f, .22f, .2f - i * .1f, .07f, true);
        },
        ["table"] = p =>
        {
            p.Line(-.48f, .02f, .48f, .02f, .1f);
            p.Line(-.36f, .0f, -.36f, -.4f, .07f);
            p.Line(.36f, .0f, .36f, -.4f, .07f);
            for (int i = 0; i < 4; i++) p.Arc(-.33f + i * .22f, .16f, .075f, Pi, Tau, .05f, true, 5);
        },
        ["mitten"] = p =>
        {
            p.Leaf(false, 0, -.3f, -.2f, -.3f, -.22f, .2f, -.1f, .4f, .08f, .4f, .2f, .2f, .18f, -.3f);
            p.Leaf(false, -.16f, -.2f, -.42f, .02f, -.36f, .16f, -.18f, .04f);
            p.Line(-.22f, -.38f, .2f, -.38f, .12f, true);
        },
        // ---- the moor ---------------------------------------------------------------------------------
        ["hour"] = p =>         // a sun with a bite taken out of it: the sign of trail C
        {
            p.Arc(0, 0, .24f, .75f, Tau - .15f, .1f);
            p.Arc(.2f, .13f, .13f, 2.3f, 5.2f, .06f, true);
            for (int i = 0; i < 9; i++)
            {
                float a = .9f + i * (Tau - 1.1f) / 9f;
                p.Line(Cos(a) * .34f, Sin(a) * .34f, Cos(a) * .48f, Sin(a) * .48f, .06f, true);
            }
        },
        ["sunrise"] = p => Sun(p, true),
        ["sunset"] = p => Sun(p, false),
        ["cup"] = p =>          // with a chip in its rim
        {
            p.Leaf(false, 0, -.3f, -.2f, -.3f, -.3f, .2f, .06f, .2f, .12f, .06f, .2f, .2f, .3f, .2f, .2f, -.3f);
            p.Arc(.3f, -.02f, .13f, -1.3f, 1.3f, .06f, true);
        },
        ["ring"] = p =>         // stones around a middle, three of them low
        {
            for (int i = 0; i < 13; i++)
            {
                float a = i * Tau / 13f - Pi / 2f, far = i % 5 == 2 ? .07f : .16f;
                p.Line(Cos(a) * .32f, -Sin(a) * .32f, Cos(a) * (.32f + far), -Sin(a) * (.32f + far), .09f, i % 5 == 2);
            }
            p.Dot(0, 0, .07f);
        },
        ["boot"] = p => { Boot(p, true); Boot(p, false); },
        ["toe"] = p => Boot(p, true),
        ["heel"] = p => Boot(p, false),
        ["hook"] = p =>         // three squares and one that turns the corner
        {
            foreach (var (x, y) in new[] { (.3f, .15f), (0f, .15f), (-.3f, .15f), (-.3f, -.15f) }) p.Leaf(false, x, y, x - .13f, y - .13f, x + .13f, y - .13f, x + .13f, y + .13f, x - .13f, y + .13f, x - .13f, y - .13f);
        },
        ["onion"] = p =>
        {
            p.Leaf(false, 0, -.1f, -.26f, -.14f, -.2f, .1f, -.05f, .24f, .05f, .24f, .2f, .1f, .26f, -.14f, .12f, -.28f, -.12f, -.28f, -.26f, -.14f);
            p.Line(0, .24f, .05f, .48f, .06f, true);
            for (int i = -1; i <= 1; i++) p.Line(i * .08f, -.28f, i * .14f, -.46f, .035f, true);
        },
        ["row"] = p =>          // three rings and a spear through them
        {
            for (int i = -1; i <= 1; i++) p.Arc(i * .26f, .04f * i, .16f, 0, Tau, .05f, false, 12);
            p.Line(-.5f, -.08f, .46f, .07f, .045f, true);
            p.Leaf(true, .5f, .08f, .36f, .13f, .38f, -.01f);
        },
        ["board"] = p =>        // nine squares, and a way over four of them
        {
            for (int i = 0; i < 9; i++)
            {
                float x = (i % 3 - 1) * .3f, y = (1 - i / 3) * .3f;
                p.Leaf(i is 3 or 4 or 5 or 6, x, y, x - .12f, y - .12f, x + .12f, y - .12f, x + .12f, y + .12f, x - .12f, y + .12f, x - .12f, y - .12f);
            }
        },
        ["farm"] = p =>
        {
            p.Path(.07f, false, -.42f, -.4f, -.42f, .02f, .42f, .02f, .42f, -.4f);
            p.Path(.08f, true, -.5f, .02f, 0, .4f, .5f, .02f);
            p.Line(-.12f, -.4f, -.12f, -.12f, .06f);
            p.Line(.12f, -.4f, .12f, -.12f, .06f);
            p.Line(-.15f, -.12f, .15f, -.12f, .06f);
        },
        // ---- the forest -------------------------------------------------------------------------------
        ["split"] = p =>        // a hoof with a twig between its halves: the sign of trail E
        {
            p.Leaf(false, -.12f, 0, -.08f, .44f, -.3f, .18f, -.33f, -.2f, -.1f, -.4f, -.06f, -.1f);
            p.Leaf(false, .12f, 0, .08f, .44f, .3f, .18f, .33f, -.2f, .1f, -.4f, .06f, -.1f);
            p.Path(.05f, true, .02f, -.5f, -.02f, 0, .03f, .5f);
            p.Line(0, .1f, .2f, .32f, .035f, true);
        },
        ["hoof"] = p =>
        {
            p.Leaf(false, -.12f, 0, -.05f, .4f, -.28f, .16f, -.3f, -.2f, -.08f, -.36f, -.05f, -.05f);
            p.Leaf(false, .12f, 0, .05f, .4f, .28f, .16f, .3f, -.2f, .08f, -.36f, .05f, -.05f);
        },
        ["deer"] = p => Deer(p, 0f, -.04f, 1f, true),
        ["doe"] = p => Deer(p, 0f, .02f, 1f, false),
        ["calf"] = p => Deer(p, 0f, -.18f, .62f, false),
        ["family"] = p => { Deer(p, .2f, .02f, .74f, false); Deer(p, -.3f, -.2f, .46f, false); },
        ["tower"] = p =>
        {
            p.Line(-.2f, -.48f, -.2f, .26f, .09f);
            p.Line(.2f, -.48f, .2f, .26f, .09f);
            p.Line(-.3f, .28f, .3f, .28f, .08f);
            for (int i = -1; i <= 1; i++) p.Line(i * .24f, .3f, i * .24f, .46f, .12f);
            p.Line(0, -.1f, 0, .1f, .07f, true);
        },
        ["trunks"] = p => { for (int i = -2; i <= 2; i++) p.Line(i * .2f, -.44f, i * .2f + .02f * i, .44f, .08f, i == -1); },
        ["flaps"] = p =>        // two mouths in a wall, a big one and a small one
        {
            p.Path(.05f, false, -.48f, -.42f, -.48f, .42f, .48f, .42f, .48f, -.42f, -.48f, -.42f);
            p.Arc(-.18f, 0, .2f, 0, Tau, .07f, true);
            p.Arc(.26f, -.06f, .1f, 0, Tau, .05f, true, 10);
        },
        ["hunters"] = p =>
        {
            float[] tall = { .4f, .6f, .8f, .6f, .4f };
            for (int i = 0; i < 5; i++)
            {
                float x = (i - 2) * .22f;
                p.Line(x, -.42f, x, -.42f + tall[i], .15f);
                p.Dot(x, -.5f + tall[i], .04f, true);
            }
        },
        ["fence"] = p =>
        {
            foreach (float x in new[] { -.42f, -.14f, .14f, .42f }) p.Line(x, -.42f, x, .3f, .08f);
            p.Line(-.48f, .12f, .48f, .12f, .06f, true);
            p.Line(-.48f, -.16f, -.14f, -.16f, .06f, true);
            p.Line(.14f, -.16f, .48f, -.16f, .06f, true);
        },
        ["hunter"] = p =>
        {
            p.Dot(-.1f, .32f, .11f);
            p.Path(.12f, false, -.1f, .2f, -.08f, -.12f, -.18f, -.46f);
            p.Line(-.08f, -.12f, .06f, -.46f, .1f);
            p.Line(-.1f, .12f, .2f, .12f, .07f);
            p.Arc(.12f, .12f, .28f, -1.2f, 1.2f, .05f, true);
        },
        ["branch"] = p =>       // a bent branch with something small below it
        {
            p.Arc(0, -.44f, .44f, .1f, Pi - .1f, .08f);
            p.Line(-.2f, -.06f, -.36f, .14f, .05f, true);
            p.Line(.1f, .0f, .2f, .22f, .05f, true);
            Deer(p, 0, -.3f, .34f, false);
        },
        ["staff"] = p => { p.Arc(.08f, .3f, .13f, -.6f, Pi, .07f); p.Line(-.05f, .3f, -.05f, -.48f, .07f); },
        ["scratch"] = p => { for (int i = -1; i <= 1; i++) p.Line(i * .16f - .06f, .34f, i * .16f + .06f, -.34f, .07f); },
        ["keel"] = p =>         // a small boat from the side
        {
            p.Leaf(false, 0, -.1f, -.46f, .06f, -.28f, -.26f, .28f, -.26f, .46f, .06f);
            p.Line(0, .04f, 0, .46f, .05f, true);
            p.Leaf(true, .05f, .42f, .05f, .1f, .32f, .1f);
        },
        // ---- the lake -------------------------------------------------------------------------------------
        ["loop"] = p =>         // a loop of wet rope: the sign of trail D
        {
            p.Arc(0, .1f, .26f, -1.1f, Pi + 1.1f, .1f);
            p.Line(.12f, -.13f, -.2f, -.46f, .1f);
            p.Line(-.12f, -.13f, .2f, -.46f, .1f);
            for (int i = 0; i < 3; i++) p.Line(-.12f + i * .12f, .28f + (i == 1 ? .05f : 0f), -.08f + i * .12f, .42f + (i == 1 ? .05f : 0f), .035f, true);
        },
        ["roof1"] = p => Roof(p, 0),
        ["roof2"] = p => Roof(p, 1),
        ["roof3"] = p => Roof(p, 2),
        ["roof4"] = p => Roof(p, 3),
        ["wave"] = p =>         // a hand that waves
        {
            p.Leaf(false, 0, -.1f, -.17f, -.34f, -.2f, .08f, .18f, .1f, .16f, -.34f);
            for (int i = 0; i < 4; i++) p.Line(-.16f + i * .1f, .08f, -.24f + i * .145f, .44f - Abs(i - 1.4f) * .05f, .085f);
            p.Line(.16f, -.12f, .36f, .06f, .09f);
        },
        ["fist"] = p => { p.Leaf(false, 0, 0, -.2f, -.26f, -.24f, .14f, -.1f, .24f, .14f, .24f, .24f, .1f, .2f, -.26f, -.2f, -.26f); for (int i = 0; i < 3; i++) p.Line(-.1f + i * .11f, .04f, -.1f + i * .11f, .22f, .025f, true); p.Line(0, -.26f, 0, -.48f, .16f); },
        ["chimneys"] = p => { p.Path(.07f, false, -.36f, -.4f, -.36f, .02f, 0, .26f, .36f, .02f, .36f, -.4f, -.36f, -.4f); p.Line(-.2f, .14f, -.2f, .42f, .1f, true); p.Line(.2f, .14f, .2f, .42f, .1f, true); },
        ["millstone"] = p => { p.Arc(0, 0, .36f, 0, Tau, .12f, false, 18); p.Dot(0, 0, .08f, true); for (int i = 0; i < 6; i++) p.Line(Cos(i * Tau / 6f) * .14f, Sin(i * Tau / 6f) * .14f, Cos(i * Tau / 6f + .35f) * .3f, Sin(i * Tau / 6f + .35f) * .3f, .035f, true); },
        ["fish"] = p => { p.Leaf(false, -.05f, 0, -.42f, 0, -.2f, .17f, .1f, .13f, .24f, 0, .1f, -.13f, -.2f, -.17f, -.42f, 0); p.Leaf(false, .24f, 0, .46f, .18f, .46f, -.18f); p.Dot(-.26f, .04f, .03f, true); },
        ["cork"] = p => { p.Line(-.3f, -.46f, -.3f, .46f, .06f); for (int i = 0; i < 5; i++) p.Line(-.3f, -.36f + i * .18f, -.18f, -.36f + i * .18f, .035f); p.Leaf(true, .08f, .16f, -.1f, .06f, -.1f, .26f, .28f, .26f, .28f, .06f); p.Path(.045f, false, -.12f, .02f, .02f, -.04f, .16f, .02f, .32f, -.04f); },
        ["well"] = p => { p.Path(.08f, false, -.3f, -.42f, -.3f, -.08f, .3f, -.08f, .3f, -.42f, -.3f, -.42f); p.Line(-.26f, -.08f, -.26f, .34f, .06f); p.Line(.26f, -.08f, .26f, .34f, .06f); p.Line(-.34f, .34f, .34f, .34f, .07f); p.Line(0, .34f, 0, .1f, .03f, true); p.Leaf(true, 0, .06f, -.09f, .1f, .09f, .1f, .07f, -.05f, -.07f, -.05f, -.09f, .1f); },
        ["stair"] = p => { for (int i = 0; i < 4; i++) p.Leaf(i % 2 == 1, -.33f + i * .22f, -.2f, -.42f + i * .22f, -.42f, -.24f + i * .22f, -.42f, -.24f + i * .22f, -.3f + i * .19f, -.42f + i * .22f, -.3f + i * .19f, -.42f + i * .22f, -.42f); },
        ["sector"] = p => { p.Arc(0, 0, .38f, Pi / 2f, Tau, .1f, false, 14); p.Line(0, 0, 0, .38f, .06f); p.Line(0, 0, .38f, 0, .06f); p.Dot(0, 0, .08f, true); p.Line(.2f, .46f, .2f, .02f, .05f, true); },
        ["uphill"] = p => { p.Line(-.48f, -.4f, .48f, .02f, .07f, true); p.Leaf(false, -.02f, -.02f, -.36f, -.02f, -.24f, -.16f, .22f, .04f, .3f, .26f); p.Line(-.04f, .06f, -.12f, .44f, .05f); },
        ["pans"] = p => { for (int i = 0; i < 9; i++) { float x = (i % 3 - 1) * .3f, y = (1 - i / 3) * .3f; p.Path(.045f, i % 2 == 1, x - .11f, y - .11f, x + .11f, y - .11f, x + .11f, y + .11f, x - .11f, y + .11f, x - .11f, y - .11f); } },
        // ---- the coast --------------------------------------------------------------------------------------
        ["gull"] = p =>         // a gull above a keel: the sign of trail G
        {
            p.Path(.075f, false, -.46f, .18f, -.24f, .36f, 0, .2f, .24f, .36f, .46f, .18f);
            p.Leaf(true, 0, -.1f, -.36f, -.06f, -.2f, -.36f, .2f, -.36f, .36f, -.06f);
        },
        ["wreck"] = p => { p.Leaf(false, 0, .1f, -.42f, .06f, -.24f, .34f, .28f, .3f, .42f, .02f); p.Line(0, .06f, .1f, -.46f, .06f, true); p.Leaf(true, .1f, -.06f, .34f, -.1f, .14f, -.36f); },
        ["fold"] = p => { p.Path(.07f, false, -.46f, .2f, -.16f, .34f, .16f, .2f, .46f, .34f, .46f, -.24f, .16f, -.38f, -.16f, -.24f, -.46f, -.38f, -.46f, .2f); p.Line(-.16f, .3f, -.16f, -.22f, .03f, true); p.Line(.16f, .18f, .16f, -.34f, .03f, true); },
        ["shells"] = p => { for (int r = 0; r < 3; r++) for (int i = 0; i < 3 - r % 2; i++) p.Path(.05f, r == 1, -.44f + i * .32f + r % 2 * .16f, -.3f + r * .26f, -.16f + i * .32f + r % 2 * .16f, -.3f + r * .26f); p.Leaf(true, .3f, .2f, .16f, .3f, .3f, .46f, .44f, .3f); },
        ["arch"] = p => { p.Arc(0, -.36f, .36f, 0, Pi, .2f); p.Path(.045f, true, -.14f, .0f, -.05f, -.1f, .05f, .0f); p.Path(.045f, true, -.46f, -.42f, -.2f, -.46f, 0, -.42f, .2f, -.46f, .46f, -.42f); },
        ["slits"] = p => { p.Path(.07f, false, -.42f, -.42f, .42f, -.42f, .42f, .42f, -.42f, .42f, -.42f, -.42f); p.Line(.12f, -.4f, .12f, .4f, .05f, true); p.Line(-.4f, -.1f, .4f, -.1f, .05f, true); },
        ["anglehook"] = p => Hooked(p),
        ["mask"] = p => { p.Path(.07f, false, -.44f, -.44f, .44f, -.44f, .44f, .44f, -.44f, .44f, -.44f, -.44f); foreach (var (x, y) in new[] { (-.26f, .26f), (-.26f, -.26f), (.26f, 0f) }) p.Dot(x, y, .11f, true); },
        ["north"] = p => { p.Leaf(false, 0, .5f, -.2f, -.1f, .2f, -.1f); p.Line(0, -.1f, 0, -.48f, .1f, true); },
        ["empty"] = p => p.Arc(0, 0, .26f, 0, Tau, .06f, false, 16),
        // ---- the miners, the house on the rim, and the end of the wire -----------------------------------
        ["seams"] = p =>        // a mitten with three seams
        {
            p.Path(.07f, false, -.2f, -.46f, -.24f, .2f, -.14f, .4f, .06f, .44f, .2f, .3f, .22f, -.02f, .4f, .12f, .46f, -.02f, .2f, -.3f, .18f, -.46f, -.2f, -.46f);
            for (int i = 0; i < 3; i++) p.Line(-.12f + i * .1f, .02f, -.12f + i * .1f, .28f, .045f, true);
            p.Line(-.22f, -.32f, .2f, -.32f, .05f);
        },
        ["shutter"] = p =>      // a shutter that has lost a slat
        {
            p.Path(.07f, false, -.32f, -.46f, -.32f, .46f, .32f, .46f, .32f, -.46f, -.32f, -.46f);
            foreach (float y in new[] { .28f, .1f, -.28f }) p.Line(-.27f, y - .03f, .27f, y + .05f, .1f, true);
        },
        ["prop"] = p =>         // two vents, and a beam that wants holding
        {
            p.Line(-.46f, .06f, .46f, .06f, .1f);
            p.Arc(0, .16f, .2f, 0f, Pi, .06f, true);
            p.Arc(0, -.44f, .24f, 0f, Pi, .06f, true);
            p.Path(.05f, false, -.06f, -.12f, 0f, -.03f, .06f, -.12f);
        },
        ["gauge"] = p =>        // a needle over four notches
        {
            p.Arc(0, -.16f, .4f, 0f, Pi, .06f);
            for (int i = 0; i < 5; i++) { float a = Pi - i * Pi / 4f; p.Line(Cos(a) * .3f, -.16f + Sin(a) * .3f, Cos(a) * .4f, -.16f + Sin(a) * .4f, .05f); }
            p.Line(0, -.16f, .12f, .14f, .06f, true);
            p.Dot(0, -.16f, .07f, true);
        },
        ["siphon"] = p =>       // water that goes up before it goes down
        {
            p.Path(.075f, true, -.34f, -.1f, -.34f, .22f, -.22f, .38f, -.06f, .3f, .1f, 0f, .26f, -.36f);
            p.Path(.06f, false, -.48f, .06f, -.48f, -.22f, -.2f, -.22f, -.2f, .06f);
            p.Dot(.3f, -.46f, .05f, true);
        },
        ["icicles"] = p =>
        {
            p.Line(-.44f, .36f, .44f, .36f, .08f);
            for (int i = 0; i < 3; i++) p.Leaf(true, -.28f + i * .28f, .32f, -.36f + i * .28f, .32f, -.28f + i * .28f, -.34f - .06f * (i % 2), -.2f + i * .28f, .32f);
        },
        ["hoops"] = p =>        // four hoops, and a bird on its way up
        {
            for (int i = 0; i < 4; i++) { float x = i % 2 == 0 ? -.08f : .1f, y = -.4f + i * .22f; p.Path(.045f, false, x - .24f, y, x - .12f, y - .06f, x + .12f, y - .06f, x + .24f, y, x + .12f, y + .06f, x - .12f, y + .06f, x - .24f, y); }
            p.Path(.06f, true, -.16f, .46f, 0, .38f, .16f, .46f);
        },
        ["reeds"] = p =>        // three reeds over a pipe with a wide mouth
        {
            for (int i = 0; i < 3; i++) p.Path(.05f, true, -.24f + i * .24f, -.06f, -.24f + i * .24f, .24f, -.32f + i * .24f, .42f);
            p.Line(-.42f, -.18f, .2f, -.18f, .1f);
            p.Leaf(false, .18f, -.18f, .44f, -.02f, .44f, -.36f);
        },
        ["wavehand"] = p =>     // an open hand
        {
            p.Leaf(false, 0, -.44f, -.2f, -.36f, -.24f, .02f, .2f, .02f, .2f, -.36f);
            for (int i = 0; i < 4; i++) p.Line(-.19f + i * .125f, 0f, -.25f + i * .16f, .34f + .07f * (i is 1 or 2 ? 1 : 0), .095f);
            p.Line(.16f, -.2f, .4f, .04f, .1f);
        },
        ["rivet"] = p =>        // two sleeves, and what holds them together
        {
            foreach (float y in new[] { .16f, -.16f }) p.Line(-.46f, y, .46f, y, .07f);
            p.Line(-.2f, -.02f, .46f, -.02f, .07f);
            p.Line(0, .4f, 0, -.34f, .08f, true);
            p.Line(-.12f, .4f, .12f, .4f, .1f, true);
        },
        ["right"] = p => { p.Line(-.46f, 0, .2f, 0, .1f); p.Leaf(false, .48f, 0, .14f, .22f, .14f, -.22f); },
    };

    /// <summary>One of four pieces of a row of roofs. Only in one order does the line of the ridges run through.</summary>
    private static readonly (float From, float To)[] Ridges = { (-.42f, .1f), (.1f, -.12f), (-.12f, .22f), (.22f, -.42f) };
    private static void Roof(Pen p, int k)
    {
        var (from, to) = Ridges[k];
        p.Leaf(false, 0, -.46f, -.5f, -.46f, -.5f, from, .5f, to, .5f, -.46f);
        p.Line(-.5f, from, .5f, to, .06f, true);
        float At(float x) => Lerp(from, to, x + .5f);
        switch (k)
        {
            case 0: p.Line(.1f, At(.1f), .1f, At(.1f) + .26f, .12f); break;                                                         // one chimney
            case 1: p.Leaf(false, 0, .1f, -.13f, -.1f, -.13f, .34f, 0, .52f, .13f, .34f, .13f, -.1f); p.Dot(0, .28f, .05f, true); break;       // the tower of the chapel
            case 2: foreach (float x in new[] { -.16f, .18f }) p.Line(x, At(x), x, At(x) + .26f, .11f); break;                                // two chimneys
            default: p.Arc(-.16f, -.18f, .15f, 0, Tau, .06f, true, 14); break;                                                          // the miller's stone
        }
    }

    private static void Hooked(Pen p) { p.Line(.1f, .46f, .1f, -.1f, .1f); p.Arc(-.08f, -.1f, .18f, -Pi, 0, .1f); p.Leaf(false, -.26f, .1f, -.36f, -.1f, -.16f, -.1f); }

    private static void Sun(Pen p, bool rises)
    {
        p.Arc(0, -.12f, .22f, 0, Pi, .09f);
        for (int i = 1; i < 6; i++) { float a = i * Pi / 6f; p.Line(Cos(a) * .32f, -.12f + Sin(a) * .32f, Cos(a) * .44f, -.12f + Sin(a) * .44f, .05f); }
        p.Line(-.46f, -.14f, .46f, -.14f, .06f, true);
        float s = rises ? 1f : -1f;
        p.Line(0, -.34f - s * .12f, 0, -.34f + s * .1f, .05f, true);
        p.Line(-.09f, -.34f + s * .02f, 0, -.34f + s * .12f, .05f, true);
        p.Line(.09f, -.34f + s * .02f, 0, -.34f + s * .12f, .05f, true);
    }

    private static void Boot(Pen p, bool toe)
    {
        // The heel is on the right, the toe points to the left.
        if (toe) p.Leaf(false, -.12f, 0, .06f, -.17f, .06f, .17f, -.16f, .2f, -.38f, .15f, -.47f, 0, -.38f, -.15f, -.16f, -.2f, .06f, -.17f);
        else p.Leaf(true, .3f, 0, .14f, -.16f, .14f, .16f, .34f, .16f, .44f, .06f, .44f, -.06f, .34f, -.16f, .14f, -.16f);
    }

    private static void Deer(Pen p, float x, float y, float k, bool antlers)
    {
        // It walks to the left.
        p.Leaf(false, x, y, x - .2f * k, y + .12f * k, x + .24f * k, y + .12f * k, x + .27f * k, y - .06f * k, x - .2f * k, y - .08f * k, x - .2f * k, y + .12f * k);
        foreach (float leg in new[] { -.17f, -.08f, .15f, .23f }) p.Line(x + leg * k, y - .04f * k, x + (leg - .02f) * k, y - .4f * k, .05f * k);
        p.Line(x - .17f * k, y + .08f * k, x - .32f * k, y + .32f * k, .11f * k);
        p.Line(x - .3f * k, y + .33f * k, x - .46f * k, y + .27f * k, .09f * k);
        p.Line(x + .25f * k, y + .08f * k, x + .32f * k, y - .02f * k, .05f * k);
        if (!antlers) { p.Line(x - .28f * k, y + .34f * k, x - .22f * k, y + .46f * k, .06f * k); return; }
        p.Path(.04f * k, true, x - .3f * k, y + .36f * k, x - .22f * k, y + .54f * k, x - .28f * k, y + .66f * k);
        p.Path(.04f * k, true, x - .24f * k, y + .5f * k, x - .1f * k, y + .6f * k);
        p.Path(.04f * k, true, x - .33f * k, y + .36f * k, x - .42f * k, y + .58f * k);
    }

    private static void Ear(Pen p, int rows)
    {
        p.Line(0, -.5f, 0, rows == 0 ? .46f : -.02f + .1f * rows, .06f);
        p.Path(.05f, true, 0, -.24f, .16f, -.1f);
        for (int i = 0; i < rows; i++)
            foreach (int s in new[] { -1, 1 })
            {
                // A half ear is one that has lost its grains on one side.
                if (rows == 2 && s < 0) continue;
                float y = (rows == 2 ? -.02f + i * .2f : -.1f + i * .11f);
                p.Leaf(false, 0, y, s * .17f, y + .1f, s * .15f, y + .2f, 0, y + .1f);
            }
        if (rows == 5) p.Leaf(false, 0, .4f, -.07f, .44f, 0, .56f, .07f, .44f);
    }

    private static void Bell(Pen p, float x, float y, float k)
    {
        p.Leaf(false, x, y + .2f * k, x - .06f * k, y + .16f * k, x - .11f * k, y - .08f * k, x - .17f * k, y - .14f * k, x + .17f * k, y - .14f * k, x + .11f * k, y - .08f * k, x + .06f * k, y + .16f * k);
        p.Dot(x, y - .18f * k, .045f * k, true);
    }

    public static void Draw(Painter paint, string what, Vector3 at, float size, Color a, Color b, bool mirrored = false, float deep = .02f) => All[what](new Pen(paint, at, size, a, b, mirrored, deep));
    public static bool Knows(string what) => All.ContainsKey(what);
    public static IEnumerable<string> Names => All.Keys;
}
