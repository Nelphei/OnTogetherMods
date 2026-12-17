using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using BepInEx;
using BepInEx.Bootstrap;
using HarmonyLib;
using OnTogetherMods.Shared;
using UnityEngine;

namespace LiveSwap
{
    // Takes a running mod out and starts its new build in its place. The old copy stays in memory until
    // the game closes (that can't be helped), so everything that still runs its code has to go: its
    // patches on the game, taken off here, and its objects and the like, which the mod's own OnDestroy
    // cleans up.
    internal static class Swapper
    {
        // The icon row's patches are put on once, by whichever mod started first, and work for every
        // mod. They stay, even when that mod is swapped: its old copy keeps running them.
        private const string SharedPatches = "nelphei.ontogether.iconbar";

        // Objects go at the end of a frame, and a mod's OnDestroy usually removes more objects. The new
        // copy waits until that's all done, so the old one has saved what it wanted to.
        private const int SettleFrames = 4;

        // How long the new copy gets to show its icon before its window isn't opened again.
        private const int ReopenFrames = 120;

        public static IEnumerator Run(WatchedMod mod)
        {
            ModBuild build = mod.Ready;
            PluginInfo before = mod.Info;
            if (build == null || before == null || mod.Swapping)
            {
                yield break;
            }
            mod.Swapping = true;
            mod.Problem = null;
            string change = Change(before, build.Info);

            // Whatever can go wrong with loading goes wrong here, while the old copy is still running.
            Type type;
            try
            {
                type = Load(build);
            }
            catch (Exception e)
            {
                Plugin.Log.LogError($"{change}: couldn't load the new build, so the old one stays: {e}");
                mod.Refused("The new version can't be loaded, so the old one stays: " + e.Message);
                mod.Swapping = false;
                yield break;
            }

            bool windowOpen = IconBar.ShownIcons().Any(i => i.Id == mod.IconId && i.State == IconBar.State.Open);

            BaseUnityPlugin old = before.Instance;
            // "old == null" is also true for one that Unity has destroyed, but its patches may still be on.
            if (!ReferenceEquals(old, null))
            {
                try
                {
                    RemovePatches(old.GetType().Assembly);
                }
                catch (Exception e)
                {
                    Plugin.Log.LogError($"{change}: some of the old patches may still be on: {e}");
                }
            }
            if (old != null)
            {
                UnityEngine.Object.Destroy(old);
            }
            for (int i = 0; i < SettleFrames; i++)
            {
                yield return null;
            }

            string error = Start(mod.Guid, type, build);
            mod.Swapped();
            mod.Swapping = false;
            if (error != null)
            {
                mod.Problem = "The new version had an error while starting: " + error;
                Plugin.Log.LogError($"{change}: error while starting: {error}");
                yield break;
            }
            Plugin.Log.LogInfo($"{change}: swapped in.");

            for (int i = 0; windowOpen && i < ReopenFrames; i++)
            {
                yield return null;
                windowOpen = !IconBar.ClickIcon(mod.IconId, right: false);
            }
        }

        private static string Change(PluginInfo before, PluginInfo after)
        {
            Version from = before.Metadata.Version;
            Version to = after.Metadata.Version;
            return from == to ? $"{after.Metadata.Name} {to} (new build)" : $"{after.Metadata.Name} {from} -> {to}";
        }

        private static Type Load(ModBuild build)
        {
            Assembly assembly = build.Copy.Symbols != null
                ? Assembly.Load(build.Copy.Dll, build.Copy.Symbols)
                : Assembly.Load(build.Copy.Dll);
            // Throws if something it uses is missing.
            assembly.GetTypes();
            return assembly.GetType(build.TypeName, throwOnError: true);
        }

        private static void RemovePatches(Assembly owner)
        {
            foreach (MethodBase patched in Harmony.GetAllPatchedMethods().ToList())
            {
                Patches patches = Harmony.GetPatchInfo(patched);
                if (patches == null)
                {
                    continue;
                }
                IEnumerable<Patch> all = patches.Prefixes.Concat(patches.Postfixes).Concat(patches.Transpilers)
                    .Concat(patches.Finalizers).Concat(patches.ILManipulators);
                foreach (Patch patch in all.ToList())
                {
                    if (patch.PatchMethod?.Module.Assembly != owner ||
                        patch.owner.StartsWith(SharedPatches, StringComparison.Ordinal))
                    {
                        continue;
                    }
                    try
                    {
                        new Harmony(patch.owner).Unpatch(patched, patch.PatchMethod);
                    }
                    catch (Exception e)
                    {
                        Plugin.Log.LogError($"An old patch on {patched.DeclaringType?.Name}.{patched.Name} stays on: {e}");
                    }
                }
            }
        }

        // What BepInEx does to start a mod. Returns what went wrong, or null.
        private static string Start(string guid, Type type, ModBuild build)
        {
            string error = null;
            // Unity catches what a mod's Awake throws and only writes it to its log.
            Application.LogCallback listen = (message, stack, kind) =>
            {
                if (kind == LogType.Exception && error == null)
                {
                    error = message;
                }
            };
            Application.logMessageReceived += listen;
            try
            {
                // First, because the mod looks itself up here while it's being made.
                Chainloader.PluginInfos[guid] = build.Info;
                build.SetInstance((BaseUnityPlugin)Chainloader.ManagerObject.AddComponent(type));
            }
            catch (Exception e)
            {
                error = error ?? e.Message;
            }
            finally
            {
                Application.logMessageReceived -= listen;
            }
            return error;
        }
    }
}
