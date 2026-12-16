using System;
using System.Reflection;
using BepInEx;
using BepInEx.Bootstrap;
using UnityEngine;

namespace OnTogetherMods.Shared
{
    // Something read from another mod through reflection, so this mod works with or without it.
    // Value looks it up the first time it's asked for, and again when that mod's running copy has
    // changed (Live Swap puts a new build in while the game runs, and the old copy's types stay in
    // memory, where AccessTools.TypeByName would keep finding them). Null while the mod isn't there.
    internal sealed class ModLink<T> where T : class
    {
        private readonly string _guid;
        private readonly Func<BaseUnityPlugin, T> _look;
        private BaseUnityPlugin _from;
        private T _value;

        public ModLink(string guid, Func<BaseUnityPlugin, T> look)
        {
            _guid = guid;
            _look = look;
        }

        public T Value
        {
            get
            {
                BaseUnityPlugin plugin = Chainloader.PluginInfos.TryGetValue(_guid, out PluginInfo info) ? info.Instance : null;
                // Also true for a copy that has just been taken out.
                if (plugin == null)
                {
                    return null;
                }
                if (!ReferenceEquals(plugin, _from))
                {
                    _from = plugin;
                    _value = null;
                    try
                    {
                        _value = _look(plugin);
                    }
                    catch (Exception e)
                    {
                        Debug.LogWarning($"[OnTogetherMods] Couldn't read from {info.Metadata.Name}: {e.Message}");
                    }
                }
                return _value;
            }
        }
    }

    internal static class ModLink
    {
        private const BindingFlags AnyStatic = BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic;

        // A type of the copy of the mod that's running now, or null.
        public static Type Type(BaseUnityPlugin plugin, string name) => plugin.GetType().Assembly.GetType(name);

        // Reads a static true-or-false property of the mod, or null if it doesn't have it.
        public static Func<bool> Flag(BaseUnityPlugin plugin, string type, string property)
        {
            MethodInfo getter = Type(plugin, type)?.GetProperty(property, AnyStatic)?.GetGetMethod(nonPublic: true);
            return getter != null ? (Func<bool>)Delegate.CreateDelegate(typeof(Func<bool>), getter) : null;
        }
    }
}
