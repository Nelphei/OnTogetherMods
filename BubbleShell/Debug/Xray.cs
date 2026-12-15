using System;
using System.Collections.Generic;
using System.Linq;
using PurrNet;
using UnityEngine;

namespace BubbleShell
{
    [Flags]
    internal enum XrayView
    {
        None = 0,
        Areas = 1,
        Range = 2,
        Water = 4,
        Colliders = 8,
        Ghosts = 16,
        All = 31,
    }

    // Draws things the game keeps invisible, on your screen only: trigger areas, how far local chat
    // reaches, where swimming starts, solid shapes, and where the network last put each player. It only
    // looks: nothing in the game is changed.
    internal static class Xray
    {
        // Local chat reaches players within 5 m (TextChannelManager.OnChannelMessageReceived).
        private const float ChatRange = 5f;
        private const float AreaDistance = 60f;
        private const float ColliderDistance = 14f;
        private const float LabelDistance = 18f;
        private const int MostPoints = 120000;

        private static readonly Color32 RangeColor = new Color32(143, 227, 217, 255);
        private static readonly Color32 FaintRange = new Color32(143, 227, 217, 110);
        private static readonly Color32 WaterColor = new Color32(120, 190, 255, 200);
        private static readonly Color32 PoolColor = new Color32(201, 184, 255, 255);
        private static readonly Color32 SolidColor = new Color32(255, 157, 184, 200);
        private static readonly Color32 GhostColor = new Color32(255, 205, 168, 255);
        private static readonly Color32 SeenColor = new Color32(143, 227, 217, 255);
        private static readonly Color32 GapColor = new Color32(255, 255, 255, 255);

        public static XrayView Views;

        // A kind of area, told apart the way the game's own PlayerAreaChecker does it.
        internal sealed class AreaKind
        {
            public string Name;
            public Color32 Color;
            public string Hex;
            public Func<Collider, bool> Is;
        }

        public static readonly AreaKind[] Kinds =
        {
            Kind("seat spot", 143, 227, 217, c => c.TryGetComponent(out FocusAreaController _)),
            Kind("shop", 255, 205, 168, c => c.TryGetComponent(out ShopAreaController _)),
            Kind("instrument", 201, 184, 255, c => c.TryGetComponent(out MusicInstrumentController _)),
            Kind("drawing board", 255, 157, 184, c => c.CompareTag("DrawingBoard")),
            Kind("lemonade", 255, 241, 168, c => c.CompareTag("Lemonade")),
            Kind("chest", 255, 211, 110, c => c.TryGetComponent(out ChestController _)),
            Kind("tutorial", 220, 230, 235, c => c.TryGetComponent(out TutorialAreaController _)),
        };

        private struct Area
        {
            public Collider Collider;
            public AreaKind Kind;

            public bool IsThere => Collider != null && Collider.enabled && Collider.gameObject.activeInHierarchy;
        }

        // A name over something, for XrayLabels.
        internal struct Label
        {
            public Vector3 Place;
            public string Rich;
        }

        public static readonly List<Label> Labels = new List<Label>();

        private static readonly LineMesh Still = new LineMesh();    // areas and solid shapes, remade now and then
        private static readonly LineMesh Moving = new LineMesh();   // the rest, every frame
        private static List<Area> _areas;
        private static float _nextAreas;
        private static float _nextStill;
        private static Vector3 _stillAt;
        private static XrayView _stillViews;

        private static AreaKind Kind(string name, byte r, byte g, byte b, Func<Collider, bool> test) =>
            new AreaKind { Name = name, Color = new Color32(r, g, b, 255), Hex = $"#{r:X2}{g:X2}{b:X2}", Is = test };

        public static bool Has(XrayView view) => (Views & view) != 0;

        // ---- Every frame, after everything has moved ----

        public static void LateUpdate()
        {
            Labels.Clear();
            if (!Game.InWorld)
            {
                // Everything was unloaded with the world.
                if (_areas != null || _nextStill > 0f)
                {
                    _areas = null;
                    _nextStill = 0f;
                    ColliderShapes.Forget();
                }
                return;
            }
            PlayerMovementController move = Views != XrayView.None ? Game.MyMovement : null;
            Camera camera = move != null ? Camera.main : null;
            if (camera == null)
            {
                return;
            }
            Vector3 me = move.transform.position;

            XrayView still = Views & (XrayView.Areas | XrayView.Colliders);
            if (still != XrayView.None)
            {
                float now = Time.unscaledTime;
                if (now >= _nextStill || still != _stillViews || (me - _stillAt).sqrMagnitude > 4f)
                {
                    _nextStill = now + 2f;
                    _stillViews = still;
                    _stillAt = me;
                    Still.Clear();
                    if (Has(XrayView.Areas))
                    {
                        AddAreas(me);
                    }
                    if (Has(XrayView.Colliders))
                    {
                        AddSolids(me);
                    }
                    Still.Apply();
                }
                Still.Draw(camera);
                if (Has(XrayView.Areas))
                {
                    LabelAreas(me);
                }
            }

            if ((Views & (XrayView.Range | XrayView.Water | XrayView.Ghosts)) != XrayView.None)
            {
                Moving.Clear();
                if (Has(XrayView.Range))
                {
                    AddRange(me);
                }
                if (Has(XrayView.Water))
                {
                    AddWater(me);
                }
                if (Has(XrayView.Ghosts))
                {
                    AddGhosts();
                }
                Moving.Apply();
                Moving.Draw(camera);
            }
        }

        public static void Destroy()
        {
            Still.Destroy();
            Moving.Destroy();
            LineMesh.DestroyMaterials();
        }

        // ---- Areas ----

        private static List<Area> Areas()
        {
            if (_areas == null || Time.unscaledTime >= _nextAreas)
            {
                _nextAreas = Time.unscaledTime + 10f;
                _areas = new List<Area>();
                foreach (Collider collider in UnityEngine.Object.FindObjectsByType<Collider>(FindObjectsSortMode.None))
                {
                    AreaKind kind = collider.isTrigger ? Kinds.FirstOrDefault(k => k.Is(collider)) : null;
                    if (kind != null)
                    {
                        _areas.Add(new Area { Collider = collider, Kind = kind });
                    }
                }
            }
            return _areas;
        }

        private static void AddAreas(Vector3 me)
        {
            foreach (Area area in Areas())
            {
                if (area.IsThere && (area.Collider.bounds.center - me).sqrMagnitude < AreaDistance * AreaDistance)
                {
                    ColliderShapes.Add(Still, area.Collider, area.Kind.Color);
                }
            }
        }

        private static void LabelAreas(Vector3 me)
        {
            IEnumerable<Area> near = Areas()
                .Where(a => a.IsThere && (a.Collider.bounds.center - me).sqrMagnitude < LabelDistance * LabelDistance)
                .OrderBy(a => (a.Collider.bounds.center - me).sqrMagnitude)
                .Take(8);
            foreach (Area area in near)
            {
                Labels.Add(new Label
                {
                    Place = area.Collider.bounds.center,
                    Rich = Shell.Colored(area.Kind.Hex, area.Kind.Name) + "\n" +
                           Shell.Colored(Shell.DimColor, Shell.Escape(area.Collider.name)),
                });
            }
        }

        // The areas the game thinks you're in. It goes by entering and leaving their triggers, so after
        // an odd move this can be wrong, and that's worth seeing.
        public static List<string> Inside()
        {
            var inside = new List<string>();
            PlayerFocusController me = Game.MyFocus;
            if (me == null)
            {
                return inside;
            }
            inside.AddRange(me.FocusAreaControllers.Where(a => a != null).Select(a => $"seat spot ({a.name})"));
            ShopController shop = MonoSingleton<ShopController>.I;
            if (shop != null && shop.CurrentShopAreaController != null)
            {
                inside.Add($"shop ({shop.CurrentShopAreaController.name})");
            }
            MusicManager music = NetworkSingleton<MusicManager>.I;
            if (music != null && music.CurrentInstruments != null)
            {
                inside.AddRange(music.CurrentInstruments.Where(i => i != null).Select(i => $"instrument ({i.name})"));
            }
            DrawingManager drawing = MonoSingleton<DrawingManager>.I;
            if (drawing != null && drawing.CurrentBoards != null)
            {
                inside.AddRange(drawing.CurrentBoards.Where(b => b != null).Select(b => $"drawing board ({b.name})"));
            }
            LemonadeController lemonade = MonoSingleton<LemonadeController>.I;
            if (lemonade != null && lemonade.IsLemonadeStand)
            {
                inside.Add("lemonade");
            }
            return inside;
        }

        // ---- Solid shapes ----

        private static void AddSolids(Vector3 me)
        {
            IEnumerable<Collider> near = Physics
                .OverlapSphere(me, ColliderDistance, ~0, QueryTriggerInteraction.Ignore)
                .Where(c => !(c is TerrainCollider))
                .OrderBy(c => (c.bounds.ClosestPoint(me) - me).sqrMagnitude);
            foreach (Collider collider in near)
            {
                if (Still.Count >= MostPoints)
                {
                    break;
                }
                ColliderShapes.Add(Still, collider, SolidColor);
            }
        }

        // ---- Chat range ----

        // The check is in 3D between the two players' positions (their feet), so it's a ball, not a
        // circle: the strong ring is where it meets your own height.
        private static void AddRange(Vector3 me)
        {
            Moving.Circle(me + Vector3.up * 0.05f, Vector3.right * ChatRange, Vector3.forward * ChatRange, RangeColor, 64);
            Moving.Circle(me, Vector3.right * ChatRange, Vector3.up * ChatRange, FaintRange, 48);
            Moving.Circle(me, Vector3.forward * ChatRange, Vector3.up * ChatRange, FaintRange, 48);
        }

        // ---- Water ----

        private static void AddWater(Vector3 me)
        {
            // With your feet below this height you swim, anywhere on the map.
            float y = ScriptableSingleton<GameSettings>.I.SwimPosY;
            const float step = 2f;
            const int half = 12;
            float x0 = Mathf.Round(me.x / step) * step;
            float z0 = Mathf.Round(me.z / step) * step;
            for (int i = -half; i <= half; i++)
            {
                Moving.Line(new Vector3(x0 + i * step, y, z0 - half * step), new Vector3(x0 + i * step, y, z0 + half * step), WaterColor);
                Moving.Line(new Vector3(x0 - half * step, y, z0 + i * step), new Vector3(x0 + half * step, y, z0 + i * step), WaterColor);
            }
            // The two pools written into PlayerMovementController.CheckSwim: the lake, where you swim
            // (it has no bottom there, so a metre is drawn), and one higher up, where you only count as
            // "in water".
            Pool(new Vector3(15.61897f, 2.19f, -29.71054f), Mathf.Sqrt(37f), 1.19f);
            Pool(new Vector3(39.56f, 16.21f, -20.3f), Mathf.Sqrt(7.97f), 7.7f);
        }

        private static void Pool(Vector3 top, float radius, float bottom)
        {
            var low = new Vector3(top.x, bottom, top.z);
            Moving.Circle(top, Vector3.right * radius, Vector3.forward * radius, PoolColor, 48);
            Moving.Circle(low, Vector3.right * radius, Vector3.forward * radius, PoolColor, 48);
            for (int i = 0; i < 8; i++)
            {
                float angle = i * Mathf.PI / 4f;
                Vector3 side = new Vector3(Mathf.Cos(angle), 0f, Mathf.Sin(angle)) * radius;
                Moving.Line(top + side, low + side, PoolColor);
            }
        }

        // ---- Ghosts ----

        internal struct Ghost
        {
            public PlayerEntry Player;
            public Vector3 Sent;    // where their game last said they are
            public Vector3 Seen;    // where your game has them
            public float Yaw;
            public float Gap => Vector3.Distance(Sent, Seen);
        }

        // Everyone but you (your own spot is only ever sent, not received).
        public static List<Ghost> Ghosts()
        {
            var ghosts = new List<Ghost>();
            foreach (PlayerEntry player in Game.Players())
            {
                if (player.IsMe || !player.Player.TryGetComponent(out NetworkTransform net) || !net.isSpawned)
                {
                    continue;
                }
                ghosts.Add(new Ghost
                {
                    Player = player,
                    Sent = net.latestReadPosition,
                    Seen = player.Player.transform.position,
                    Yaw = net.latestReadRotation.eulerAngles.y,
                });
            }
            return ghosts;
        }

        private static void AddGhosts()
        {
            foreach (Ghost ghost in Ghosts())
            {
                Body(ghost.Seen, ghost.Player.Player.transform.eulerAngles.y, SeenColor);
                Body(ghost.Sent, ghost.Yaw, GhostColor);
                Moving.Line(ghost.Seen + Vector3.up * 0.8f, ghost.Sent + Vector3.up * 0.8f, GapColor);
                Labels.Add(new Label
                {
                    Place = ghost.Sent + Vector3.up * 2f,
                    Rich = ghost.Player.Name + "\n" + Shell.Colored(Shell.WarnColor, $"{ghost.Gap:0.00} m apart"),
                });
            }
        }

        // A person-sized pill with a line out of its chest for where it faces.
        private static void Body(Vector3 feet, float yaw, Color32 color)
        {
            const float radius = 0.28f;
            Moving.Capsule(feet + Vector3.up * radius, feet + Vector3.up * (1.6f - radius), radius, color);
            Vector3 chest = feet + Vector3.up * 1.1f;
            Moving.Line(chest, chest + Quaternion.Euler(0f, yaw, 0f) * Vector3.forward * 0.6f, color);
        }
    }
}
