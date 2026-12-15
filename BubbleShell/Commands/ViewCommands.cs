using System.Collections;
using System.Collections.Generic;
using System.Linq;

namespace BubbleShell
{
    // xray, wireframe: seeing what the game doesn't show. Only on your screen.
    internal static class ViewCommands
    {
        private const string Group = ErrorCommands.Group;

        private static readonly Dictionary<string, XrayView> Views = new Dictionary<string, XrayView>
        {
            ["areas"] = XrayView.Areas,
            ["range"] = XrayView.Range,
            ["water"] = XrayView.Water,
            ["colliders"] = XrayView.Colliders,
            ["ghosts"] = XrayView.Ghosts,
        };

        public static void Register(Shell shell)
        {
            shell.Register(new Command
            {
                Name = "xray",
                Group = Group,
                Usage = "xray [areas|range|water|colliders|ghosts|all|off]",
                Help = "Draws what the game hides, on your screen only. areas: seat spots, shops, instruments, boards and " +
                       "the rest. range: how far your local chat reaches. water: where swimming starts. colliders: the " +
                       "solid shapes near you. ghosts: where the network last put everyone (peach), beside where you see " +
                       "them (teal). Each one switches on and off; just xray says what's on and which areas you're in.",
                Run = RunXray,
                Complete = (s, a, i) => i == 0 ? Views.Keys.Concat(new[] { "all", "off" }) : i == 1 ? new[] { "on", "off" } : null,
            });
            shell.Register(new Command
            {
                Name = "wireframe",
                Group = Group,
                Usage = "wireframe [on|off]",
                Help = "Draws the whole world as wires, on your screen only.",
                Run = RunWireframe,
                Complete = (s, a, i) => i == 0 ? new[] { "on", "off" } : null,
            });
        }

        private static IEnumerator RunXray(Shell shell, Args args)
        {
            if (args.Count == 0)
            {
                Status(shell);
                return null;
            }
            if (args.Is(0, "off", "none"))
            {
                Xray.Views = XrayView.None;
                shell.Print("X-ray is off.");
                return null;
            }
            if (args.Is(0, "all"))
            {
                Xray.Views = XrayView.All;
                shell.Print("Every x-ray view is on. xray off ends it.");
                return null;
            }
            if (!Views.TryGetValue(args[0].ToLowerInvariant(), out XrayView view))
            {
                shell.Warn($"There's no x-ray view called {args[0]}. Try areas, range, water, colliders or ghosts.");
                return null;
            }
            bool on = args.Count > 1 ? args.Is(1, "on", "1", "true", "yes") : !Xray.Has(view);
            Xray.Views = on ? Xray.Views | view : Xray.Views & ~view;
            if (!on)
            {
                shell.Print($"xray {args[0]} is off.");
                return null;
            }
            switch (view)
            {
                case XrayView.Areas:
                    shell.PrintRich(Shell.Colored(Shell.TextColor, "Areas: ") +
                                    string.Join(Shell.Colored(Shell.DimColor, ", "), Xray.Kinds.Select(k => Shell.Colored(k.Hex, k.Name))));
                    PrintInside(shell);
                    break;
                case XrayView.Range:
                    shell.Print("Local chat and speech bubbles reach 5 m, up and down too. Each player's own game does the measuring, from where it sees you.");
                    break;
                case XrayView.Water:
                    shell.Print("Under the blue grid you swim. The lilac rings are the lake and the pool higher up.");
                    break;
                case XrayView.Colliders:
                    shell.Print("Solid shapes within 14 m. A plain box can stand in for a shape that can't be read.");
                    break;
                case XrayView.Ghosts:
                    shell.Print("Peach: where the network last put them. Teal: where you see them. They should nearly touch.");
                    PrintGhosts(shell);
                    break;
            }
            return null;
        }

        private static void Status(Shell shell)
        {
            List<string> on = Views.Where(v => Xray.Has(v.Value)).Select(v => v.Key).ToList();
            shell.Print(on.Count == 0 ? "X-ray is off. Try xray areas, range, water, colliders or ghosts." : "X-ray shows: " + string.Join(", ", on) + ".");
            PrintInside(shell);
            if (Xray.Has(XrayView.Ghosts))
            {
                PrintGhosts(shell);
            }
        }

        private static void PrintInside(Shell shell)
        {
            if (!Game.InWorld)
            {
                return;
            }
            List<string> inside = Xray.Inside();
            shell.Hint(inside.Count == 0 ? "The game says you're in no area now." : "The game says you're in: " + string.Join(", ", inside));
        }

        private static void PrintGhosts(Shell shell)
        {
            List<Xray.Ghost> ghosts = Xray.Ghosts();
            if (ghosts.Count == 0)
            {
                shell.Hint("Nobody else is here.");
            }
            foreach (Xray.Ghost ghost in ghosts)
            {
                shell.PrintRich(Shell.Colored(Shell.TextColor, $"{ghost.Gap,6:0.00} m  ") + ghost.Player.Name);
            }
        }

        private static IEnumerator RunWireframe(Shell shell, Args args)
        {
            bool on = args.Count == 0 ? !Wireframe.On : args.Is(0, "on", "1", "true", "yes");
            Wireframe.Set(on);
            shell.Print(on ? "Wires! Only you see them. wireframe off brings the world back." : "The world is solid again.");
            return null;
        }
    }
}
