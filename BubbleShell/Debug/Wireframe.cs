using System;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.RenderGraphModule;
using UnityEngine.Rendering.Universal;

namespace BubbleShell
{
    // Draws the world as wires, on your screen only: the graphics card is told to draw lines instead of
    // filled triangles just before the world is drawn, and back to normal right after it. The steps after
    // that (copying the picture to the screen) are triangles too, so they have to stay filled.
    internal static class Wireframe
    {
        private static Switch _on;
        private static Switch _off;

        public static bool On { get; private set; }

        public static void Set(bool on)
        {
            if (on == On)
            {
                return;
            }
            On = on;
            if (on)
            {
                _on = _on ?? new Switch(true, RenderPassEvent.BeforeRenderingOpaques);
                _off = _off ?? new Switch(false, RenderPassEvent.AfterRenderingTransparents);
                RenderPipelineManager.beginCameraRendering += AddSwitches;
            }
            else
            {
                RenderPipelineManager.beginCameraRendering -= AddSwitches;
            }
        }

        private static void AddSwitches(ScriptableRenderContext context, Camera camera)
        {
            try
            {
                if (!Game.InWorld || camera != Camera.main)
                {
                    return;
                }
                ScriptableRenderer renderer = camera.GetUniversalAdditionalCameraData().scriptableRenderer;
                if (renderer != null)
                {
                    renderer.EnqueuePass(_on);
                    renderer.EnqueuePass(_off);
                }
            }
            catch (Exception e)
            {
                Set(false);
                Plugin.Log.LogError($"Wireframe didn't work, so it's off again: {e}");
            }
        }

        private sealed class Switch : ScriptableRenderPass
        {
            private readonly bool _wires;

            private sealed class Data
            {
                public bool Wires;
            }

            public Switch(bool wires, RenderPassEvent when)
            {
                _wires = wires;
                renderPassEvent = when;
            }

            public override void RecordRenderGraph(RenderGraph graph, ContextContainer frame)
            {
                // The file name is given because the compiler would fill in this file's full path, user folder
                // and all, and that would end up in the DLL. The game's build doesn't use it.
                using (IUnsafeRenderGraphBuilder builder = graph.AddUnsafePass("Bubble Shell wireframe " + (_wires ? "on" : "off"), out Data data, "Wireframe.cs"))
                {
                    data.Wires = _wires;
                    // It draws nothing itself, so without this it would be dropped as useless.
                    builder.AllowPassCulling(false);
                    builder.AllowGlobalStateModification(true);
                    builder.SetRenderFunc((Data d, UnsafeGraphContext to) => to.cmd.SetWireframe(d.Wires));
                }
            }
        }
    }
}
