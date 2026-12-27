using System;
using UnityEngine;

namespace CompactSuitDocks
{
    internal static class DockFinish
    {
        // Multipliers on the original warm metal. Keep some contrast in the shadows.
        private static readonly Color Graphite = new Color(0.34f, 0.38f, 0.49f);
        private static readonly Color Gold = new Color(1.85f, 1.45f, 0.65f);

        internal static void Apply(KBatchedAnimController controller, MeterController meter)
        {
            // The meter has its own controller. Leave the moving needle legible.
            meter.SetSymbolTint("meter_scale", new Color32(255, 194, 80, 255));

            // Only colour hardware present on the empty dock, even when loading
            // a save with a suit already installed. Never edit the shared build.
            var files = controller.AnimFiles;
            if (files == null || files.Length == 0 || files[0] == null)
                return;
            var data = files[0].GetData();
            if (data?.build == null)
                return;
            // The string overload searches the entire batch, including other buildings.
            KAnim.Anim empty = null;
            for (int i = 0; i < data.animCount; i++)
            {
                var anim = data.GetAnim(i);
                if (anim.name == "no_suit")
                {
                    empty = anim;
                    break;
                }
            }
            if (empty == null || !empty.TryGetFrame(data.animBatchTag, 0, out var frame))
                return;

            var group = KAnimBatchManager.Instance().GetBatchGroupData(data.animBatchTag);
            var build = data.build;
            for (int i = 0; i < frame.numElements; i++)
            {
                var element = group.GetFrameElement(frame.firstElementIdx + i);
                var symbol = build.GetSymbol(element.symbol);
                if (symbol == null || symbol.frameLookup == null || element.frame < 0 ||
                    symbol.GetFrameIdx(element.frame) < 0)
                    continue;

                var sprite = symbol.GetFrame(element.frame);
                var size = sprite.bboxMax - sprite.bboxMin;
                var matrix = element.transform;
                var center = matrix.MultiplyPoint((sprite.bboxMin + sprite.bboxMax) * 0.5f);
                float width = Math.Abs(matrix.m00 * size.x) + Math.Abs(matrix.m01 * size.y);
                float height = Math.Abs(matrix.m10 * size.x) + Math.Abs(matrix.m11 * size.y);
                // Only horizontal pieces crossing the dock centre can be trim.
                // Short bars at either side stay graphite even if individually drawn.
                bool trim = IsTrim(center.x, width, height);
                controller.SetSymbolTint(element.symbol, trim ? Gold : Graphite);
            }

            // AnimTileable can reveal these after a neighbouring dock is removed.
            controller.SetSymbolTint("cap_left", Graphite);
            controller.SetSymbolTint("cap_right", Graphite);
            controller.SetSymbolTint("cap_left_fg", Graphite);
            controller.SetSymbolTint("cap_right_fg", Graphite);
        }

        internal static bool IsTrim(float centerX, float width, float height) =>
            height > 0 && width >= 2f * height && Math.Abs(centerX) <= width * 0.25f;
    }
}
