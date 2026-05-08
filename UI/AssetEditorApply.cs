using UnityEngine;

namespace AnimUV2
{
    internal static class AssetEditorApply
    {
        public static void Apply(Shader shader, AnimUvSettings settings)
        {
            if (settings.Target == AssetEditorTarget.Submesh)
            {
                ApplySubmeshes(shader, settings);
                return;
            }

            if (settings.Target == AssetEditorTarget.Building)
            {
                ApplyBuilding(shader, settings);
                return;
            }

            ApplyProp(shader, settings);
        }

        private static int GetInt(Material material, string propertyName, int fallback)
        {
            if (!material.HasProperty(propertyName))
            {
                return fallback;
            }

            return Mathf.RoundToInt(material.GetFloat(propertyName));
        }

        private static void ApplyFrameRange(Material material, int animationId, int frameStart, int frameEnd, int frameCount)
        {
            int defaultEnd = Mathf.Max(0, frameCount - 1);

            int slot0Start = GetInt(material, ShaderProperties.Start0, 0);
            int slot0End = GetInt(material, ShaderProperties.End0, defaultEnd);
            int slot1Start = GetInt(material, ShaderProperties.Start1, 0);
            int slot1End = GetInt(material, ShaderProperties.End1, defaultEnd);
            int slot2Start = GetInt(material, ShaderProperties.Start2, 0);
            int slot2End = GetInt(material, ShaderProperties.End2, defaultEnd);
            int slot3Start = GetInt(material, ShaderProperties.Start3, 0);
            int slot3End = GetInt(material, ShaderProperties.End3, defaultEnd);

            if (animationId < 0 || animationId == 0)
            {
                slot0Start = frameStart;
                slot0End = frameEnd;
            }
            if (animationId < 0 || animationId == 1)
            {
                slot1Start = frameStart;
                slot1End = frameEnd;
            }
            if (animationId < 0 || animationId == 2)
            {
                slot2Start = frameStart;
                slot2End = frameEnd;
            }
            if (animationId < 0 || animationId == 3)
            {
                slot3Start = frameStart;
                slot3End = frameEnd;
            }

            SetFloatIfPresent(material, ShaderProperties.Start0, slot0Start);
            SetFloatIfPresent(material, ShaderProperties.End0, slot0End);
            SetFloatIfPresent(material, ShaderProperties.Start1, slot1Start);
            SetFloatIfPresent(material, ShaderProperties.End1, slot1End);
            SetFloatIfPresent(material, ShaderProperties.Start2, slot2Start);
            SetFloatIfPresent(material, ShaderProperties.End2, slot2End);
            SetFloatIfPresent(material, ShaderProperties.Start3, slot3Start);
            SetFloatIfPresent(material, ShaderProperties.End3, slot3End);
        }

        private static void ApplyAnimUv(Material material, Shader shader, AnimUvSettings settings, bool includeFrameRange)
        {
            MaterialTools.ApplyMain(material, shader);

            SetFloatIfPresent(material, ShaderProperties.Enabled, 1f);
            SetFloatIfPresent(material, ShaderProperties.Cols, settings.Columns);
            SetFloatIfPresent(material, ShaderProperties.Rows, settings.Rows);
            SetFloatIfPresent(material, ShaderProperties.Frames, settings.FrameCount);
            if (includeFrameRange) ApplyFrameRange(material, settings.AnimationId, settings.FrameStart, settings.FrameEnd, settings.FrameCount);
            SetFloatIfPresent(material, ShaderProperties.Speed, settings.AnimSpeed);
            SetFloatIfPresent(material, ShaderProperties.Frame, 0f);
        }

        private static void ApplyLod(Material material, Shader shader, AnimUvSettings settings)
        {
            MaterialTools.ApplyMain(material, shader);

            SetFloatIfPresent(material, ShaderProperties.Cols, settings.Columns);
            SetFloatIfPresent(material, ShaderProperties.Rows, settings.Rows);
            SetFloatIfPresent(material, ShaderProperties.Frames, settings.FrameCount);
            ApplyFrameRange(material, settings.AnimationId, settings.FrameStart, settings.FrameEnd, settings.FrameCount);
            SetFloatIfPresent(material, ShaderProperties.Speed, 0f);
            SetFloatIfPresent(material, ShaderProperties.Frame, 0f);
        }

        private static void SetFloatIfPresent(Material material, string propertyName, float value)
        {
            if (material.HasProperty(propertyName))
            {
                material.SetFloat(propertyName, value);
            }
        }

        private static void ApplyProp(Shader shader, AnimUvSettings settings)
        {
            var asset = ToolsModifierControl.toolController.m_editPrefabInfo as PropInfo;
            if (asset == null) return;

            var renderers = asset.GetComponentsInChildren<Renderer>(true);
            if (renderers.Length == 0) return;

            for (int i = 0; i < renderers.Length; i++)
            {
                var renderer = renderers[i];
                var material = renderer.sharedMaterial;
                if (material == null) continue;

                ApplyAnimUv(material, shader, settings, true);
            }
        }

        private static void ApplySubmeshes(Shader shader, AnimUvSettings settings)
        {
            var asset = ToolsModifierControl.toolController.m_editPrefabInfo as BuildingInfo;
            if (asset == null) return;
            if (asset.m_subMeshes == null || asset.m_subMeshes.Length == 0) return;

            for (int i = 0; i < asset.m_subMeshes.Length; i++)
            {
                if (settings.SubmeshIndex >= 0 && i != settings.SubmeshIndex) continue;

                var subInfo = asset.m_subMeshes[i]?.m_subInfo;
                if (subInfo == null) continue;

                var subRenderers = subInfo.GetComponentsInChildren<Renderer>(true);

                for (int r = 0; r < subRenderers.Length; r++)
                {
                    var renderer = subRenderers[r];
                    var material = renderer.sharedMaterial;
                    if (material == null) continue;

                    ApplyAnimUv(material, shader, settings, false);
                }
            }
        }

        private static void ApplyBuilding(Shader shader, AnimUvSettings settings)
        {
            var asset = ToolsModifierControl.toolController.m_editPrefabInfo as BuildingInfo;
            if (asset == null) return;

            Renderer renderer = asset.GetComponent<Renderer>();
            Material material = asset.m_material ?? (renderer != null ? renderer.sharedMaterial : null);
            if (material == null) return;

            ApplyAnimUv(material, shader, settings, true);

            asset.m_material = material;

            if (renderer != null)
            {
                renderer.sharedMaterial = material;
            }

            if (asset.m_lodMaterial != null)
            {
                Material lodMaterial = asset.m_lodMaterial;
                ApplyLod(lodMaterial, shader, settings);
                asset.m_lodMaterial = lodMaterial;
            }
        }
    }
}
