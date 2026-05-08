using ColossalFramework.UI;
using UnityEngine;

namespace AnimUV2
{
    public static partial class AssetEditorUi
    {
        private static UITextureAtlas LoadToggleAtlas()
        {
            if (_toggleAtlas != null) return _toggleAtlas;

            var assembly = System.Reflection.Assembly.GetExecutingAssembly();
            Texture2D tex;

            using (var stream = assembly.GetManifestResourceStream("AnimUV2.animuv_toggle_atlas.png"))
            {
                byte[] bytes = new byte[stream.Length];
                stream.Read(bytes, 0, bytes.Length);
                tex = new Texture2D(2, 2, TextureFormat.ARGB32, false);
                tex.LoadImage(bytes);
                tex.Apply(false, false);
            }

            UITextureAtlas atlas = ScriptableObject.CreateInstance<UITextureAtlas>();
            atlas.name = "AnimUV2ToggleAtlas";
            atlas.material = new Material(Shader.Find("UI/Default UI Shader"))
            {
                mainTexture = tex
            };

            atlas.AddSprite(new UITextureAtlas.SpriteInfo
            {
                name = "animuv_radio_unchecked",
                region = new Rect(0f, 0f, 0.5f, 1f),
                texture = tex
            });

            atlas.AddSprite(new UITextureAtlas.SpriteInfo
            {
                name = "animuv_radio_checked",
                region = new Rect(0.5f, 0f, 0.5f, 1f),
                texture = tex
            });

            _toggleAtlas = atlas;
            return atlas;
        }

        private static UITextureAtlas LoadAtlas()
        {
            if (_toolbarAtlas != null) return _toolbarAtlas;

            UITextureAtlas existing = UIView.GetAView().FindUIComponent<UIButton>("AnimUV2ToolbarBtn")?.atlas;
            if (existing != null && existing.name == "AnimUV2Atlas")
            {
                _toolbarAtlas = existing;
                return existing;
            }

            var assembly = System.Reflection.Assembly.GetExecutingAssembly();
            Texture2D tex;

            using (var stream = assembly.GetManifestResourceStream("AnimUV2.animuv_atlas.png"))
            {
                byte[] bytes = new byte[stream.Length];
                stream.Read(bytes, 0, bytes.Length);
                tex = new Texture2D(2, 2, TextureFormat.ARGB32, false);
                tex.LoadImage(bytes);
                tex.Apply(false, false);
            }

            int sprW = tex.width / 5;
            string[] names = { "animuv_normal", "animuv_hovered", "animuv_focused", "animuv_pressed", "animuv_disabled" };

            UITextureAtlas atlas = ScriptableObject.CreateInstance<UITextureAtlas>();
            atlas.name = "AnimUV2Atlas";
            atlas.material = new Material(Shader.Find("UI/Default UI Shader"))
            {
                mainTexture = tex
            };

            for (int i = 0; i < names.Length; i++)
            {
                atlas.AddSprite(new UITextureAtlas.SpriteInfo
                {
                    name = names[i],
                    region = new Rect((float)(i * sprW) / tex.width, 0f, (float)sprW / tex.width, 1f),
                    texture = tex
                });
            }

            _toolbarAtlas = atlas;
            return atlas;
        }
    }
}
