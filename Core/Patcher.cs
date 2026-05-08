using System;
using System.Collections.Generic;
using System.Reflection;
using ColossalFramework.Importers;
using HarmonyLib;
using UnityEngine;

namespace AnimUV2
{
    public static class Patcher
    {
        private const string Id = "animuv2.shader.patcher";
        private static bool _patched;

        public static void PatchAll()
        {
            if (_patched) return;
            _patched = true;

            var harmony = new Harmony(Id);
            harmony.PatchAll(Assembly.GetExecutingAssembly());
            PatchLsmr(harmony);
        }

        public static void UnpatchAll()
        {
            if (!_patched) return;
            _patched = false;

            var harmony = new Harmony(Id);
            harmony.UnpatchAll(Id);
        }

        private static void PatchLsmr(Harmony harmony)
        {
            MethodInfo deserialize = AccessTools.Method("LoadingScreenModRevisited.AssetDeserializer:DeserializeMaterial");
            if (deserialize == null)
            {
                return;
            }

            MethodInfo transpiler = AccessTools.Method(typeof(Patcher), nameof(LsmrTranspiler));
            harmony.Patch(deserialize, transpiler: new HarmonyMethod(transpiler));
        }

        public static IEnumerable<CodeInstruction> LsmrTranspiler(IEnumerable<CodeInstruction> instructions)
        {
            MethodInfo findShader = AccessTools.Method(typeof(Shader), nameof(Shader.Find), new[] { typeof(string) });
            MethodInfo resolve = AccessTools.Method(typeof(Patcher), nameof(ResolveLsmrShader));
            MethodInfo setTexture = AccessTools.Method(typeof(Material), nameof(Material.SetTexture), new[] { typeof(string), typeof(Texture) });
            MethodInfo safeTexture = AccessTools.Method(typeof(MaterialTools), nameof(MaterialTools.SetTextureSafe));
            bool afterShaderFind = false;

            foreach (CodeInstruction instruction in instructions)
            {
                if (instruction.Calls(findShader))
                {
                    instruction.operand = resolve;
                    afterShaderFind = true;
                }
                else if (afterShaderFind && instruction.Calls(setTexture))
                {
                    instruction.operand = safeTexture;
                }

                yield return instruction;
            }
        }

        public static Shader ResolveLsmrShader(string shaderName)
        {
            Shader shader = ShaderLoader.ResolveShader(shaderName);
            if (shader != null)
            {
                return shader;
            }

            if (IsOurShader(shaderName))
            {
                Debug.LogError($"[AnimUV2] Failed to resolve custom shader '{shaderName}' during material load.");
                return Shader.Find("Custom/Buildings/Building/Default")
                    ?? Shader.Find("Custom/Props/Prop/Default")
                    ?? Shader.Find("Diffuse");
            }

            return null;
        }

        private static bool IsOurShader(string shaderName)
        {
            return string.Equals(shaderName, ShaderRegistry.DefaultShader, StringComparison.Ordinal)
                || string.Equals(shaderName, ShaderRegistry.AltShader, StringComparison.Ordinal);
        }
    }

    [HarmonyPatch(typeof(ImportAsset), "CopyMaterialProperties")]
    public static class ImportMaterialPatch
    {
        private static readonly FieldInfo IsImportedAssetField =
            AccessTools.Field(typeof(ImportAsset), "m_IsImportedAsset");

        private static readonly FieldInfo ObjectField =
            AccessTools.Field(typeof(ImportAsset), "m_Object");

        public static Exception Finalizer(Exception __exception, List<Material[]> __state)
        {
            DestroySnapshots(__state);
            return __exception;
        }

        public static void Prefix(ImportAsset __instance, ref List<Material[]> __state)
        {
            bool isImportedAsset = (bool)IsImportedAssetField.GetValue(__instance);
            if (isImportedAsset)
            {
                return;
            }

            PrefabInfo editPrefab = ToolsModifierControl.toolController?.m_editPrefabInfo;
            if (editPrefab == null
                || (!(editPrefab is BuildingInfo) && !(editPrefab is PropInfo))
                || !ShaderRegistry.HasTag(editPrefab))
            {
                return;
            }

            GameObject importObject = ObjectField.GetValue(__instance) as GameObject;
            if (importObject == null)
            {
                return;
            }

            Renderer[] renderers = importObject.GetComponentsInChildren<Renderer>(true);
            var snapshots = new List<Material[]>(renderers.Length);
            foreach (Renderer renderer in renderers)
            {
                Material[] sourceMaterials = renderer.sharedMaterials;
                var clones = new Material[sourceMaterials.Length];
                for (int i = 0; i < sourceMaterials.Length; i++)
                {
                    Material source = sourceMaterials[i];
                    clones[i] = source != null ? new Material(source) : null;
                }

                snapshots.Add(clones);
            }

            __state = snapshots;
        }

        public static void Postfix(ImportAsset __instance, List<Material[]> __state)
        {
            GameObject importObject = ObjectField.GetValue(__instance) as GameObject;
            bool isImportedAsset = (bool)IsImportedAssetField.GetValue(__instance);
            if (isImportedAsset)
            {
                return;
            }

            PrefabInfo editPrefab = ToolsModifierControl.toolController?.m_editPrefabInfo;
            if (editPrefab == null
                || (!(editPrefab is BuildingInfo) && !(editPrefab is PropInfo))
                || !ShaderRegistry.TryGet(editPrefab, out Shader shader))
            {
                return;
            }

            if (importObject == null)
            {
                return;
            }

            Renderer[] renderers = importObject.GetComponentsInChildren<Renderer>(true);
            for (int rendererIndex = 0; rendererIndex < renderers.Length; rendererIndex++)
            {
                Renderer renderer = renderers[rendererIndex];
                Material[] targetMaterials = renderer.sharedMaterials;
                Material[] snapshots = __state != null && rendererIndex < __state.Count
                    ? __state[rendererIndex]
                    : null;

                for (int materialIndex = 0; materialIndex < targetMaterials.Length; materialIndex++)
                {
                    Material target = targetMaterials[materialIndex];
                    Material snapshot = snapshots != null && materialIndex < snapshots.Length
                        ? snapshots[materialIndex]
                        : null;

                    if (target == null)
                    {
                        if (snapshot != null)
                        {
                            UnityEngine.Object.DestroyImmediate(snapshot);
                            snapshots[materialIndex] = null;
                        }
                        continue;
                    }

                    target.shader = shader;
                    if (snapshot == null)
                    {
                        continue;
                    }

                    target.CopyPropertiesFromMaterial(snapshot);
                    UnityEngine.Object.DestroyImmediate(snapshot);
                    snapshots[materialIndex] = null;
                }

                if (snapshots == null)
                {
                    continue;
                }

                for (int snapshotIndex = targetMaterials.Length; snapshotIndex < snapshots.Length; snapshotIndex++)
                {
                    Material snapshot = snapshots[snapshotIndex];
                    if (snapshot != null)
                    {
                        UnityEngine.Object.DestroyImmediate(snapshot);
                        snapshots[snapshotIndex] = null;
                    }
                }
            }

            DestroySnapshots(__state);
            MaterialTools.SyncMaterials(editPrefab);
            MaterialTools.PrepareLods(editPrefab);
        }

        private static void DestroySnapshots(List<Material[]> snapshotsByRenderer)
        {
            if (snapshotsByRenderer == null)
            {
                return;
            }

            foreach (Material[] snapshots in snapshotsByRenderer)
            {
                if (snapshots == null)
                {
                    continue;
                }

                for (int i = 0; i < snapshots.Length; i++)
                {
                    Material snapshot = snapshots[i];
                    if (snapshot == null)
                    {
                        continue;
                    }

                    UnityEngine.Object.DestroyImmediate(snapshot);
                    snapshots[i] = null;
                }
            }

            snapshotsByRenderer.Clear();
        }
    }

    [HarmonyPatch(typeof(PrefabInfo), "EditorInstantiateRendererProperties")]
    public static class EditorRendererPatch
    {
        public static void Postfix(PrefabInfo __instance)
        {
            if (!(__instance is BuildingInfo) && !(__instance is PropInfo))
            {
                return;
            }

            if (!ShaderRegistry.TryGet(__instance, out Shader shader))
            {
                return;
            }

            foreach (Renderer renderer in __instance.GetComponentsInChildren<Renderer>(true))
            {
                if (renderer.sharedMaterial != null)
                {
                    renderer.sharedMaterial.shader = shader;
                }
            }

            MaterialTools.SyncMaterials(__instance);
            MaterialTools.PrepareLods(__instance);
        }
    }

    [HarmonyPatch(typeof(DecorationPropertiesPanel), "ProcessIndirectFields")]
    public static class DecorationFieldsPatch
    {
        private static readonly FieldInfo VariationsField =
            AccessTools.Field(typeof(DecorationPropertiesPanel), "m_Variations");

        public static void Prefix(DecorationPropertiesPanel __instance)
        {
            Array variationRows = VariationsField?.GetValue(__instance) as Array;
            int count = variationRows != null ? variationRows.Length : 0;
            if (count <= 0)
            {
                return;
            }

            PrefabInfo editPrefab = ToolsModifierControl.toolController?.m_editPrefabInfo;
            if (editPrefab is PropInfo prop)
            {
                EnsurePropVariations(prop, count);
            }
        }

        private static void EnsurePropVariations(PropInfo prop, int count)
        {
            if (prop.m_variations != null && prop.m_variations.Length >= count)
            {
                return;
            }

            int oldLength = prop.m_variations != null ? prop.m_variations.Length : 0;
            Array.Resize(ref prop.m_variations, count);

            for (int i = oldLength; i < prop.m_variations.Length; i++)
            {
                prop.m_variations[i].m_probability = 0;
            }
        }
    }

    [HarmonyPatch(typeof(AssetImporterAssetImport), "OnContinue")]
    public static class ImportContinuePatch
    {
        public sealed class ImportState
        {
            public PrefabInfo PreviousPrefab;
            public Shader Shader;
        }

        public static void Prefix(ref ImportState __state)
        {
            PrefabInfo editPrefab = ToolsModifierControl.toolController?.m_editPrefabInfo;
            if (editPrefab == null || !ShaderRegistry.TryGet(editPrefab, out Shader editShader))
            {
                return;
            }

            __state = new ImportState
            {
                PreviousPrefab = editPrefab,
                Shader = editShader
            };
        }

        public static void Postfix(ImportState __state)
        {
            if (__state?.Shader == null)
            {
                return;
            }

            PrefabInfo editPrefab = ToolsModifierControl.toolController?.m_editPrefabInfo;
            if (editPrefab == null
                || ReferenceEquals(editPrefab, __state.PreviousPrefab)
                || (!(editPrefab is BuildingInfo) && !(editPrefab is PropInfo)))
            {
                return;
            }

            ShaderRegistry.Tag(editPrefab, __state.Shader);
            foreach (Renderer renderer in editPrefab.GetComponentsInChildren<Renderer>(true))
            {
                Material[] materials = renderer.sharedMaterials;
                for (int i = 0; i < materials.Length; i++)
                {
                    Material material = materials[i];
                    if (material == null) continue;

                    MaterialTools.ApplyMain(material, __state.Shader);
                }
            }
            MaterialTools.SyncMaterials(editPrefab);
            MaterialTools.PrepareLods(editPrefab);
        }
    }

    [HarmonyPatch(typeof(BuildingInfo), nameof(BuildingInfo.InitializePrefab))]
    public static class BuildingInitPatch
    {
        public static void Postfix(BuildingInfo __instance)
        {
            bool applied = false;

            if (ShaderRegistry.TakePending(__instance, out Dictionary<string, Shader> pending))
            {
                applied = MaterialTools.ApplyTargets(__instance, pending);
            }
            else if (ShaderRegistry.TryGet(__instance, out Shader shader))
            {
                MaterialTools.ApplyPair(__instance.m_material, __instance.m_lodMaterial, shader);
                MaterialTools.PrepareLod(__instance.m_lodMaterialCombined);
                applied = true;
                MaterialTools.ApplySubShaders(__instance.m_subMeshes);
            }

            if (!applied)
            {
                return;
            }

            MaterialTools.SyncMaterials(__instance);
        }
    }

    [HarmonyPatch(typeof(PropInfo), nameof(PropInfo.InitializePrefab))]
    public static class PropInitPatch
    {
        public static void Postfix(PropInfo __instance)
        {
            if (!ShaderRegistry.TryGet(__instance, out Shader shader)) return;

            MaterialTools.ApplyPair(__instance.m_material, __instance.m_lodMaterial, shader);
            MaterialTools.PrepareLod(__instance.m_lodMaterialCombined);
        }
    }

    [HarmonyPatch(typeof(BuildingInfoSub), nameof(BuildingInfoSub.InitializePrefab))]
    public static class SubBuildingInitPatch
    {
        public static void Postfix(BuildingInfoSub __instance)
        {
            if (!ShaderRegistry.TryGet(__instance, out Shader shader)) return;

            MaterialTools.ApplyPair(__instance.m_material, __instance.m_lodMaterial, shader);
            MaterialTools.PrepareLod(__instance.m_lodMaterialCombined);
            MaterialTools.ApplySubShaders(__instance.m_subMeshes);
        }
    }
}
