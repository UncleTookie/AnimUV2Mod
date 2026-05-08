using HarmonyLib;
using UnityEngine;
using ColossalFramework.Importers;
using ColossalFramework.Packaging;
using System;

namespace AnimUV2
{
    public static class MaterialSerialization
    {
        private static readonly string[] BaseTex =
        {
            ShaderProperties.MainTex,
            ShaderProperties.Xys,
            ShaderProperties.Aci
        };

        private static readonly string[] BaseColors =
        {
            ShaderProperties.Color,
            ShaderProperties.Color0,
            ShaderProperties.Color1,
            ShaderProperties.Color2,
            ShaderProperties.Color3
        };

        private static bool IsAnimShader(string shaderName)
        {
            return string.Equals(shaderName, ShaderRegistry.DefaultShader, StringComparison.Ordinal)
                || string.Equals(shaderName, ShaderRegistry.AltShader, StringComparison.Ordinal);
        }

        [HarmonyPatch(typeof(PackageSerializer), "Serialize", typeof(Package), typeof(Material), typeof(PackageWriter))]
        public static class SavePatch
        {
            private static readonly string[] AnimColors = { ShaderProperties.Spec };
            private static readonly string[] AnimVectors = { ShaderProperties.UvAnim };
            private static readonly string[] AnimFloats =
            {
                ShaderProperties.Cols, ShaderProperties.Rows, ShaderProperties.Frames, ShaderProperties.Frame,
                ShaderProperties.Start0, ShaderProperties.End0, ShaderProperties.Start1, ShaderProperties.End1,
                ShaderProperties.Start2, ShaderProperties.End2, ShaderProperties.Start3, ShaderProperties.End3,
                ShaderProperties.Speed
            };

            public static bool Prefix(Package package, Material material, PackageWriter writer)
            {
                string shaderName = material?.shader?.name;
                if (!IsAnimShader(shaderName))
                {
                    return true;
                }

                writer.Write(material.shader.name);
                writer.Write(CountProps(material));

                WriteColors(material, writer, BaseColors);
                WriteTextures(package, material, writer, BaseTex);

                WriteColors(material, writer, AnimColors);
                WriteVectors(material, writer, AnimVectors);
                WriteFloats(material, writer, AnimFloats);

                return false;
            }

            private static int CountProps(Material material)
            {
                int count = 0;
                count += Count(material, BaseColors);
                count += CountTextures(material, BaseTex);
                count += Count(material, AnimColors);
                count += Count(material, AnimVectors);
                count += Count(material, AnimFloats);
                return count;
            }

            private static int Count(Material material, string[] props)
            {
                int count = 0;
                foreach (string prop in props)
                {
                    if (material.HasProperty(prop)) count++;
                }
                return count;
            }

            private static int CountTextures(Material material, string[] props)
            {
                int count = 0;
                foreach (string prop in props)
                {
                    if (!material.HasProperty(prop)) continue;
                    if (material.GetTexture(prop) == null) continue;
                    count++;
                }
                return count;
            }

            private static void WriteColors(Material material, PackageWriter writer, string[] props)
            {
                foreach (string prop in props)
                {
                    if (!material.HasProperty(prop)) continue;
                    writer.Write(0);
                    writer.Write(prop);
                    writer.Write(material.GetColor(prop));
                }
            }

            private static void WriteVectors(Material material, PackageWriter writer, string[] props)
            {
                foreach (string prop in props)
                {
                    if (!material.HasProperty(prop)) continue;
                    writer.Write(1);
                    writer.Write(prop);
                    writer.Write(material.GetVector(prop));
                }
            }

            private static void WriteFloats(Material material, PackageWriter writer, string[] props)
            {
                foreach (string prop in props)
                {
                    if (!material.HasProperty(prop)) continue;
                    writer.Write(2);
                    writer.Write(prop);
                    writer.Write(material.GetFloat(prop));
                }
            }

            private static void WriteTextures(Package package, Material material, PackageWriter writer, string[] props)
            {
                foreach (string prop in props)
                {
                    if (!material.HasProperty(prop)) continue;

                    Texture texture = material.GetTexture(prop);
                    if (texture == null) continue;

                    writer.Write(3);
                    writer.Write(prop);
                    writer.Write(false);

                    bool forceLinear = string.Equals(prop, ShaderProperties.Xys, StringComparison.Ordinal)
                        || string.Equals(prop, ShaderProperties.Aci, StringComparison.Ordinal);
                    writer.Write(package.AddAsset(texture.name, texture, uniqueName: true, Image.BufferFileFormat.DDS, compress: true, forceLinear));
                }
            }
        }

        [HarmonyPatch(typeof(PackageDeserializer), "DeserializeMaterial")]
        public static class LoadPatch
        {
            public static bool Prefix(Package package, PackageReader reader, ref UnityEngine.Object __result)
            {
                string name = reader.ReadString();
                string shaderName = reader.ReadString();

                Shader shader = ShaderLoader.ResolveShader(shaderName);
                if (shader == null)
                {
                    Debug.LogWarning($"[AnimUV2] Could not find shader '{shaderName}' for material '{name}'. " +
                                     "The material may render incorrectly.");
                    shader = Shader.Find(shaderName)
                          ?? Shader.Find("Custom/Buildings/Building/Default")
                          ?? Shader.Find("Diffuse");
                }

                Material material = new Material(shader);
                material.name = name;

                int propertyCount = reader.ReadInt32();
                for (int i = 0; i < propertyCount; i++)
                {
                    switch (reader.ReadInt32())
                    {
                        case 0:
                            material.SetColor(reader.ReadString(), reader.ReadColor());
                            break;
                        case 1:
                            material.SetVector(reader.ReadString(), reader.ReadVector4());
                            break;
                        case 2:
                            material.SetFloat(reader.ReadString(), reader.ReadSingle());
                            break;
                        case 3:
                            {
                                string prop = reader.ReadString();
                                if (!reader.ReadBoolean())
                                {
                                    MaterialTools.SetTextureSafe(
                                        material, prop,
                                        reader.ReadAsset(package).Instantiate<Texture>());
                                }
                                else
                                {
                                    MaterialTools.SetTextureSafe(
                                        material, prop, null);
                                }
                                break;
                            }
                    }
                }

                __result = material;
                return false;
            }
        }
    }
}
