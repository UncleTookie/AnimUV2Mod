using System;
using System.Collections.Generic;
using System.Text;
using ICities;
using UnityEngine;

namespace AnimUV2
{
    public class ShaderAssetData : IAssetDataExtension
    {
        private const string Key = "AnimUV2_ShaderName";
        private const string Root = "root";

        private sealed class Payload
        {
            public Dictionary<string, string> TargetShaders;
        }

        public void OnCreated(IAssetData assetData) { }
        public void OnReleased() { }

        public void OnAssetSaved(string name, object asset, out Dictionary<string, byte[]> userData)
        {
            userData = new Dictionary<string, byte[]>();

            PrefabInfo info = asset as PrefabInfo;
            if (info == null) return;
            if (!(info is BuildingInfo) && !(info is PropInfo)) return;

            if (info is PropInfo)
            {
                Renderer renderer = info.GetComponent<Renderer>()
                    ?? info.GetComponentInChildren<Renderer>();

                Material propMat = renderer != null ? renderer.sharedMaterial : null;
                string propShader = AnimShaderName(propMat);
                if (propShader == null) return;

                userData[Key] = Encode(new Dictionary<string, string>
                {
                    { Root, propShader }
                });
                return;
            }

            BuildingInfo building = (BuildingInfo)info;

            Dictionary<string, string> targetShaders = new Dictionary<string, string>();
            Renderer mainRenderer = building.GetComponent<Renderer>();

            Material rootMat = building.m_material
                ?? (mainRenderer != null ? mainRenderer.sharedMaterial : null);
            string rootShader = AnimShaderName(rootMat);

            if (rootShader != null)
                targetShaders[Root] = rootShader;

            CollectTargets(building.m_subMeshes, string.Empty, targetShaders);

            if (targetShaders.Count == 0) return;

            userData[Key] = Encode(targetShaders);
        }

        public void OnAssetLoaded(string name, object asset, Dictionary<string, byte[]> userData)
        {
            PrefabInfo info = asset as PrefabInfo;
            if (info == null) return;
            if (userData == null || !userData.TryGetValue(Key, out byte[] bytes)) return;
            if (!(info is BuildingInfo) && !(info is PropInfo)) return;

            Payload payload = Decode(bytes);

            if (info is PropInfo pi)
            {
                if (!payload.TargetShaders.TryGetValue(Root, out string propShaderName)) return;

                Shader shader = ShaderLoader.ResolveShader(propShaderName);
                if (shader == null)
                {
                    Debug.LogWarning($"[AnimUV2] Shader '{propShaderName}' not found when loading '{name}'. " +
                                     "Is the AssetBundle loaded?");
                    return;
                }

                ShaderRegistry.Tag(pi, shader);
                MaterialTools.ApplyPair(pi.m_material, pi.m_lodMaterial, shader);
                MaterialTools.PrepareLod(pi.m_lodMaterialCombined);
                return;
            }

            BuildingInfo bi = (BuildingInfo)info;

            if (payload.TargetShaders.Count > 0)
            {
                Dictionary<string, Shader> targetShaders = ResolveTargets(payload.TargetShaders, name);
                if (targetShaders.Count == 0) return;

                if (!bi.m_prefabInitialized)
                {
                    ShaderRegistry.DeferTargets(bi, targetShaders);
                    return;
                }

                if (!MaterialTools.ApplyTargets(bi, targetShaders))
                {
                    Debug.LogWarning($"[AnimUV2] Building '{name}': no targets could be applied.");
                    return;
                }

                MaterialTools.SyncMaterials(bi);
                return;
            }

            Debug.LogWarning($"[AnimUV2] Building '{name}' has no per-target shader data. Skipping.");
        }

        private static string AnimShaderName(Material material)
        {
            if (material == null || material.shader == null) return null;
            string sn = material.shader.name;
            if (string.Equals(sn, ShaderRegistry.DefaultShader, StringComparison.Ordinal)) return sn;
            if (string.Equals(sn, ShaderRegistry.AltShader,     StringComparison.Ordinal)) return sn;
            return null;
        }

        private static void CollectTargets(BuildingInfo.MeshInfo[] subMeshes,
            string prefix, Dictionary<string, string> targetShaders)
        {
            if (subMeshes == null) return;

            for (int i = 0; i < subMeshes.Length; i++)
            {
                BuildingInfoBase subInfo = subMeshes[i]?.m_subInfo;
                if (subInfo == null) continue;

                string path = string.IsNullOrEmpty(prefix) ? i.ToString() : prefix + "/" + i;

                Renderer renderer = subInfo.GetComponent<Renderer>()
                    ?? subInfo.GetComponentInChildren<Renderer>();

                Material mat = subInfo.m_material
                    ?? (renderer != null ? renderer.sharedMaterial : null);
                string shaderName = AnimShaderName(mat);

                if (shaderName != null)
                    targetShaders[path] = shaderName;

                BuildingInfoSub nestedSub = subInfo as BuildingInfoSub;
                if (nestedSub?.m_subMeshes != null)
                    CollectTargets(nestedSub.m_subMeshes, path, targetShaders);
            }
        }

        private static Dictionary<string, Shader> ResolveTargets(Dictionary<string, string> saved, string assetName)
        {
            Dictionary<string, Shader> result = new Dictionary<string, Shader>();
            foreach (KeyValuePair<string, string> item in saved)
            {
                Shader shader = ShaderLoader.ResolveShader(item.Value);
                if (shader == null)
                {
                    Debug.LogWarning($"[AnimUV2] Shader '{item.Value}' not found when loading '{assetName}'.");
                    continue;
                }

                result[item.Key] = shader;
            }

            return result;
        }

        private static byte[] Encode(Dictionary<string, string> targetShaders)
        {
            StringBuilder payload = new StringBuilder();
            payload.Append("targets");

            foreach (KeyValuePair<string, string> item in targetShaders)
            {
                payload.Append('\n');
                payload.Append(item.Key);
                payload.Append('=');
                payload.Append(item.Value);
            }

            return Encoding.UTF8.GetBytes(payload.ToString());
        }

        private static Payload Decode(byte[] bytes)
        {
            Payload result = new Payload
            {
                TargetShaders = new Dictionary<string, string>()
            };

            if (bytes == null || bytes.Length == 0) return result;

            string payload = Encoding.UTF8.GetString(bytes);
            int nl = payload.IndexOf('\n');
            if (nl < 0) return result;
            if (!string.Equals(payload.Substring(0, nl), "targets", StringComparison.Ordinal)) return result;
            if (nl >= payload.Length - 1) return result;

            string encoded = payload.Substring(nl + 1);
            string[] lines = encoded.Split(
                new[] { '\n' }, StringSplitOptions.RemoveEmptyEntries);
            foreach (string line in lines)
            {
                int eq = line.IndexOf('=');
                if (eq <= 0 || eq >= line.Length - 1) continue;
                result.TargetShaders[line.Substring(0, eq)] = line.Substring(eq + 1);
            }

            return result;
        }
    }
}
