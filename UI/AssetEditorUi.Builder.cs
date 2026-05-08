using ColossalFramework.UI;
using UnityEngine;

namespace AnimUV2
{
    public static partial class AssetEditorUi
    {
        private const float TabH    = 28f;
        private const float InnerPad = 14f;

        private static void Create()
        {
            if (_iconButton != null) return;

            UIView view = UIView.GetAView();
            if (view == null) return;

            CreateToolbarIcon(view);
            CreateModal(view);
            CreateTabs();
            CreatePages();

            float tallestPage = Mathf.Max(_propRefs.Page.height, Mathf.Max(_buildingRefs.Page.height, _submeshRefs.Page.height));
            _modal.height = HeaderH + TabH + tallestPage;

            _tabStrip.selectedIndex = 0;
            ShowPage(0, false);
        }

        private static void CreateToolbarIcon(UIView view)
        {
            UIComponent anchor = view.FindUIComponent<UIComponent>("BulldozerButton");
            if (anchor == null)
                anchor = view.FindUIComponent<UIComponent>("MarqueeBulldozer");

            UIComponent parent = anchor != null ? anchor.parent : null;
            if (parent == null)
            {
                parent = view.AddUIComponent(typeof(UIPanel)) as UIPanel;
                ((UIPanel)parent).backgroundSprite = string.Empty;
            }

            _iconButton        = parent.AddUIComponent<UIButton>();
            _iconButton.name   = "AnimUV2ToolbarBtn";
            _iconButton.width  = 49f;
            _iconButton.height = 49f;

            if (anchor != null)
                _iconButton.absolutePosition = new Vector3(
                    parent.absolutePosition.x, anchor.absolutePosition.y);

            _iconButton.normalBgSprite   = "OptionBase";
            _iconButton.hoveredBgSprite  = "OptionBaseHovered";
            _iconButton.pressedBgSprite  = "OptionBasePressed";
            _iconButton.focusedBgSprite  = "OptionBaseFocused";
            _iconButton.disabledBgSprite = "OptionBaseDisabled";

            _iconButton.atlas            = LoadAtlas();
            _iconButton.normalFgSprite   = "animuv_normal";
            _iconButton.hoveredFgSprite  = "animuv_hovered";
            _iconButton.pressedFgSprite  = "animuv_pressed";
            _iconButton.focusedFgSprite  = "animuv_focused";
            _iconButton.disabledFgSprite = "animuv_disabled";
            _iconButton.tooltip          = "AnimUV2 Menu Options";
            _iconButton.playAudioEvents  = true;

            _iconButton.eventMouseDown += (c, e) => e.Use();
            _iconButton.eventClicked   += OnIconClicked;
            _iconButton.eventLostFocus += (c, p) => RefreshIcon();
        }

        private static void CreateModal(UIView view)
        {
            _modal                    = view.AddUIComponent(typeof(UIPanel)) as UIPanel;
            _modal.name               = ModalName;
            _modal.width              = ModalWidth;
            _modal.zOrder             = int.MaxValue - 1;
            _modal.clipChildren       = true;
            _modal.backgroundSprite   = "GenericPanelWhite";
            _modal.color              = ModalColor;
            _modal.opacity            = 1f;
            _modal.isVisible          = false;
            _modal.relativePosition   = new Vector3(5f, view.fixedHeight - 460f);
            _modal.eventVisibilityChanged += (c, visible) => RefreshIcon();

            _modalHeader                    = _modal.AddUIComponent<UIPanel>();
            _modalHeader.name               = "AnimUV2ModalHeader";
            _modalHeader.width              = ModalWidth;
            _modalHeader.height             = HeaderH;
            _modalHeader.relativePosition   = Vector3.zero;
            _modalHeader.backgroundSprite   = "WhiteRect";
            _modalHeader.color              = HeaderColor;

            UILabel title           = _modalHeader.AddUIComponent<UILabel>();
            title.name              = "AnimUV2ModalTitle";
            title.text              = "AnimUV2";
            title.textScale         = 1.0f;
            title.autoSize          = false;
            title.width             = ModalWidth;
            title.height            = HeaderH;
            title.relativePosition  = Vector3.zero;
            title.textAlignment     = UIHorizontalAlignment.Center;
            title.verticalAlignment = UIVerticalAlignment.Middle;
            title.textColor         = new Color32(255, 255, 255, 255);

            _closeButton                  = _modalHeader.AddUIComponent<UIButton>();
            _closeButton.name             = "AnimUV2Close";
            _closeButton.width            = 32f;
            _closeButton.height           = 32f;
            _closeButton.relativePosition = new Vector3(ModalWidth - 32f - 2f, (HeaderH - 32f) * 0.5f);
            _closeButton.normalBgSprite   = "buttonclose";
            _closeButton.hoveredBgSprite  = "buttonclosehover";
            _closeButton.pressedBgSprite  = "buttonclosepressed";
            _closeButton.focusedBgSprite  = "buttonclose";
            _closeButton.playAudioEvents  = true;
            _closeButton.eventMouseDown  += (c, e) => e.Use();
            _closeButton.eventClicked    += OnCloseClicked;

            _modalHeader.eventMouseDown += OnModalDragStart;
            _modalHeader.eventMouseMove += OnModalDragMove;
            _modalHeader.eventMouseUp   += OnModalDragStop;
        }

        private static void CreateTabs()
        {
            _tabStrip                    = _modal.AddUIComponent<UITabstrip>();
            _tabStrip.name               = "AnimUV2TabStrip";
            _tabStrip.relativePosition   = new Vector3(0f, HeaderH);
            _tabStrip.width              = ModalWidth;
            _tabStrip.height             = TabH;
            _tabStrip.backgroundSprite   = string.Empty;
            _tabStrip.tabPages           = null;

            float tabW = ModalWidth / 3f;
            UIButton propTabBtn         = CreateTabButton("Props",      tabW);
            UIButton buildingMeshTabBtn = CreateTabButton("Buildings",  tabW);
            UIButton submeshTabBtn      = CreateTabButton("Submeshes",  tabW);
            _tabStrip.AddTab("Props",      propTabBtn.gameObject,         null);
            _tabStrip.AddTab("Bldg Mesh",  buildingMeshTabBtn.gameObject, null);
            _tabStrip.AddTab("Submeshes",  submeshTabBtn.gameObject,      null);
            _tabStrip.eventSelectedIndexChanged += OnTabChanged;
        }


        private static void CreatePages()
        {
            float pageTop = HeaderH + TabH;
            float pageW   = ModalWidth - InnerPad * 2f;

            Vector3 pagePosition = new Vector3(InnerPad, pageTop);

            _propRefs = new PageRefs { Page = AddPage("AnimUV2PropPage", pageW, pagePosition, true) };
            _buildingRefs = new PageRefs { Page = AddPage("AnimUV2BuildingPage", pageW, pagePosition, false) };
            _submeshRefs = new PageRefs { Page = AddPage("AnimUV2SubmeshPage", pageW, pagePosition, false) };

            float halfW = (pageW - InnerPad) * 0.5f;
            BuildPage(_propRefs, pageW, halfW, new PageDef(AssetEditorTarget.Prop, "Prop", "ApplyButton")
            {
                ColumnsField = "Columns",
                RowsField = "Rows",
                SpeedField = "AnimSpeed",
                FramesField = "Frames",
                AnimationIdField = "PropAnimId",
                FrameStartField = "FrameStart0",
                FrameEndField = "FrameEnd0",
                DefaultFrameEnd = "0"
            });

            BuildPage(_buildingRefs, pageW, halfW, new PageDef(AssetEditorTarget.Building, "Building", "BuildingApply")
            {
                ColumnsField = "BuildingColumns",
                RowsField = "BuildingRows",
                SpeedField = "BuildingSpeed",
                FramesField = "BuildingFrames",
                AnimationIdField = "BuildingAnimId",
                FrameStartField = "BuildingFrameStart",
                FrameEndField = "BuildingFrameEnd",
                DefaultFrameEnd = "0"
            });

            BuildPage(_submeshRefs, pageW, halfW, new PageDef(AssetEditorTarget.Submesh, "Submesh", "SubmeshApply")
            {
                ColumnsField = "SubmeshColumns",
                RowsField = "SubmeshRows",
                SpeedField = "SubmeshSpeed",
                FramesField = "SubmeshFrames",
                SubmeshField = "SubmeshId"
            });
        }

        private static UIPanel AddPage(string name, float width, Vector3 relativePosition, bool isVisible)
        {
            UIPanel page = _modal.AddUIComponent<UIPanel>();
            page.name = name;
            page.width = width;
            page.relativePosition = relativePosition;
            page.backgroundSprite = string.Empty;
            page.isVisible = isVisible;
            return page;
        }

        private static void BuildPage(PageRefs refs, float pageW, float halfW, PageDef spec)
        {
            float y = InnerPad;

            UILabel shaderLabel = refs.Page.AddUIComponent<UILabel>();
            shaderLabel.name = spec.ShaderLabel;
            shaderLabel.relativePosition = new Vector3(0f, y);
            shaderLabel.width = refs.Page.width;
            shaderLabel.height = 16f;
            shaderLabel.text = "Shader Variant";
            shaderLabel.textScale = 0.8f;
            shaderLabel.textColor = LabelColor;
            y += 20f;

            refs.Shader.Default = CreateRadio(
                refs.Page, spec.DefaultToggle, "Default", 0f, y, halfW);

            refs.Shader.Transparent = CreateRadio(
                refs.Page, spec.TransparentToggle, "Transparent", halfW + InnerPad, y, halfW);

            refs.Shader.Default.eventCheckChanged += OnShaderPicked;
            refs.Shader.Transparent.eventCheckChanged += OnShaderPicked;
            y += 26f + InnerPad;

            AddFieldRow(
                refs.Page,
                spec.ColumnsField, "Columns", "1",
                spec.RowsField, "Rows", "1",
                ref y,
                out refs.Fields.Columns,
                out refs.Fields.Rows);

            AddFieldRow(
                refs.Page,
                spec.SpeedField, "Anim Speed", "0",
                spec.FramesField, "Frames", "1",
                ref y,
                out refs.Fields.Speed,
                out refs.Fields.Frames);

            if (spec.Target == AssetEditorTarget.Submesh)
            {
                refs.Fields.Submesh = AddField(
                    refs.Page, spec.SubmeshField, "Submesh ID (-1 = all)", "0", ref y, allowNegative: true);
            }
            else
            {
                refs.Fields.AnimationId = AddField(
                    refs.Page, spec.AnimationIdField, "Select Animation ID", "0", ref y, allowNegative: true);

                AddFieldRow(
                    refs.Page,
                    spec.FrameStartField, "Start Frame", "0",
                    spec.FrameEndField, "End Frame", spec.DefaultFrameEnd,
                    ref y,
                    out refs.Fields.FrameStart,
                    out refs.Fields.FrameEnd);
            }

            y += InnerPad;
            refs.ApplyButton = refs.Page.AddUIComponent<UIButton>();
            refs.ApplyButton.name = spec.ApplyButton;
            refs.ApplyButton.relativePosition = new Vector3(0f, y);
            refs.ApplyButton.width = pageW;
            refs.ApplyButton.height = 30f;
            refs.ApplyButton.text = "Apply";
            refs.ApplyButton.textScale = 0.9f;
            refs.ApplyButton.normalBgSprite = "ButtonMenu";
            refs.ApplyButton.hoveredBgSprite = "ButtonMenuHovered";
            refs.ApplyButton.pressedBgSprite = "ButtonMenuPressed";
            refs.ApplyButton.focusedBgSprite = "ButtonMenuFocused";
            refs.ApplyButton.textColor = LabelColor;
            refs.ApplyButton.hoveredTextColor = LabelColor;
            refs.ApplyButton.pressedTextColor = LabelColor;
            refs.ApplyButton.focusedTextColor = LabelColor;
            refs.ApplyButton.eventClicked += OnApplyClicked;
            y += 30f + InnerPad;

            refs.Page.height = y;
        }

        private sealed class PageDef
        {
            public readonly AssetEditorTarget Target;
            public readonly string ApplyButton;

            public string ColumnsField;
            public string RowsField;
            public string SpeedField;
            public string FramesField;
            public string AnimationIdField;
            public string FrameStartField;
            public string FrameEndField;
            public string DefaultFrameEnd;
            public string SubmeshField;

            private readonly string _togglePrefix;

            public PageDef(AssetEditorTarget target, string togglePrefix, string applyButton)
            {
                Target = target;
                _togglePrefix = togglePrefix;
                ApplyButton = applyButton;
            }

            public string ShaderLabel => _togglePrefix + "ShaderLabel";
            public string DefaultToggle => _togglePrefix + "DefaultRadio";
            public string TransparentToggle => _togglePrefix + "TransparentRadio";
        }


        private static UIButton CreateTabButton(string text, float width)
        {

            UIView view = UIView.GetAView();
            UIButton btn = view.AddUIComponent(typeof(UIButton)) as UIButton;
            btn.name      = text;
            btn.text      = text;
            btn.textScale = 0.85f;
            btn.width     = width;
            btn.height    = TabH;
            btn.autoSize  = false;


            btn.atlas            = UIView.GetAView().defaultAtlas;
            btn.normalBgSprite   = "WhiteRect";
            btn.hoveredBgSprite  = "WhiteRect";
            btn.pressedBgSprite  = "WhiteRect";
            btn.focusedBgSprite  = "WhiteRect";
            btn.disabledBgSprite = "WhiteRect";

            btn.color         = TabNormal;
            btn.hoveredColor  = TabHovered;
            btn.pressedColor  = TabFocused;
            btn.focusedColor  = TabFocused;
            btn.disabledColor = TabNormal;

            btn.textColor         = new Color32(125, 184, 255, 150);
            btn.hoveredTextColor  = new Color32(180, 210, 255, 255);
            btn.pressedTextColor  = new Color32(255, 255, 255, 255);
            btn.focusedTextColor  = new Color32(255, 255, 255, 255);
            btn.disabledTextColor = new Color32(125, 184, 255,  80);

            return btn;
        }

        private static UICheckBox CreateRadio(
            UIPanel parent, string name, string labelText,
            float x, float y, float width)
        {
            const float rowH     = 24f;
            const float iconSize = 18f;

            UICheckBox cb         = parent.AddUIComponent<UICheckBox>();
            cb.name               = name;
            cb.relativePosition   = new Vector3(x, y);
            cb.width              = width;
            cb.height             = rowH;
            cb.isInteractive      = true;
            cb.clipChildren       = false;

            UITextureAtlas atlas  = LoadToggleAtlas();

            UISprite baseSpr      = cb.AddUIComponent<UISprite>();
            baseSpr.atlas         = atlas;
            baseSpr.spriteName    = "animuv_radio_unchecked";
            baseSpr.size          = new Vector2(iconSize, iconSize);
            baseSpr.relativePosition = new Vector3(0f, 3f);

            UISprite checkedSpr   = cb.AddUIComponent<UISprite>();
            checkedSpr.atlas      = atlas;
            checkedSpr.spriteName = "animuv_radio_checked";
            checkedSpr.size       = baseSpr.size;
            checkedSpr.relativePosition = baseSpr.relativePosition;
            checkedSpr.isVisible  = false;

            cb.checkedBoxObject   = checkedSpr;

            UILabel lbl           = cb.AddUIComponent<UILabel>();
            lbl.text              = labelText;
            lbl.textScale         = 0.9f;
            lbl.textColor         = LabelColor;
            lbl.relativePosition  = new Vector3(24f, 4f);
            lbl.autoSize          = false;
            lbl.width             = width - 24f;
            lbl.height            = rowH;
            lbl.verticalAlignment = UIVerticalAlignment.Middle;

            cb.label  = lbl;
            cb.group  = parent;

            return cb;
        }

        private static UITextField AddField(
            UIPanel parent, string fieldName, string labelText,
            string defaultValue, ref float y, bool allowNegative = false)
        {
            UILabel lbl          = parent.AddUIComponent<UILabel>();
            lbl.name             = fieldName + "Label";
            lbl.relativePosition = new Vector3(0f, y);
            lbl.width            = parent.width;
            lbl.height           = 16f;
            lbl.text             = labelText;
            lbl.textScale        = 0.85f;
            lbl.textColor        = LabelColor;
            y += 20f;

            UITextField field        = parent.AddUIComponent<UITextField>();
            field.name               = fieldName + "Field";
            field.relativePosition   = new Vector3(0f, y);
            field.width              = parent.width;
            SetupField(field, defaultValue, allowNegative);
            y += 28f;

            return field;
        }

        private static void AddFieldRow(
            UIPanel parent,
            string leftFieldName, string leftLabelText, string leftDefaultValue,
            string rightFieldName, string rightLabelText, string rightDefaultValue,
            ref float y,
            out UITextField leftField,
            out UITextField rightField,
            bool leftAllowNegative = false,
            bool rightAllowNegative = false)
        {
            float gutter = InnerPad;
            float columnWidth = (parent.width - gutter) * 0.5f;

            UILabel leftLabel = parent.AddUIComponent<UILabel>();
            leftLabel.name = leftFieldName + "Label";
            leftLabel.relativePosition = new Vector3(0f, y);
            leftLabel.width = columnWidth;
            leftLabel.height = 16f;
            leftLabel.text = leftLabelText;
            leftLabel.textScale = 0.85f;
            leftLabel.textColor = LabelColor;

            UILabel rightLabel = parent.AddUIComponent<UILabel>();
            rightLabel.name = rightFieldName + "Label";
            rightLabel.relativePosition = new Vector3(columnWidth + gutter, y);
            rightLabel.width = columnWidth;
            rightLabel.height = 16f;
            rightLabel.text = rightLabelText;
            rightLabel.textScale = 0.85f;
            rightLabel.textColor = LabelColor;

            y += 20f;

            leftField = parent.AddUIComponent<UITextField>();
            leftField.name = leftFieldName + "Field";
            leftField.relativePosition = new Vector3(0f, y);
            leftField.width = columnWidth;
            SetupField(leftField, leftDefaultValue, leftAllowNegative);

            rightField = parent.AddUIComponent<UITextField>();
            rightField.name = rightFieldName + "Field";
            rightField.relativePosition = new Vector3(columnWidth + gutter, y);
            rightField.width = columnWidth;
            SetupField(rightField, rightDefaultValue, rightAllowNegative);

            y += 28f;
        }

        private static void SetupField(UITextField field, string defaultValue, bool allowNegative)
        {
            field.height             = 24f;
            field.text               = defaultValue;
            field.isInteractive      = true;
            field.builtinKeyNavigation = true;
            field.selectOnFocus      = true;
            field.enabled            = true;
            field.textScale          = 0.9f;
            field.textColor          = new Color32(31, 31, 31, 255);
            field.normalBgSprite     = "TextFieldPanel";
            field.hoveredBgSprite    = "TextFieldPanelHovered";
            field.selectionSprite    = string.Empty;
            field.readOnly           = false;
            field.color              = FieldNormal;
            field.numericalOnly      = !allowNegative;
            field.allowFloats        = false;
            field.padding            = new RectOffset(6, 6, 4, 4);

            UIView view = UIView.GetAView();
            if (view != null && view.defaultAtlas != null)
            {
                field.atlas = view.defaultAtlas;
                field.selectionSprite = "TextFieldPanel";
            }

            FilterInput(field, allowNegative);
        }

        private static void FilterInput(UITextField field, bool allowNegative = false)
        {
            field.eventTextChanged += (c, text) =>
            {
                UITextField tf = (UITextField)c;
                string s = tf.text ?? string.Empty;
                string cleaned = CleanNumber(s, allowNegative);
                if (cleaned != s)
                {
                    int sel = tf.selectionStart;
                    tf.text = cleaned;
                    tf.selectionStart = Mathf.Clamp(sel - (s.Length - cleaned.Length), 0, cleaned.Length);
                }
            };

            field.eventLostFocus += (c, p) =>
            {
                UITextField tf = (UITextField)c;
                string s = tf.text ?? string.Empty;
                string cleaned = CleanNumber(s, allowNegative);
                if (cleaned != s) tf.text = cleaned;
            };
        }

        private static string CleanNumber(string text, bool allowNegative)
        {
            var sb = new System.Text.StringBuilder(text.Length);
            for (int i = 0; i < text.Length; i++)
            {
                if (char.IsDigit(text[i])) sb.Append(text[i]);
                else if (allowNegative && text[i] == '-' && i == 0) sb.Append(text[i]);
            }
            return sb.ToString();
        }
    }
}
