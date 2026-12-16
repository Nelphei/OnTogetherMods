using System;
using System.IO;
using System.Linq;
using BepInEx;
using BepInEx.Bootstrap;
using HarmonyLib;
using Mono.Cecil;

namespace LiveSwap
{
    // A build of a mod, read from disk and checked, ready to load beside the copy that's running.
    internal sealed class ModBuild
    {
        // BepInEx fills these in itself when it loads a mod, so they can't be set from outside.
        private static readonly System.Reflection.MethodInfo SetLocation =
            AccessTools.PropertySetter(typeof(PluginInfo), nameof(PluginInfo.Location));
        private static readonly System.Reflection.MethodInfo SetInstanceOf =
            AccessTools.PropertySetter(typeof(PluginInfo), nameof(PluginInfo.Instance));

        public PluginInfo Info { get; private set; }
        public string TypeName { get; private set; }
        public CopyMaker.Copy Copy { get; private set; }

        // Everything comes from memory, so nothing on disk is held. Safe on another thread.
        // Throws when the file isn't a build of this mod that can be loaded.
        public static ModBuild Read(string path, string guid)
        {
            byte[] dll = File.ReadAllBytes(path);
            string symbolsPath = Path.ChangeExtension(path, ".pdb");
            if (File.Exists(symbolsPath))
            {
                try
                {
                    return Read(path, guid, dll, File.ReadAllBytes(symbolsPath));
                }
                catch (Exception e)
                {
                    // Usually a .pdb from another build. Anything wrong with the DLL itself shows up below.
                    Plugin.Log.LogDebug($"No line numbers for {Path.GetFileName(path)}: {e.Message}");
                }
            }
            return Read(path, guid, dll, null);
        }

        private static ModBuild Read(string path, string guid, byte[] dll, byte[] symbols)
        {
            var build = new ModBuild();
            build.Copy = CopyMaker.Make(dll, symbols, new[] { Paths.ManagedPath, Paths.BepInExAssemblyDirectory }, assembly =>
            {
                TypeDefinition type = assembly.MainModule.Types.FirstOrDefault(t =>
                    t.CustomAttributes.Any(a => a.AttributeType.FullName == typeof(BepInPlugin).FullName));
                PluginInfo info = type != null ? Chainloader.ToPluginInfo(type) : null;
                if (info == null)
                {
                    throw new InvalidDataException("There's no mod in this file.");
                }
                if (info.Metadata.GUID != guid)
                {
                    throw new InvalidDataException($"This file holds another mod: {info.Metadata.Name}.");
                }
                // Mods find the files beside their DLL with this.
                SetLocation.Invoke(info, new object[] { path });
                build.Info = info;
                build.TypeName = type.FullName;
            });
            return build;
        }

        // Other mods reach a mod through this, and see whether it's running.
        public void SetInstance(BaseUnityPlugin plugin)
        {
            SetInstanceOf.Invoke(Info, new object[] { plugin });
        }
    }
}
