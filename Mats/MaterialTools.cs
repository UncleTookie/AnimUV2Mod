using System;
using System.Collections.Generic;
using UnityEngine;

namespace AnimUV2
{
    public static class MaterialTools
    {
        private const float LodFrame = 0f;
        private static readonly HashSet<string> SafeTexProps = new HashSet<string>(StringComparer.Ordinal)
        {
            ShaderProperties.MainTex,
            ShaderProperties.Xys,
            ShaderProperties.Aci
        };

        public static void ApplyPair(Material main, Material lod, Shader shader)
        {
            if (main != null)
            {
                ApplyMain(main, shader);
            }

            if (lod != null)
            {
                ApplyMain(lod, shader);
                PrepareLod(lod);
            }
        }

        public static void ApplyMain(Material material, Shader shader)
        {
            if (material == null || shader == null) return;

            Texture mainTex = material.HasProperty(ShaderProperties.MainTex) ? material.GetTexture(ShaderProperties.MainTex) : null;
            Texture xysTex = material.HasProperty(ShaderProperties.Xys) ? material.GetTexture(ShaderProperties.Xys) : null;
            Texture aciTex = material.HasProperty(ShaderProperties.Aci) ? material.GetTexture(ShaderProperties.Aci) : null;
            bool hasColor = material.HasProperty(ShaderProperties.Color);
            Color color = hasColor ? material.GetColor(ShaderProperties.Color) : default(Color);

            material.shader = shader;

            if (mainTex != null && material.HasProperty(ShaderProperties.MainTex)) material.SetTexture(ShaderProperties.MainTex, mainTex);
            if (xysTex != null && material.HasProperty(ShaderProperties.Xys)) material.SetTexture(ShaderProperties.Xys, xysTex);
            if (aciTex != null && material.HasProperty(ShaderProperties.Aci)) material.SetTexture(ShaderProperties.Aci, aciTex);

            if (hasColor && material.HasProperty(ShaderProperties.Color))
            {
                material.SetColor(ShaderProperties.Color, color);
            }
        }

        public static void ApplySubMain(BuildingInfoBase info, Shader shader)
        {
            if (info == null || shader == null) return;

            Renderer renderer = info.GetComponent<Renderer>();
            if (renderer != null && renderer.sharedMaterial != null)
            {
                ApplyMain(renderer.sharedMaterial, shader);
                info.m_material = renderer.sharedMaterial;
                return;
            }

            ApplyMain(info.m_material, shader);
        }

        public static bool IsAnimShader(Material material)
        {
            return material != null
                && material.shader != null
                && (string.Equals(material.shader.name, ShaderRegistry.DefaultShader, StringComparison.Ordinal)
                    || string.Equals(material.shader.name, ShaderRegistry.AltShader, StringComparison.Ordinal));
        }

        public static void SetTextureSafe(Material material, string propName, Texture texture)
        {
            if (material == null || string.IsNullOrEmpty(propName)) return;

            if (texture == null && IsAnimShader(material) && SafeTexProps.Contains(propName))
            {
                return;
            }

            material.SetTexture(propName, texture);
        }

        public static void PrepareLod(Material material)
        {
            if (material == null) return;

            if (material.HasProperty(ShaderProperties.Speed))
            {
                material.SetFloat(ShaderProperties.Speed, 0f);
            }

            if (material.HasProperty(ShaderProperties.Frame))
            {
                material.SetFloat(ShaderProperties.Frame, LodFrame);
            }

            if (material.HasProperty(ShaderProperties.UvAnim))
            {
                Vector4 uvAnim = material.GetVector(ShaderProperties.UvAnim);
                uvAnim.w = 0f;
                material.SetVector(ShaderProperties.UvAnim, uvAnim);
            }
        }

        public static void PrepareLods(PrefabInfo prefab)
        {
            if (prefab is PropInfo prop)
            {
                PrepareLod(prop.m_lodMaterial);
                PrepareLod(prop.m_lodMaterialCombined);
                return;
            }

            if (!(prefab is BuildingInfo building))
            {
                return;
            }

            PrepareLod(building.m_lodMaterial);
            PrepareLod(building.m_lodMaterialCombined);

            if (building.m_subMeshes == null) return;

            foreach (BuildingInfo.MeshInfo sub in building.m_subMeshes)
            {
                BuildingInfoBase subInfo = sub?.m_subInfo;
                if (subInfo == null) continue;

                PrepareLod(subInfo.m_lodMaterial);
                PrepareLod(subInfo.m_lodMaterialCombined);
            }
        }

        public static void SyncMaterials(PrefabInfo prefab)
        {
            if (prefab is PropInfo prop)
            {
                SyncPropMaterials(prop);
                return;
            }

            if (prefab is BuildingInfo building)
            {
                SyncBuildingMaterials(building);
            }
        }

        private static void SyncPropMaterials(PropInfo prop)
        {
            Renderer mainRenderer = prop.GetComponent<Renderer>();
            if (mainRenderer != null)
            {
                prop.m_material = mainRenderer.sharedMaterial;
            }

            if (prop.m_lodObject == null) return;

            Renderer lodRenderer = prop.m_lodObject.GetComponent<Renderer>();
            if (lodRenderer == null) return;

            prop.m_lodMaterial = lodRenderer.sharedMaterial;
            PrepareLod(prop.m_lodMaterial);
        }

        private static void SyncBuildingMaterials(BuildingInfo building)
        {
            Renderer mainRenderer = building.GetComponent<Renderer>();
            if (mainRenderer != null)
            {
                building.m_material = mainRenderer.sharedMaterial;
            }

            if (building.m_lodObject != null)
            {
                Renderer lodRenderer = building.m_lodObject.GetComponent<Renderer>();
                if (lodRenderer != null)
                {
                    building.m_lodMaterial = lodRenderer.sharedMaterial;
                    PrepareLod(building.m_lodMaterial);
                }
            }

            if (building.m_subMeshes == null) return;

            foreach (BuildingInfo.MeshInfo sub in building.m_subMeshes)
            {
                SyncSubmeshMaterials(sub?.m_subInfo);
            }
        }

        private static void SyncSubmeshMaterials(BuildingInfoBase subInfo)
        {
            if (subInfo == null) return;

            Renderer subRenderer = subInfo.GetComponent<Renderer>();
            if (subRenderer != null)
            {
                subInfo.m_material = subRenderer.sharedMaterial;
            }

            if (subInfo.m_lodObject == null) return;

            Renderer subLodRenderer = subInfo.m_lodObject.GetComponent<Renderer>();
            if (subLodRenderer == null) return;

            subInfo.m_lodMaterial = subLodRenderer.sharedMaterial;
            PrepareLod(subInfo.m_lodMaterial);
        }

        public static bool ApplyTargets(BuildingInfo building, Dictionary<string, Shader> targets)
        {
            if (building == null || targets == null) return false;

            bool applied = false;
            foreach (KeyValuePair<string, Shader> target in targets)
            {
                applied |= ApplyTarget(building, target.Key, target.Value);
            }

            return applied;
        }

        private static bool ApplyTarget(BuildingInfo building, string target, Shader shader)
        {
            if (string.IsNullOrEmpty(target) || shader == null) return false;

            if (string.Equals(target, "root", StringComparison.Ordinal))
            {
                ShaderRegistry.Tag(building, shader);
                ApplyPair(building.m_material, building.m_lodMaterial, shader);
                PrepareLod(building.m_lodMaterialCombined);
                return true;
            }

            BuildingInfoBase subInfo = FindSub(building, target);
            if (subInfo == null) return false;

            ShaderRegistry.Tag(subInfo, shader);
            ApplySubMain(subInfo, shader);
            return true;
        }

        public static void ApplySubShaders(BuildingInfo.MeshInfo[] subMeshes)
        {
            if (subMeshes == null)
            {
                return;
            }

            foreach (BuildingInfo.MeshInfo sub in subMeshes)
            {
                BuildingInfoBase subInfo = sub?.m_subInfo;
                if (subInfo == null || !ShaderRegistry.TryGet(subInfo, out Shader shader))
                {
                    continue;
                }

                ApplySubMain(subInfo, shader);
            }
        }

        public static BuildingInfoBase FindSub(BuildingInfo building, string path)
        {
            if (building == null || string.IsNullOrEmpty(path)) return null;

            string[] segments = path.Split('/');
            BuildingInfo.MeshInfo[] current = building.m_subMeshes;
            BuildingInfoBase resolved = null;

            for (int i = 0; i < segments.Length; i++)
            {
                if (current == null) return null;
                if (!int.TryParse(segments[i], out int index)) return null;
                if (index < 0 || index >= current.Length) return null;

                resolved = current[index]?.m_subInfo;
                if (resolved == null) return null;

                if (i == segments.Length - 1)
                {
                    return resolved;
                }

                BuildingInfoSub nestedSub = resolved as BuildingInfoSub;
                current = nestedSub?.m_subMeshes;
            }

            return resolved;
        }

    }
}
