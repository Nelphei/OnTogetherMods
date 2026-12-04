using System;
using HarmonyLib;

namespace RoomHop
{
    // While you type in the window (search or session code), tell the game "the player is typing", so
    // its InputManager zeroes every input and WASD doesn't walk you away. It's the same path chat uses.
    // See reference/Assembly-CSharp/InputManager.cs (Update) and TaskManager.cs (IsCancelInputs).
    [HarmonyPatch(typeof(TaskManager), nameof(TaskManager.IsCancelInputs))]
    internal static class CancelInputsPatch
    {
        private static void Postfix(ref bool __result)
        {
            if (HopWindow.HoldsKeys)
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
            // The typing path above still reports Enter, which would open chat. Enter finishes the
            // search or joins the code instead.
            if (HopWindow.HoldsKeys)
            {
                SetEnterKeyDown(__instance, false);
                SetEnterKeyUp(__instance, false);
            }
            // A click on the window shouldn't also click the world behind it (pets, players, the
            // fishing rod). Only the press is hidden, so a click that started outside still ends.
            if (HopWindow.IsMouseOver)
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

    // After a Steam invite, the game asks Steam about that one session (SteamLobbyManager.CheckLobby)
    // and takes the next answer about ANY session as its go-ahead. An answer to one of Room Hop's
    // own questions (a friend's session, a hop's check) arriving first would make it join before
    // the invite's details are in, which ends with you back on the main menu. Room Hop stops asking
    // while that check runs (LobbyData.Paused); this keeps an answer already on its way from
    // counting, and whatever Steam sends in the seconds after a session search. Otherwise answers
    // about other sessions reach the game as before.
    [HarmonyPatch(typeof(SteamLobbyManager), "OnLobbyDataUpdated")]
    internal static class InviteCheckPatch
    {
        private static bool Prefix(Steamworks.LobbyDataUpdate_t lobbyDataUpdate, bool ____isCheckOneLobby, string ___CheckLobbyString)
        {
            try
            {
                ulong lobby = lobbyDataUpdate.m_ulSteamIDLobby;
                if (!____isCheckOneLobby || !ulong.TryParse(___CheckLobbyString, out ulong invited) || lobby == invited)
                {
                    return true;
                }
                return !(LobbyData.IsOurs(lobby) || Hopper.IsWaitingFor(lobby) || SessionSearch.JustAsked);
            }
            catch (Exception e)
            {
                Plugin.Log.LogError(e);
                return true;
            }
        }
    }

    // A host's answer to a join request sent from the world: see Hopper.ReadAnswer.
    [HarmonyPatch(typeof(LobbyRequestManager), "Update")]
    internal static class RequestAnswerPatch
    {
        private static void Prefix()
        {
            try
            {
                Hopper.ReadAnswer();
            }
            catch (Exception e)
            {
                Plugin.Log.LogError(e);
            }
        }
    }
}
