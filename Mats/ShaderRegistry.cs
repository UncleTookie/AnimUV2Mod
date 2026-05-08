using System.Collections.Generic;
using UnityEngine;

namespace AnimUV2
{
    public static class ShaderRegistry
    {
        public const string DefaultShader = "AnimUVGrid/AnimUVGrid2";
        public const string AltShader     = "AnimUVGrid/AnimUVGrid2_Transparent";

        private static readonly Dictionary<PrefabInfo, Shader> Tags =
            new Dictionary<PrefabInfo, Shader>();

        private static readonly Dictionary<PrefabInfo, Dictionary<string, Shader>> Pending =
            new Dictionary<PrefabInfo, Dictionary<string, Shader>>();

        public static void Tag(PrefabInfo prefab, Shader shader)
        {
            if (prefab != null && shader != null)
            {
                Tags[prefab] = shader;
            }
        }

        public static bool HasTag(PrefabInfo prefab)
        {
            return prefab != null && Tags.ContainsKey(prefab);
        }

        public static bool TryGet(PrefabInfo prefab, out Shader shader)
        {
            shader = null;
            return prefab != null && Tags.TryGetValue(prefab, out shader);
        }

        public static void DeferTargets(PrefabInfo prefab, Dictionary<string, Shader> targets)
        {
            if (prefab == null || targets == null || targets.Count == 0)
            {
                return;
            }

            Pending[prefab] = new Dictionary<string, Shader>(targets);
        }

        public static bool TakePending(PrefabInfo prefab, out Dictionary<string, Shader> targets)
        {
            targets = null;

            if (prefab == null || !Pending.TryGetValue(prefab, out targets))
            {
                return false;
            }

            Pending.Remove(prefab);
            return true;
        }

        public static void Clear()
        {
            Tags.Clear();
            Pending.Clear();
        }
    }

    internal static class ShaderProperties
    {
        public const string Enabled = "_AnimUV2Enabled";
        public const string Speed = "_AnimSpeed";
        public const string Aci = "_ACIMap";
        public const string Color = "_Color";
        public const string Color0 = "_ColorV0";
        public const string Color1 = "_ColorV1";
        public const string Color2 = "_ColorV2";
        public const string Color3 = "_ColorV3";
        public const string Cols = "_Columns";
        public const string Frames = "_FrameCount";
        public const string End0 = "_FrameEnd0";
        public const string End1 = "_FrameEnd1";
        public const string End2 = "_FrameEnd2";
        public const string End3 = "_FrameEnd3";
        public const string Frame = "_FrameIndex";
        public const string Start0 = "_FrameStart0";
        public const string Start1 = "_FrameStart1";
        public const string Start2 = "_FrameStart2";
        public const string Start3 = "_FrameStart3";
        public const string MainTex = "_MainTex";
        public const string Rows = "_Rows";
        public const string Spec = "_SpecColor";
        public const string UvAnim = "_uVAnimation";
        public const string Xys = "_XYSMap";
    }
}
