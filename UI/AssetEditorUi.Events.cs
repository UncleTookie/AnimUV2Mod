using ColossalFramework.UI;
using UnityEngine;

namespace AnimUV2
{
    public static partial class AssetEditorUi
    {
        private static void OnIconClicked(UIComponent component, UIMouseEventParameter e)
        {
            if (_modal == null) return;

            bool show = !_modal.isVisible;
            _modal.isVisible = show;

            if (show && _iconButton != null)
            {
                Vector3 abs  = _iconButton.absolutePosition;
                UIView  view = _iconButton.GetUIView();
                float mx = abs.x + _modal.width * 0.5f;
                float my = abs.y - _modal.height - 6f - _modal.height * 0.5f;
                if (view != null)
                {
                    mx = Mathf.Clamp(mx, 0f, view.fixedWidth  - _modal.width);
                    my = Mathf.Clamp(my, 0f, view.fixedHeight - _modal.height);
                }
                _modal.absolutePosition = new Vector3(mx, my);
            }

            RefreshIcon();
        }

        internal static void RefreshIcon()
        {
            if (_iconButton == null) return;
            bool open = _modal != null && _modal.isVisible;
            _iconButton.normalFgSprite   = open ? "animuv_focused" : "animuv_normal";
            _iconButton.hoveredFgSprite  = "animuv_hovered";
            _iconButton.pressedFgSprite  = "animuv_pressed";
            _iconButton.focusedFgSprite  = "animuv_focused";
            _iconButton.disabledFgSprite = "animuv_disabled";
        }

        private static void OnCloseClicked(UIComponent component, UIMouseEventParameter e)
        {
            if (_modal != null) _modal.isVisible = false;
            RefreshIcon();
        }

        private static void OnModalDragStart(UIComponent component, UIMouseEventParameter e)
        {
            if (e.used) return;
            _modalDragging = true;
        }

        private static void OnModalDragMove(UIComponent component, UIMouseEventParameter e)
        {
            if (!_modalDragging || _modal == null) return;
            Vector3 pos = _modal.relativePosition;
            pos.x += e.moveDelta.x;
            pos.y -= e.moveDelta.y;
            UIView view = _modal.GetUIView();
            if (view != null)
            {
                pos.x = Mathf.Clamp(pos.x, 0f, Mathf.Max(0f, view.fixedWidth  - _modal.width));
                pos.y = Mathf.Clamp(pos.y, 0f, Mathf.Max(0f, view.fixedHeight - _modal.height));
            }
            _modal.relativePosition = pos;
        }

        private static void OnModalDragStop(UIComponent component, UIMouseEventParameter e) =>
            _modalDragging = false;

        private static void OnTabChanged(UIComponent component, int index)
        {
            bool transparent;
            switch (index)
            {
                case 1:
                    transparent = _buildingRefs.Shader.Transparent.isChecked;
                    break;
                case 2:
                    transparent = _submeshRefs.Shader.Transparent.isChecked;
                    break;
                default:
                    transparent = _propRefs.Shader.Transparent.isChecked;
                    break;
            }

            ShowPage(index, transparent);
        }

        private static void OnShaderPicked(UIComponent component, bool isChecked)
        {
            if (_settingMode || !isChecked) return;

            int pageIndex;
            bool useTransparent;
            if (!PickShader(component, out pageIndex, out useTransparent)) return;

            ShowPage(pageIndex, useTransparent);
        }

        private static bool PickShader(UIComponent component, out int pageIndex, out bool useTransparent)
        {
            if (PickShader(component, _propRefs, 0, out pageIndex, out useTransparent)) return true;
            if (PickShader(component, _buildingRefs, 1, out pageIndex, out useTransparent)) return true;
            return PickShader(component, _submeshRefs, 2, out pageIndex, out useTransparent);
        }

        private static bool PickShader(UIComponent component, PageRefs refs, int candidatePageIndex,
            out int pageIndex, out bool useTransparent)
        {
            pageIndex = candidatePageIndex;
            useTransparent = false;

            if (component == refs.Shader.Default) return true;
            if (component == refs.Shader.Transparent)
            {
                useTransparent = true;
                return true;
            }

            return false;
        }

        private static void OnApplyClicked(UIComponent component, UIMouseEventParameter e)
        {
            AnimUvSettings settings;
            if (!ReadSettings(out settings))
            {
                return;
            }

            Shader shader = ShaderLoader.ResolveShader(
                settings.UseTransparent ? ShaderRegistry.AltShader : ShaderRegistry.DefaultShader);

            AssetEditorApply.Apply(shader, settings);
        }

        private static bool ReadSettings(out AnimUvSettings settings)
        {
            settings = new AnimUvSettings();
            settings.UseTransparent = _useTransparent;

            if (_selectedPageIndex == 2)
            {
                settings.Target = AssetEditorTarget.Submesh;
                return ReadSubmesh(_submeshRefs, settings);
            }

            if (_selectedPageIndex == 1)
            {
                settings.Target = AssetEditorTarget.Building;
                return ReadSheet(_buildingRefs, settings);
            }

            settings.Target = AssetEditorTarget.Prop;
            return ReadSheet(_propRefs, settings);
        }

        private static bool ReadSheet(PageRefs refs, AnimUvSettings settings)
        {
            settings.Columns = IntField(refs.Fields.Columns, 1);
            settings.Rows = IntField(refs.Fields.Rows, 1);
            settings.FrameCount = IntField(refs.Fields.Frames, 1);
            settings.AnimSpeed = FloatField(refs.Fields.Speed, 0f);
            settings.AnimationId = IntField(refs.Fields.AnimationId, 0);
            settings.FrameStart = IntField(refs.Fields.FrameStart, 0);
            settings.FrameEnd = IntField(refs.Fields.FrameEnd, settings.FrameCount - 1);

            if (settings.AnimationId < -1 || settings.AnimationId > 3)
            {
                return false;
            }

            Clamp(settings);
            ClampFrames(settings.FrameCount, ref settings.FrameStart, ref settings.FrameEnd);
            return true;
        }

        private static bool ReadSubmesh(PageRefs refs, AnimUvSettings settings)
        {
            settings.Columns = IntField(refs.Fields.Columns, 1);
            settings.Rows = IntField(refs.Fields.Rows, 1);
            settings.FrameCount = IntField(refs.Fields.Frames, 1);
            settings.AnimSpeed = FloatField(refs.Fields.Speed, 0f);
            settings.SubmeshIndex = 0;

            string submeshText = (refs.Fields.Submesh.text ?? string.Empty).Trim();
            if (!int.TryParse(submeshText, out settings.SubmeshIndex))
            {
                return false;
            }

            if (settings.SubmeshIndex < -1)
            {
                return false;
            }

            Clamp(settings);
            return true;
        }

        private static int IntField(UITextField field, int fallback)
        {
            int value;
            return int.TryParse(field.text, out value) ? value : fallback;
        }

        private static float FloatField(UITextField field, float fallback)
        {
            float value;
            return float.TryParse(field.text, out value) ? value : fallback;
        }

        private static void Clamp(AnimUvSettings settings)
        {
            settings.Columns = Mathf.Max(1, settings.Columns);
            settings.Rows = Mathf.Max(1, settings.Rows);
            settings.FrameCount = Mathf.Max(1, settings.FrameCount);
            settings.AnimSpeed = Mathf.Max(0f, settings.AnimSpeed);
        }

        private static void ClampFrames(int frameCount, ref int frameStart, ref int frameEnd)
        {
            int maxFrame = Mathf.Max(0, frameCount - 1);
            frameStart = Mathf.Clamp(frameStart, 0, maxFrame);
            frameEnd   = Mathf.Clamp(frameEnd,   0, maxFrame);

            if (frameEnd < frameStart)
            {
                frameStart = 0;
                frameEnd = maxFrame;
            }
        }

        private static void ShowPage(int pageIndex, bool useTransparent)
        {
            _selectedPageIndex = pageIndex;
            _useTransparent     = useTransparent;

            _settingMode = true;
            try
            {
                _tabStrip.selectedIndex = pageIndex;

                _propRefs.Page.isVisible = pageIndex == 0;
                _buildingRefs.Page.isVisible = pageIndex == 1;
                _submeshRefs.Page.isVisible = pageIndex == 2;

                CheckShaders(_propRefs, pageIndex == 0, useTransparent);
                CheckShaders(_buildingRefs, pageIndex == 1, useTransparent);
                CheckShaders(_submeshRefs, pageIndex == 2, useTransparent);
            }
            finally
            {
                _settingMode = false;
            }

            TintShaders(_propRefs, pageIndex == 0, useTransparent);
            TintShaders(_buildingRefs, pageIndex == 1, useTransparent);
            TintShaders(_submeshRefs, pageIndex == 2, useTransparent);

            RefreshIcon();
        }

        private static void CheckShaders(PageRefs refs, bool selectedPage, bool useTransparent)
        {
            refs.Shader.Default.isChecked = selectedPage && !useTransparent;
            refs.Shader.Transparent.isChecked = selectedPage && useTransparent;
        }

        private static void TintShaders(PageRefs refs, bool selectedPage, bool useTransparent)
        {
            Color32 muted = new Color32(125, 184, 255, 150);
            refs.Shader.Default.label.textColor = selectedPage && !useTransparent ? LabelColor : muted;
            refs.Shader.Transparent.label.textColor = selectedPage && useTransparent ? LabelColor : muted;
        }
    }
}
