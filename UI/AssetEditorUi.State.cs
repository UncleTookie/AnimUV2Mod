using ColossalFramework.UI;
using ICities;
using UnityEngine;

namespace AnimUV2
{
    public static partial class AssetEditorUi
    {
        private const string ModalName  = "AnimUV2Modal";
        private const float  ModalWidth = 360f;
        private const float  HeaderH    = 30f;
        private static readonly Color32 ModalColor  = new Color32( 66,  74,  74, 255);
        private static readonly Color32 HeaderColor = new Color32( 95, 107, 110, 255);
        private static readonly Color32 LabelColor  = new Color32(125, 184, 255, 255);

        private static readonly Color32 FieldNormal  = new Color32(210, 210, 210, 255);
        private static readonly Color32 TabNormal  = new Color32( 85,  95,  95, 255);
        private static readonly Color32 TabHovered = new Color32(100, 112, 112, 255);
        private static readonly Color32 TabFocused = new Color32(120, 135, 135, 255);

        private static UIButton       _iconButton;
        private static UIPanel        _modal;
        private static UIPanel        _modalHeader;
        private static UIButton       _closeButton;
        private static UITextureAtlas _toolbarAtlas;
        private static bool           _modalDragging;

        private static UITabstrip _tabStrip;

        private static PageRefs _propRefs;
        private static PageRefs _buildingRefs;
        private static PageRefs _submeshRefs;

        private static int _selectedPageIndex;
        private static bool _useTransparent;

        private static bool _settingMode;

        private static UITextureAtlas _toggleAtlas;

        public static void OnLevelLoaded(LoadMode mode)
        {
            if (mode == LoadMode.NewAsset || mode == LoadMode.LoadAsset)
            {
                Create();
                return;
            }
            Destroy();
        }

        public static void Destroy()
        {
            if (_iconButton != null)
            {
                _iconButton.eventClicked -= OnIconClicked;
                if (_iconButton.parent != null)
                    _iconButton.parent.RemoveUIComponent(_iconButton);
                UnityEngine.Object.DestroyImmediate(_iconButton.gameObject);
                _iconButton = null;
            }

            if (_modalHeader != null)
            {
                _modalHeader.eventMouseDown -= OnModalDragStart;
                _modalHeader.eventMouseMove -= OnModalDragMove;
                _modalHeader.eventMouseUp   -= OnModalDragStop;
            }

            if (_closeButton != null)
            {
                _closeButton.eventClicked -= OnCloseClicked;
                _closeButton = null;
            }

            if (_tabStrip != null)
            {
                _tabStrip.eventSelectedIndexChanged -= OnTabChanged;
                _tabStrip = null;
            }

            UnhookPage(_propRefs);
            UnhookPage(_buildingRefs);
            UnhookPage(_submeshRefs);

            DestroyModal();

            _modalHeader  = null;
            _propRefs     = null;
            _buildingRefs = null;
            _submeshRefs = null;
            _modalDragging = false;
        }

        private static void UnhookPage(PageRefs refs)
        {
            if (refs == null) return;

            refs.Shader.Default.eventCheckChanged -= OnShaderPicked;
            refs.Shader.Transparent.eventCheckChanged -= OnShaderPicked;
            refs.ApplyButton.eventClicked -= OnApplyClicked;
        }

        private static void DestroyModal()
        {
            if (_modal == null) return;

            if (_modal.parent != null)
                _modal.parent.RemoveUIComponent(_modal);

            UnityEngine.Object.DestroyImmediate(_modal.gameObject);
            _modal = null;
        }
    }

    internal enum AssetEditorTarget
    {
        Prop,
        Building,
        Submesh
    }

    internal sealed class AnimUvSettings
    {
        public AssetEditorTarget Target;
        public bool UseTransparent;
        public int Columns;
        public int Rows;
        public int FrameCount;
        public float AnimSpeed;
        public int AnimationId;
        public int FrameStart;
        public int FrameEnd;
        public int SubmeshIndex;
    }

    internal sealed class PageRefs
    {
        public UIPanel Page;
        public ShaderRefs Shader = new ShaderRefs();
        public FieldRefs Fields = new FieldRefs();
        public UIButton ApplyButton;
    }

    internal sealed class ShaderRefs
    {
        public UICheckBox Default;
        public UICheckBox Transparent;
    }

    internal sealed class FieldRefs
    {
        public UITextField Columns;
        public UITextField Rows;
        public UITextField Speed;
        public UITextField Frames;
        public UITextField AnimationId;
        public UITextField FrameStart;
        public UITextField FrameEnd;
        public UITextField Submesh;
    }
}
