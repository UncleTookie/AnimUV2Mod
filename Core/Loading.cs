using System;
using System.IO;
using System.Reflection;
using ColossalFramework;
using ColossalFramework.Plugins;
using ICities;
using UnityEngine;

namespace AnimUV2
{
    public class Loading : LoadingExtensionBase
    {
        public override void OnCreated(ILoading loading)
        {
            AnimTiming.Reset();
            AssetEditorUi.Destroy();
            ShaderLoader.LoadBundle();
        }

        public override void OnLevelLoaded(LoadMode mode)
        {
            AssetEditorUi.OnLevelLoaded(mode);
        }

        public override void OnLevelUnloading()
        {
            AssetEditorUi.Destroy();
            AnimTiming.Reset();
            ShaderRegistry.Clear();
        }

        public override void OnReleased()
        {
            AssetEditorUi.Destroy();
            AnimTiming.Reset();
            ShaderLoader.Release();
        }
    }

    public static class ShaderLoader
    {
        private const string BundleFileName = "animuv2shaders";

        private static AssetBundle _bundle;
        private static Shader _cachedShader;
        private static Shader _cachedTransparentShader;

        public static Shader ResolveShader(string shaderName)
        {
            if (string.IsNullOrEmpty(shaderName))
            {
                return null;
            }

            if (_bundle == null)
            {
                LoadBundle();
            }

            if (string.Equals(shaderName, ShaderRegistry.DefaultShader, StringComparison.Ordinal))
            {
                return _cachedShader;
            }

            if (string.Equals(shaderName, ShaderRegistry.AltShader, StringComparison.Ordinal))
            {
                return _cachedTransparentShader;
            }

            return Shader.Find(shaderName);
        }

        internal static void LoadBundle()
        {
            if (_bundle != null)
            {
                return;
            }

            PluginManager.PluginInfo plugin = PluginManager.instance.FindPluginInfo(Assembly.GetExecutingAssembly());
            string modDir = plugin?.modPath;
            if (string.IsNullOrEmpty(modDir))
            {
                Debug.LogError("[AnimUV2] Mod path not found.");
                return;
            }

            string bundlePath = Path.Combine(modDir, BundleFileName);

            if (!File.Exists(bundlePath))
            {
                Debug.LogError($"[AnimUV2] Missing shader bundle: {bundlePath}");
                return;
            }

            _bundle = AssetBundle.LoadFromFile(bundlePath);
            if (_bundle == null)
            {
                Debug.LogError($"[AnimUV2] Shader bundle failed to load: {bundlePath}");
                return;
            }

            _cachedShader = _bundle.LoadAsset<Shader>("AnimUVGrid2")
                         ?? _bundle.LoadAsset<Shader>(ShaderRegistry.DefaultShader)
                         ?? Shader.Find(ShaderRegistry.DefaultShader);

            _cachedTransparentShader = _bundle.LoadAsset<Shader>("AnimUVGrid2_Transparent")
                                    ?? _bundle.LoadAsset<Shader>(ShaderRegistry.AltShader)
                                    ?? Shader.Find(ShaderRegistry.AltShader);
        }

        internal static void Release()
        {
            ShaderRegistry.Clear();

            if (_bundle != null)
            {
                _bundle.Unload(false);
                _bundle = null;
            }

            _cachedShader = null;
            _cachedTransparentShader = null;
        }
    }

    public static class AnimTiming
    {
        public const string TimeProp = "_AnimUV2Time";

        private static readonly int TimeId = Shader.PropertyToID(TimeProp);
        private static float _simTime;

        public static void Reset()
        {
            _simTime = 0f;
            Shader.SetGlobalFloat(TimeId, _simTime);
        }

        public static void SetFromSimulation(float simulationTime)
        {
            _simTime = simulationTime;
            Shader.SetGlobalFloat(TimeId, _simTime);
        }
    }

    public sealed class AnimThreading : ThreadingExtensionBase
    {
        public override void OnCreated(IThreading threading)
        {
            base.OnCreated(threading);
            AnimTiming.Reset();
        }

        public override void OnReleased()
        {
            AnimTiming.Reset();
        }

        public override void OnUpdate(float realTimeDelta, float simulationTimeDelta)
        {
            if (!Singleton<SimulationManager>.exists)
            {
                AnimTiming.Reset();
                return;
            }

            AnimTiming.SetFromSimulation(Singleton<SimulationManager>.instance.m_simulationTimer);
        }
    }
}
