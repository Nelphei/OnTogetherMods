using System;
using HarmonyLib;
using UnityEngine;

namespace PassNotes
{
    // While you type a note, tell the game "the player is typing", so its InputManager zeroes every
    // input and WASD doesn't walk you away. It's the same path chat uses. The notes box's typing box
    // also tells the game itself (TaskManager.OnWritingActive, like every typing box in the game),
    // but that ends the moment the box lets go of the keyboard, which is in the middle of the frame
    // you press Enter or Esc in. This covers the rest of that frame.
    // See reference/Assembly-CSharp/InputManager.cs (Update) and TaskManager.cs (IsCancelInputs).
    [HarmonyPatch(typeof(TaskManager), nameof(TaskManager.IsCancelInputs))]
    internal static class CancelInputsPatch
    {
        private static void Postfix(ref bool __result)
        {
            if (NotesHost.HoldsKeys)
            {
                __result = true;
            }
        }
    }

    [HarmonyPatch(typeof(InputManager), "Update")]
    internal static class InputPatch
    {
        private static readonly Action<InputManager, bool> SetEnterKeyDown = Setter(nameof(InputManager.EnterKeyDown));
        private static readonly Action<InputManager, bool> SetEnterKeyUp = Setter(nameof(InputManager.EnterKeyUp));
        private static readonly Action<InputManager, bool> SetMouse0Down = Setter(nameof(InputManager.IsMouseButton0Down));

        private static void Postfix(InputManager __instance)
        {
            // The typing path above still reports Enter, which would open the game's chat box, and
            // the note would be typed on into public chat. Enter passes the note instead. And while
            // the Notes tab is the chat box's picked tab, Enter starts a note, not a chat message.
            if (NotesHost.HoldsKeys || NotesHost.TakesEnter)
            {
                SetEnterKeyDown(__instance, false);
                SetEnterKeyUp(__instance, false);
            }
            // A click on the notes shouldn't also click the world behind them (pets, players, the
            // fishing rod). Only the press is hidden, so a click that started outside still ends.
            if (NotesHost.MouseOver(__instance.MouseOverUIObject))
            {
                SetMouse0Down(__instance, false);
            }
        }

        // The properties have private setters, so bind to them once instead of reflecting every frame.
        private static Action<InputManager, bool> Setter(string property)
        {
            return (Action<InputManager, bool>)Delegate.CreateDelegate(
                typeof(Action<InputManager, bool>), AccessTools.PropertySetter(typeof(InputManager), property));
        }
    }

    // The Notes tab in the game's chat box (the Stacked layout). The game's Global and Local tab
    // buttons only do something when the other one is picked (UIManager.ButtonGlobal / ButtonLocal
    // check TextChannelManager.Islocal), so with the Notes tab picked, a click on the tab the game
    // still thinks is picked would do nothing. Before either runs, NotesHost.ChatTabClicked lets go
    // of the Notes tab and flips Islocal, and the game's own code then does its whole switch.
    //
    // Put on by hand, not by PatchAll: if a game update renames these, only the Stacked layout is
    // lost (TabPatches.Applied stays false and the notes keep their own box).
    internal static class TabPatches
    {
        public static bool Applied { get; private set; }

        public static void Apply(Harmony harmony)
        {
            try
            {
                var global = AccessTools.Method(typeof(UIManager), nameof(UIManager.ButtonGlobal));
                var local = AccessTools.Method(typeof(UIManager), nameof(UIManager.ButtonLocal));
                if (global == null || local == null)
                {
                    Plugin.Log.LogWarning("The chat box's tab buttons have changed: the Stacked layout is off.");
                    return;
                }
                harmony.Patch(global, prefix: new HarmonyMethod(typeof(TabPatches), nameof(BeforeGlobal)));
                harmony.Patch(local, prefix: new HarmonyMethod(typeof(TabPatches), nameof(BeforeLocal)));
                Applied = true;
            }
            catch (Exception e)
            {
                Plugin.Log.LogWarning($"Couldn't patch the chat box's tab buttons: the Stacked layout is off. {e.Message}");
            }
        }

        private static void BeforeGlobal()
        {
            NotesHost.ChatTabClicked(false);
        }

        private static void BeforeLocal()
        {
            NotesHost.ChatTabClicked(true);
        }
    }
}
