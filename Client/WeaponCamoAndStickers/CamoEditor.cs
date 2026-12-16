// Copyright (c) 2026 7Bpencil
// SPDX-License-Identifier: Apache-2.0

using EFT.AssetsManager;
using HarmonyLib;
using SevenBoldPencil.Common;
using System;
using System.Collections.Generic;
using RuntimeHandle;
using UnityEngine;
using Random = UnityEngine.Random;
using static SevenBoldPencil.WeaponCamoAndStickers.CamoEditorConstants;

namespace SevenBoldPencil.WeaponCamoAndStickers
{
    public class CamoEditorResources(AssetBundle bundle)
    {
        public Shader HandleShader = bundle.LoadAsset<Shader>("Assets/WeaponCamoAndStickers/Shaders/HandleShader.shader");
        public Shader AdvancedHandleShader = bundle.LoadAsset<Shader>("Assets/WeaponCamoAndStickers/Shaders/AdvancedHandleShader.shader");

        public Mesh Plane = bundle.LoadAsset<Mesh>("Assets/WeaponCamoAndStickers/Meshes/plane.mesh");
        public Mesh Arm = bundle.LoadAsset<Mesh>("Assets/WeaponCamoAndStickers/Meshes/arm.mesh");
        public Mesh ScaleAxisTip = bundle.LoadAsset<Mesh>("Assets/WeaponCamoAndStickers/Meshes/scaleAxisTip.mesh");
        public Mesh PositionAxisTip = bundle.LoadAsset<Mesh>("Assets/WeaponCamoAndStickers/Meshes/positionAxisTip.mesh");
        public Mesh RotationAxis = bundle.LoadAsset<Mesh>("Assets/WeaponCamoAndStickers/Meshes/rotationAxis.mesh");
        public Mesh ScaleGlobal = bundle.LoadAsset<Mesh>("Assets/WeaponCamoAndStickers/Meshes/scaleGlobal.mesh");

        public Texture2D MainIcon = bundle.LoadAsset<Texture2D>("Assets/WeaponCamoAndStickers/Icons/color-palette.png");
        public Texture2D MainIconMaterial = bundle.LoadAsset<Texture2D>("Assets/WeaponCamoAndStickers/Icons/hsv-circle-icon.png");
        public Texture2D ClosedIcon = bundle.LoadAsset<Texture2D>("Assets/WeaponCamoAndStickers/Icons/closed-arrow.png");
        public Texture2D OpenedIcon = bundle.LoadAsset<Texture2D>("Assets/WeaponCamoAndStickers/Icons/opened-arrow.png");
        public Texture2D ClosedIconColorWheel = bundle.LoadAsset<Texture2D>("Assets/WeaponCamoAndStickers/Icons/closed-arrow-color-wheel.png");
        public Texture2D OpenedIconColorWheel = bundle.LoadAsset<Texture2D>("Assets/WeaponCamoAndStickers/Icons/opened-arrow-color-wheel.png");
        public Texture2D MoveUpIcon = bundle.LoadAsset<Texture2D>("Assets/WeaponCamoAndStickers/Icons/up-arrow.png");
        public Texture2D MoveDownIcon = bundle.LoadAsset<Texture2D>("Assets/WeaponCamoAndStickers/Icons/down-arrow.png");
        public Texture2D EditPositionIcon = bundle.LoadAsset<Texture2D>("Assets/WeaponCamoAndStickers/Icons/Move-Icon.png");
        public Texture2D EditRotationIcon = bundle.LoadAsset<Texture2D>("Assets/WeaponCamoAndStickers/Icons/Rotate-Icon.png");
        public Texture2D EditScaleIcon = bundle.LoadAsset<Texture2D>("Assets/WeaponCamoAndStickers/Icons/Scale-Icon.png");
        public Texture2D EditTextureUVOffsetIcon = bundle.LoadAsset<Texture2D>("Assets/WeaponCamoAndStickers/Icons/UV-Texture-Move-Icon.png");
        public Texture2D EditTextureUVAngleIcon = bundle.LoadAsset<Texture2D>("Assets/WeaponCamoAndStickers/Icons/UV-Texture-Rotate-Icon.png");
        public Texture2D EditTextureUVTilingIcon = bundle.LoadAsset<Texture2D>("Assets/WeaponCamoAndStickers/Icons/UV-Texture-Scale-Icon.png");
        public Texture2D EditMaskUVOffsetIcon = bundle.LoadAsset<Texture2D>("Assets/WeaponCamoAndStickers/Icons/UV-Mask-Move-Icon.png");
        public Texture2D EditMaskUVAngleIcon = bundle.LoadAsset<Texture2D>("Assets/WeaponCamoAndStickers/Icons/UV-Mask-Rotate-Icon.png");
        public Texture2D EditMaskUVTilingIcon = bundle.LoadAsset<Texture2D>("Assets/WeaponCamoAndStickers/Icons/UV-Mask-Scale-Icon.png");
        public Texture2D DuplicateIcon = bundle.LoadAsset<Texture2D>("Assets/WeaponCamoAndStickers/Icons/duplicate.png");
        public Texture2D CopyPaintIcon = bundle.LoadAsset<Texture2D>("Assets/WeaponCamoAndStickers/Icons/copy-paint.png");
        public Texture2D PastePaintIcon = bundle.LoadAsset<Texture2D>("Assets/WeaponCamoAndStickers/Icons/paste-paint.png");
        public Texture2D CopyEraserIcon = bundle.LoadAsset<Texture2D>("Assets/WeaponCamoAndStickers/Icons/copy-eraser.png");
        public Texture2D PasteEraserIcon = bundle.LoadAsset<Texture2D>("Assets/WeaponCamoAndStickers/Icons/paste-eraser.png");
        public Texture2D DeleteIcon = bundle.LoadAsset<Texture2D>("Assets/WeaponCamoAndStickers/Icons/bin.png");
        public Texture2D SaveIcon = bundle.LoadAsset<Texture2D>("Assets/WeaponCamoAndStickers/Icons/diskette.png");
        public Texture2D SaveErrorIcon = bundle.LoadAsset<Texture2D>("Assets/WeaponCamoAndStickers/Icons/diskette-error.png");
        public Texture2D ColorWheelHSV = bundle.LoadAsset<Texture2D>("Assets/WeaponCamoAndStickers/Icons/hsv-circle.png");
        public Texture2D PlayIcon = bundle.LoadAsset<Texture2D>("Assets/WeaponCamoAndStickers/Icons/play-icon.png");
        public Texture2D HiddenIcon = bundle.LoadAsset<Texture2D>("Assets/WeaponCamoAndStickers/Icons/hidden.png");
        public Texture2D VisibleIcon = bundle.LoadAsset<Texture2D>("Assets/WeaponCamoAndStickers/Icons/visible.png");
        public Texture2D MirrorDisabled = bundle.LoadAsset<Texture2D>("Assets/WeaponCamoAndStickers/Icons/mirror-off.png");
        public Texture2D MirrorEnabled = bundle.LoadAsset<Texture2D>("Assets/WeaponCamoAndStickers/Icons/mirror-on.png");
        public Texture2D MirrorEnabledNoFilp = bundle.LoadAsset<Texture2D>("Assets/WeaponCamoAndStickers/Icons/mirror-on-no-flip.png");
        public Texture2D Reset = bundle.LoadAsset<Texture2D>("Assets/WeaponCamoAndStickers/Icons/undo.png");
        public Texture2D FavouriteIcon = bundle.LoadAsset<Texture2D>("Assets/WeaponCamoAndStickers/Icons/star.png");
        public Texture2D CheckboxOff = bundle.LoadAsset<Texture2D>("Assets/WeaponCamoAndStickers/Icons/checkbox-off.png");
        public Texture2D CheckboxOn = bundle.LoadAsset<Texture2D>("Assets/WeaponCamoAndStickers/Icons/checkbox-on.png");
        public Texture2D LinkOn = bundle.LoadAsset<Texture2D>("Assets/WeaponCamoAndStickers/Icons/link-on.png");
        public Texture2D StaticIcon = bundle.LoadAsset<Texture2D>("Assets/WeaponCamoAndStickers/Icons/house.png");
        public Texture2D EquipmentIcon = bundle.LoadAsset<Texture2D>("Assets/WeaponCamoAndStickers/Icons/bullet-proof-vest.png");
        public Texture2D WeaponIcon = bundle.LoadAsset<Texture2D>("Assets/WeaponCamoAndStickers/Icons/submachine-gun.png");
        public Texture2D FaceOriginIcon = bundle.LoadAsset<Texture2D>("Assets/WeaponCamoAndStickers/Icons/origin-face.png");
        public Texture2D CenterOriginIcon = bundle.LoadAsset<Texture2D>("Assets/WeaponCamoAndStickers/Icons/origin-center.png");
        public Texture2D ProjectionOneIcon = bundle.LoadAsset<Texture2D>("Assets/WeaponCamoAndStickers/Icons/cube-one.png");
        public Texture2D ProjectionTwoIcon = bundle.LoadAsset<Texture2D>("Assets/WeaponCamoAndStickers/Icons/cube-two.png");
        public Texture2D ProjectionSixIcon = bundle.LoadAsset<Texture2D>("Assets/WeaponCamoAndStickers/Icons/cube-six.png");
        public Texture2D RandomIcon = bundle.LoadAsset<Texture2D>("Assets/WeaponCamoAndStickers/Icons/dice.png");
    }

    public class CamoEditorStyle(GUISkin currentSkin, CamoEditorResources resources)
    {
        public GUIStyle LabelStyleName = new(currentSkin.label)
        {
            alignment = TextAnchor.MiddleLeft,
            clipping = TextClipping.Clip,
            wordWrap = false,
        };

        public GUIStyle TextureNameStyle = new(currentSkin.label)
        {
            alignment = TextAnchor.UpperLeft,
            clipping = TextClipping.Overflow,
            wordWrap = true,
        };

        public GUIStyle LabelStyleValue = new(currentSkin.label)
        {
            alignment = TextAnchor.MiddleCenter,
        };

        public GUIStyle TextFieldStyle = new(currentSkin.textField)
        {
            alignment = TextAnchor.MiddleLeft,
            contentOffset = new Vector2(mediumMargin, 0)
        };

        public GUIStyle RGBHexTextFieldStyle = new(currentSkin.textField)
        {
            alignment = TextAnchor.MiddleCenter,
        };

		public GUIStyle ColorPickerButtonStyle = new GUIStyle()
		{
			stretchWidth = true,
			stretchHeight = true,
		};

        public GUIStyle DirectoryButtonStyle = new(currentSkin.button)
        {
            alignment = TextAnchor.MiddleLeft,
            clipping = TextClipping.Clip,
            wordWrap = false,
        };

        public GUIStyle VerticalScrollbarSliderStyle = new(currentSkin.verticalScrollbar)
        {
            fixedWidth = scrollBarWidth,
        };

        public GUIStyle VerticalScrollbarThumbStyle = new(currentSkin.verticalScrollbarThumb)
        {
            fixedWidth = scrollBarWidth,
        };

        public GUIContent DeleteDecal = new(resources.DeleteIcon, "Delete");
        public GUIContent DuplicateDecal = new(resources.DuplicateIcon, "Duplicate");
        public GUIContent HideDecal = new(resources.VisibleIcon, "Change Visibility");
        public GUIContent ShowDecal = new(resources.HiddenIcon, "Change Visibility");
        public GUIContent MoveDecalLower = new(resources.MoveUpIcon, "Move Lower");
        public GUIContent MoveDecalHigher = new(resources.MoveDownIcon, "Move Higher");

        public GUIContent CopyPaintData = new(resources.CopyPaintIcon, "Copy Paint Data");
        public GUIContent PastePaintData = new(resources.PastePaintIcon, "Paste Paint Data");

        public GUIContent CopyEraserData = new(resources.CopyEraserIcon, "Copy Eraser Data");
        public GUIContent PasteEraserData = new(resources.PasteEraserIcon, "Paste Eraser Data");

        public GUIContent StencilTypeStatic = new(resources.StaticIcon, "Stencil Type: Static");
        public GUIContent StencilTypeEquipment = new(resources.EquipmentIcon, "Stencil Type: Equipment");
        public GUIContent StencilTypeWeapon = new(resources.WeaponIcon, "Stencil Type: Weapon");

        public GUIContent MirrorModeDisabled = new(resources.MirrorDisabled, "Mirror Mode: Disabled");
        public GUIContent MirrorModeEnabled = new(resources.MirrorEnabled, "Mirror Mode: Enabled");
        public GUIContent MirrorModeEnabledNoFlip = new(resources.MirrorEnabledNoFilp, "Mirror Mode: Enabled No Flip");

        public GUIContent DecalLocalPosition = new(resources.EditPositionIcon, "Position");
        public GUIContent DecalLocalRotation = new(resources.EditRotationIcon, "Rotation");
        public GUIContent DecalLocalScale = new(resources.EditScaleIcon, "Scale");

        public GUIContent TextureUVOffset = new(resources.EditTextureUVOffsetIcon, "Texture UV Offset");
        public GUIContent TextureUVAngle = new(resources.EditTextureUVAngleIcon, "Texture UV Angle");
        public GUIContent TextureUVTiling = new(resources.EditTextureUVTilingIcon, "Texture UV Tiling");

        public GUIContent MaskUVOffset = new(resources.EditMaskUVOffsetIcon, "Mask UV Offset");
        public GUIContent MaskUVAngle = new(resources.EditMaskUVAngleIcon, "Mask UV Angle");
        public GUIContent MaskUVTiling = new(resources.EditMaskUVTilingIcon, "Mask UV Tiling");

        public GUIContent OriginModeFace = new(resources.FaceOriginIcon, "Origin Mode: Face");
        public GUIContent OriginModeCenter = new(resources.CenterOriginIcon, "Origin Mode: Center");

        public GUIContent ProjectionModeOne = new(resources.ProjectionOneIcon, "Projection Mode: One side");
        public GUIContent ProjectionModeTwo = new(resources.ProjectionTwoIcon, "Projection Mode: Both sides");
        public GUIContent ProjectionModeSix = new(resources.ProjectionSixIcon, "Projection Mode: All sides");

        public GUIContent RandomizeTexture = new(resources.RandomIcon, "Randomize Texture");

        public GUIContent GetVisibilityIcon(bool isVisible)
        {
            return isVisible ? HideDecal : ShowDecal;
        }

        public GUIContent GetStencilTypeIcon(byte stencilType)
        {
            return stencilType switch
            {
                0 => StencilTypeStatic,
                1 => StencilTypeEquipment,
                2 => StencilTypeWeapon,
                _ => throw new ArgumentException($"Unknown StencilType: {stencilType}"),
            };
        }

        public GUIContent GetMirrorModeIcon(DecalMirrorMode mirrorMode)
        {
            return mirrorMode switch
            {
                DecalMirrorMode.Disabled => MirrorModeDisabled,
                DecalMirrorMode.Enabled => MirrorModeEnabled,
                DecalMirrorMode.EnabledNoFlip => MirrorModeEnabledNoFlip,
            };
        }

        public GUIContent GetOriginModeIcon(DecalOriginMode originMode)
        {
            return originMode switch
            {
                DecalOriginMode.Face => OriginModeFace,
                DecalOriginMode.Center => OriginModeCenter,
            };
        }

        public GUIContent GetProjectionModeIcon(DecalProjectionMode projectionMode)
        {
            return projectionMode switch
            {
                DecalProjectionMode.One => ProjectionModeOne,
                DecalProjectionMode.Two => ProjectionModeTwo,
                DecalProjectionMode.Six => ProjectionModeSix,
            };
        }
    }

    public class DecalStringCache
    {
        public StringCache<float> LocalPositionX = new(v => $"X: {v:F3}");
        public StringCache<float> LocalPositionY = new(v => $"Y: {v:F3}");
        public StringCache<float> LocalPositionZ = new(v => $"Z: {v:F3}");

        public StringCache<float> LocalEulerAnglesX = new(v => $"X: {v:F3}");
        public StringCache<float> LocalEulerAnglesY = new(v => $"Y: {v:F3}");
        public StringCache<float> LocalEulerAnglesZ = new(v => $"Z: {v:F3}");

        public StringCache<float> LocalScaleX = new(v => $"X: {v:F3}");
        public StringCache<float> LocalScaleY = new(v => $"Y: {v:F3}");
        public StringCache<float> LocalScaleZ = new(v => $"Z: {v:F3}");

        public StringCache<float> TextureUVx = new(v => $"X: {v:F3}");
        public StringCache<float> TextureUVy = new(v => $"Y: {v:F3}");

        public StringCache<float> TextureAngle = new(v => $"X: {v:F3}");

        public StringCache<float> TextureUVz = new(v => $"X: {v:F3}");
        public StringCache<float> TextureUVw = new(v => $"Y: {v:F3}");

        public StringCache<float> MaskUVx = new(v => $"X: {v:F3}");
        public StringCache<float> MaskUVy = new(v => $"Y: {v:F3}");

        public StringCache<float> MaskAngle = new(v => $"X: {v:F3}");

        public StringCache<float> MaskUVz = new(v => $"X: {v:F3}");
        public StringCache<float> MaskUVw = new(v => $"Y: {v:F3}");

        public StringCache<float> ColorH = new(v => $"H: {v:F3}");
        public StringCache<float> ColorS = new(v => $"S: {v:F3}");
        public StringCache<float> ColorV = new(v => $"V: {v:F3}");

        public StringCache<float> ColorA = new(v => $"{v:F3}");

        public StringCache<float> MaxAngle = new(v => $"{v:F3}");
    }

    public struct TextField<T> where T : IEquatable<T>
    {
        public StringCache<T> String;
        public Func<string, Option<T>> TryParse;
        public int MaxInputLength;
        public string Value;
        public bool IsValid;

        public TextField(Func<T, string> format, Func<string, Option<T>> tryParse, int maxInputLength, string startValue = "")
        {
            String = new(format);
            TryParse = tryParse;
            MaxInputLength = maxInputLength;
            Value = startValue;
            IsValid = TryParse(startValue).HasValue;
        }

        public void SetValue(T value)
        {
            Value = String.Get(value);
            IsValid = true;
        }

        public bool TrySetValue(string value, out Option<T> valueOption)
        {
            if (Value != value)
            {
                valueOption = TryParse(value);
                Value = value;
                IsValid = valueOption.HasValue;
                return true;
            }

            valueOption = default;
            return false;
        }
    }

    public enum DecalSettingType
    {
        Items,
        Texture,
        Mask
    }

    public static class CamoEditorConstants
    {
        public const int iconColumns = 5;
        public const int maxPresetNameLength = 25;
        public const int maxDecalNameLength = 30;

        public const int smallMargin = 4;
        public const int mediumMargin = 8;
        public const int bigMargin = 14;

        public const int startX = 10;
        public const int startY = 10;

        public const int windowWidth = bigMargin + (iconSize + smallMargin) * iconColumns - smallMargin + bigMargin;
        public const int buttonHeight = 32;
        public const int smallIconSize = 16;
        public const int iconSize = buttonHeight * 2 + smallMargin;
        public const int boxWidth = windowWidth - bigMargin * 2;
        public const int boxHeight = iconSize + smallMargin * 2;
        public const int nameWidth = 120;
        public const int longFieldWidth = 60;
        public const int halfBoxWidthButton = (boxWidth - smallMargin) / 2;
        public const int thirdBoxWidthButton = (boxWidth - smallMargin * 2) / 3;
        public const int fourthBoxWidthButton = (halfBoxWidthButton - smallMargin) / 2;
        public const int sixthBoxWidthButton = (thirdBoxWidthButton - smallMargin) / 2;
        public const int openCloseButtonWidth = 22;
        public const int openCloseButtonHeight = 66;
        public static readonly Rect openCloseButtonIconRect = new(2, 3, 18, 61);
        public const int hsCircleDiameter = 174;
        public const int mainIconWidth = 62;
        public static readonly Color backgroundColor = new(0.15f, 0.15f, 0.15f);
        public static readonly Color separatorColor = new(0.1f, 0.1f, 0.1f);
        public static readonly Color scrollBarHandleColor = new(0.72f, 0.76f, 0.79f);
        public const int scrollBarWidth = 8;

        public static readonly string[] DecalSettingsToolbar_Paint_Weapons = ["Items", "Texture", "Mask"];
        public static readonly string[] DecalSettingsToolbar_Eraser_Weapons = ["Items", "Mask"];
        public static readonly string[] DecalSettingsToolbar_Paint = ["Texture", "Mask"];
        public static readonly string[] DecalSettingsToolbar_Eraser = ["Mask"];
        public static readonly string[] DecalTypesToolbar = ["Camos", "Stickers"];

        public static readonly DecalSettingType[] DecalSettingsToolbarTyped_Paint_Weapons = [DecalSettingType.Items, DecalSettingType.Texture, DecalSettingType.Mask];
        public static readonly DecalSettingType[] DecalSettingsToolbarTyped_Eraser_Weapons = [DecalSettingType.Items, DecalSettingType.Mask];
        public static readonly DecalSettingType[] DecalSettingsToolbarTyped_Paint = [DecalSettingType.Texture, DecalSettingType.Mask];
        public static readonly DecalSettingType[] DecalSettingsToolbarTyped_Eraser = [DecalSettingType.Mask];
        public static readonly DecalTextureType[] DecalTypesToolbarTyped = [DecalTextureType.Camo, DecalTextureType.Sticker];
    }

    public class CamoEditor
    {
        public Plugin Plugin;
        public CamoEditorResources CamoEditorResources;
        public CamoEditorStyle CamoEditorStyle;
        public DecalStringCache Strings = new();
        public Camera Camera;
        public RuntimeGizmos RuntimeGizmos;
        public string ItemId;
        public int InstanceID;
        public ItemType ItemType;
        public AssetPoolObject AssetPoolObject;
        public SimpleDecalsHost DecalsHost; // this editor supports only simple decals hosts (so no skinned meshes)
        public Option<List<WeaponDecalsHost.RendererPath>> RendererPaths;
        public Transform WeaponPreviewRotator;
        public Vector3 PreviewPivot;
        public byte StencilType;
        public bool IsOpened;
        public bool ArePresetsOpened;
        public PresetsWindow PresetsWindow;
        public Vector2 DecalsScrollPosition;
        public Vector2 ItemsScrollPosition;
        public Option<int> CurrentlyEditedDecalIndex;
        public string[] DecalSettingsToolbar;
        public DecalSettingType[] DecalSettingsToolbarTyped;
        public int DecalSettingTypeIndex;
        public DecalSettingType DecalSettingType => DecalSettingsToolbarTyped[DecalSettingTypeIndex];
        public int DecalTypeMenuIndex;
        public DecalTextureType DecalTypeMenu => DecalTypesToolbarTyped[DecalTypeMenuIndex];
        public TexturesWindow CamosWindow;
        public TexturesWindow StickersWindow;
        public TexturesWindow MasksWindow;
        public TexturesWindow EraseMasksWindow;
        public bool IsColorPickerOpened;
        public TextField<Vector3> ColorTextField = new(ColorExtensions.HSVtoHexRGB, ColorExtensions.HexRGBtoHSV, 7);
        public RuntimeTransformHandle TransformHandle;
        public Option<DecalInfo> CopiedDecalInfo;
		public TooltipWindow Tooltip;
		public Rect WindowRect = GetDefaultWindowRect();

        // brace for imGUI shitshow

        public const int maxDecalsVisible = 10;
        public const int maxPresetsVisible = 22;
        public const int maxItemsVisible = 18;
        public const int maxTextureIconsVisibleHeight = 9 * (buttonHeight + smallMargin) - smallMargin;
        public const int maxMaskIconsVisibleHeight = 13 * (buttonHeight + smallMargin) - smallMargin;
        public const int maxEraseMaskIconsVisibleHeight = 12 * (buttonHeight + smallMargin) - smallMargin;
        public static readonly Rect colorPickerRect = new(0, 252, 230, 304);
        public static readonly Color colorExcludedPath = new(1, 0.4f, 0.4f);
        public static readonly Color colorIncludedPath = new(0.3f, 1.0f, 0.3f);
        public static readonly Color colorHierarchy = new(0.225f, 0.225f, 0.225f);

        public static Rect GetDefaultWindowRect()
        {
            return new(startX, startY, mainIconWidth, openCloseButtonHeight);
        }

        public static void DrawColor(Rect rect, Color color)
        {
            GUI.DrawTexture(rect, Texture2D.whiteTexture, ScaleMode.StretchToFill, false, 0, color, 0, 0);
        }

        public static float CalculateUIScale()
        {
            var baseUIScale = Math.Max(Screen.height / 1080, 1);
            return baseUIScale * Plugin.UIScale.Value;
        }

        public static Matrix4x4 CalculateUIScaleMatrix()
        {
            var uiScale = CalculateUIScale();
            return Matrix4x4.Scale(new(uiScale, uiScale, 1f));
        }

        public static Rect ScaleRect(Rect rect)
        {
            var uiScale = CalculateUIScale();
            return new Rect(rect.x * uiScale, rect.y * uiScale, rect.width * uiScale, rect.height * uiScale);
        }

        public static bool WindowRectContainsMouse(Rect windowRect)
        {
            var scaledWindowRect = ScaleRect(windowRect);
            return scaledWindowRect.Contains(Event.current.mousePosition);
        }

        public void DrawWindow()
        {
            // we copy some styles from GUI.skin which can be accessed only from OnGUI call
            if (CamoEditorStyle == null)
            {
                CamoEditorStyle = new(GUI.skin, CamoEditorResources);

                PresetsWindow = new(CamoEditorResources, CamoEditorStyle)
                {
                    MaxPresetsVisible = maxPresetsVisible,
                    SavePreset = SaveDecalsIntoPreset,
                    SwitchToPreset = SwitchToPreset,
                    DeletePreset = Plugin.DeletePreset,
                };

                CamosWindow = new(DecalTextureType.Camo, Plugin, CamoEditorResources, CamoEditorStyle)
                {
                    MaxVisibleHeight = maxTextureIconsVisibleHeight,
                    SelectTexture = SelectCamoTexture,
                };
                StickersWindow = new(DecalTextureType.Sticker, Plugin, CamoEditorResources, CamoEditorStyle)
                {
                    MaxVisibleHeight = maxTextureIconsVisibleHeight,
                    SelectTexture = SelectStickerTexture,
                };
                MasksWindow = new(DecalTextureType.Mask, Plugin, CamoEditorResources, CamoEditorStyle)
                {
                    MaxVisibleHeight = maxMaskIconsVisibleHeight,
                    SelectTexture = SelectMaskTexture,
                };
                EraseMasksWindow = new(DecalTextureType.Mask, Plugin, CamoEditorResources, CamoEditorStyle)
                {
                    MaxVisibleHeight = maxEraseMaskIconsVisibleHeight,
                    SelectTexture = SelectMaskTexture,
                };

                Tooltip = new(10, CamoEditorStyle);
            }

            var originalMatrix = GUI.matrix;
            GUI.matrix = CalculateUIScaleMatrix();

            if (IsOpened)
            {
                if (CurrentlyEditedDecalIndex.Some(out var decalIndex))
                {
                    var (decalInfo, decal) = Plugin.GetDecal(ItemId, InstanceID, decalIndex);

                    WindowRect.height = CalculateDecalEditWindowHeight(decalIndex, decalInfo, decal);
                    WindowRect = GUI.Window(1, WindowRect, DrawDecalEditUI, GUIContent.none);

                    var closeButtonWindowRect = new Rect(WindowRect.xMax, WindowRect.y, openCloseButtonWidth, openCloseButtonHeight);
                    GUI.Window(2, closeButtonWindowRect, DrawOpenedWindowCloseButton, GUIContent.none);

                    if (decalInfo.PaintMode == DecalPaintMode.Paint)
                    {
                        if (DecalSettingType == DecalSettingType.Texture)
                        {
                            if (IsColorPickerOpened)
                            {
                                var colorPickerWindowRect = new Rect(WindowRect.xMax, WindowRect.y + colorPickerRect.y, colorPickerRect.width, colorPickerRect.height);
                                GUI.Window(3, colorPickerWindowRect, DrawColorPickerWindow, GUIContent.none);

                                var closeColorPickerWindowRect = new Rect(colorPickerWindowRect.xMax, colorPickerWindowRect.y, openCloseButtonWidth, openCloseButtonHeight);
                                GUI.Window(4, closeColorPickerWindowRect, DrawColorPickerWindowCloseButton, GUIContent.none);
                            }
                            else
                            {
                                var openColorPickerWindowRect = new Rect(WindowRect.xMax, WindowRect.y + colorPickerRect.y, openCloseButtonWidth, openCloseButtonHeight);
                                GUI.Window(3, openColorPickerWindowRect, DrawColorPickerWindowOpenButton, GUIContent.none);
                            }
                        }
                    }
                }
                else
                {
                    if (ArePresetsOpened)
                    {
                        WindowRect.height = CalculatePresetsWindowHeight();
                        WindowRect = GUI.Window(1, WindowRect, DrawPresetsListUI, GUIContent.none);
                    }
                    else
                    {
                        WindowRect.height = CalculateDecalsWindowHeight();
                        WindowRect = GUI.Window(1, WindowRect, DrawDecalsListUI, GUIContent.none);
                    }

                    var closeButtonWindowRect = new Rect(WindowRect.xMax, WindowRect.y, openCloseButtonWidth, openCloseButtonHeight);
                    GUI.Window(2, closeButtonWindowRect, DrawOpenedWindowCloseButton, GUIContent.none);
                }
            }
            else
            {
                WindowRect = GUI.Window(1, WindowRect, DrawClosedWindow, GUIContent.none);

                var openButtonWindowRect = new Rect(WindowRect.xMax, WindowRect.y, openCloseButtonWidth, openCloseButtonHeight);
                GUI.Window(2, openButtonWindowRect, DrawClosedWindowOpenButton, GUIContent.none);
            }

            Tooltip.Draw();

            GUI.matrix = originalMatrix;
        }

        private void DrawClosedWindow(int windowID)
        {
            DrawColor(new Rect(0, 0, mainIconWidth, openCloseButtonHeight), backgroundColor);
            GUI.DrawTexture(new Rect(0, 0, mainIconWidth, openCloseButtonHeight), CamoEditorResources.MainIcon, ScaleMode.StretchToFill);

			GUI.DragWindow();
        }

        private void DrawClosedWindowOpenButton(int windowID)
        {
            DrawColor(new Rect(0, 0, openCloseButtonWidth, openCloseButtonHeight), backgroundColor);
            GUI.DrawTexture(openCloseButtonIconRect, CamoEditorResources.ClosedIcon, ScaleMode.StretchToFill);
            if (GUI.Button(new Rect(0, 0, openCloseButtonWidth, openCloseButtonHeight), GUIContent.none, GUIStyle.none))
            {
                IsOpened = true;
				WindowRect.width = windowWidth;
            }
        }

        private int CalculateDecalEditWindowHeight(int decalIndex, DecalInfo decalInfo, Decal decal)
        {
            var header =
                bigMargin +
                buttonHeight + mediumMargin + // back button
                buttonHeight + mediumMargin + // decal name
                4 * (buttonHeight + smallMargin) - smallMargin + bigMargin + // position, rotation, scale, flip
                smallMargin + bigMargin + // separator
                buttonHeight + mediumMargin;  // toolbar items/texture/mask

            if (decalInfo.PaintMode == DecalPaintMode.Paint)
            {
                if (DecalSettingType == DecalSettingType.Items)
                {
                    if (DecalsHost is WeaponDecalsHost weaponDecalsHost && RendererPaths.Some(out var rendererPaths))
                    {
                        var itemsCount = rendererPaths.Count;
                        var (_, visibleHeight) = CalculateScrollViewTotalAndVisibleHeight(itemsCount, maxItemsVisible, buttonHeight, smallMargin);
                        return
                            header +
                            buttonHeight + mediumMargin + // enable all/disable all
                            visibleHeight + bigMargin; // item paths
                    }
                }
                if (DecalSettingType == DecalSettingType.Texture)
                {
                    var texturesDirectory = Plugin.GetTexturesDirectory(DecalTypeMenu);
                    var (totalHeight, visibleHeight) = CalculateTexturesDirectoryHeight(texturesDirectory, maxTextureIconsVisibleHeight);
                    return
                        header +
                        buttonHeight + smallMargin + // UV offset
                        buttonHeight + smallMargin + // UV angle
                        buttonHeight + mediumMargin + // UV tiling
                        buttonHeight + bigMargin + // color
                        buttonHeight + smallMargin + // opacity
                        buttonHeight + bigMargin + // max angle
                        iconSize + bigMargin + // icon
                        smallMargin + bigMargin + // separator
                        buttonHeight + smallMargin + // toolbar camos/stickers
                        visibleHeight + bigMargin; // icons grid
                }
                else
                {
                    var texturesDirectory = Plugin.GetTexturesDirectory(DecalTextureType.Mask);
                    var (totalHeight, visibleHeight) = CalculateTexturesDirectoryHeight(texturesDirectory, MasksWindow.MaxVisibleHeight);
                    return
                        header +
                        buttonHeight + smallMargin + // UV offset
                        buttonHeight + smallMargin + // UV angle
                        buttonHeight + mediumMargin + // UV tiling
                        iconSize + bigMargin + // icon
                        smallMargin + bigMargin + // separator
                        visibleHeight + bigMargin; // icons grid
                }
            }
            if (decalInfo.PaintMode == DecalPaintMode.Erase)
            {
                if (DecalsHost is WeaponDecalsHost weaponDecalsHost)
                {
                    if (DecalSettingType == DecalSettingType.Items && RendererPaths.Some(out var rendererPaths))
                    {
                        var itemsCount = rendererPaths.Count;
                        var (_, visibleHeight) = CalculateScrollViewTotalAndVisibleHeight(itemsCount, maxItemsVisible, buttonHeight, smallMargin);
                        return
                            header +
                            buttonHeight + mediumMargin + // enable all/disable all
                            visibleHeight + bigMargin; // item paths
                    }
                    if (DecalSettingType == DecalSettingType.Mask)
                    {
                        var texturesDirectory = Plugin.GetTexturesDirectory(DecalTextureType.Mask);
                        var (_, visibleHeight) = CalculateTexturesDirectoryHeight(texturesDirectory, EraseMasksWindow.MaxVisibleHeight);
                        return
                            header +
                            buttonHeight + smallMargin + // UV offset
                            buttonHeight + smallMargin + // UV angle
                            buttonHeight + bigMargin + // UV tiling
                            buttonHeight + bigMargin + // max alpha
                            iconSize + bigMargin + // icon
                            smallMargin + bigMargin + // separator
                            visibleHeight + bigMargin; // icons grid
                    }
                }
                else
                {
                    var texturesDirectory = Plugin.GetTexturesDirectory(DecalTextureType.Mask);
                    var (_, visibleHeight) = CalculateTexturesDirectoryHeight(texturesDirectory, EraseMasksWindow.MaxVisibleHeight);
                    return
                        header +
                        - (buttonHeight + mediumMargin) + // remove toolbar because one option toolbar is ugly
                        buttonHeight + smallMargin + // UV offset
                        buttonHeight + smallMargin + // UV angle
                        buttonHeight + bigMargin + // UV tiling
                        buttonHeight + bigMargin + // max alpha
                        iconSize + bigMargin + // icon
                        smallMargin + bigMargin + // separator
                        visibleHeight + bigMargin; // icons grid
                }
            }
            throw new ArgumentException($"unsupported setup: {DecalsHost.GetType().Name} {decalInfo.PaintMode} {DecalSettingType}");
        }

        public static (int totalHeight, int visibleHeight) CalculateTexturesDirectoryHeight(TexturesDirectory texturesDirectory, int maxIconsVisibleHeight)
        {
            var totalHeight = 0;
            CalculateTexturesDirectoryHeight(ref totalHeight, texturesDirectory, false);
            totalHeight -= smallMargin; // total height cannot be negative because of builtin folder
            var visibleHeight = Math.Min(totalHeight, maxIconsVisibleHeight);
            return (totalHeight, visibleHeight);
        }

        private static void CalculateTexturesDirectoryHeight(ref int y, TexturesDirectory texturesDirectory, bool drawName = true)
        {
            if (drawName)
            {
                y += buttonHeight + smallMargin;
            }

            if (texturesDirectory.IsClosed)
            {
                return;
            }

            foreach (var subDirectory in texturesDirectory.Directories)
            {
                CalculateTexturesDirectoryHeight(ref y, subDirectory);
            }

            var textures = texturesDirectory.Textures;
            var totalRows = DivideIntCeil(textures.Length, iconColumns);
            y += (iconSize + smallMargin) * totalRows;
        }

        private int CalculatePresetsWindowHeight()
        {
            var header =
                bigMargin + buttonHeight + bigMargin + // hide presets button
                smallMargin + bigMargin + // separator
                buttonHeight + mediumMargin + // preset name
                buttonHeight + mediumMargin; // generate random camo button

            var totalPresets = Plugin.GetPresetsCount();
            if (totalPresets > 0)
            {
                var (_, visibleHeight) = CalculateScrollViewTotalAndVisibleHeight(totalPresets, maxPresetsVisible, buttonHeight, smallMargin);
                return
                    header +
                    visibleHeight + bigMargin; // presets
            }
            else
            {
                return
                    header +
                    buttonHeight + bigMargin; // no presets text
            }
        }

        private int CalculateDecalsWindowHeight()
        {
            var totalDecalsCount = Plugin.GetDecalsCount(ItemId);
            var (_, visibleHeight) = CalculateScrollViewTotalAndVisibleHeight(totalDecalsCount, maxDecalsVisible, boxHeight, mediumMargin);
            return
                bigMargin +
                buttonHeight + bigMargin + // show presets button
                smallMargin + bigMargin + // separator
                visibleHeight + mediumMargin + // decals
                buttonHeight + bigMargin; // add new decal button
        }

        private void DrawOpenedWindowCloseButton(int windowID)
        {
            DrawColor(new Rect(0, 0, openCloseButtonWidth, openCloseButtonHeight), backgroundColor);
            GUI.DrawTexture(openCloseButtonIconRect, CamoEditorResources.OpenedIcon, ScaleMode.StretchToFill);
            if (GUI.Button(new Rect(0, 0, openCloseButtonWidth, openCloseButtonHeight), GUIContent.none, GUIStyle.none))
            {
                IsOpened = false;
				WindowRect.width = mainIconWidth;
				WindowRect.height = openCloseButtonHeight;
            }
        }

        private void DrawPresetsListUI(int windowID)
        {
            DrawColor(new Rect(0, 0, windowWidth, WindowRect.height), backgroundColor);

            var x = bigMargin;
            var y = bigMargin;

            if (GUI.Button(new Rect(x, y, boxWidth, buttonHeight), "Hide Presets"))
            {
                ArePresetsOpened = false;
            }
            y += buttonHeight + bigMargin;

            DrawColor(new Rect(0, y, windowWidth, smallMargin), separatorColor);
            y += smallMargin + bigMargin;

            PresetsWindow.DrawPresetNameTextField(ref x, ref y);

            if (GUI.Button(new Rect(x, y, boxWidth, buttonHeight), "Generate Random Camo"))
            {
                Plugin.SwitchToRandomPreset(ItemId, InstanceID, AssetPoolObject, DecalsHost, Camera);
            }
            y += buttonHeight + mediumMargin;

            PresetsWindow.DrawPresets(ref x, ref y, Plugin.GetPresetNames());

			GUI.DragWindow();
        }

        private void SaveDecalsIntoPreset(string presetName)
        {
            Plugin.SaveDecalsIntoPreset(ItemId, presetName);
        }

        private void SwitchToPreset(string presetName)
        {
            Plugin.SwitchToPreset(ItemId, InstanceID, DecalsHost, Camera, presetName);
        }

        private void DrawDecalsListUI(int windowID)
        {
            DrawColor(new Rect(0, 0, windowWidth, WindowRect.height), backgroundColor);

            var x = bigMargin;
            var y = bigMargin;

            if (GUI.Button(new Rect(x, y, boxWidth, buttonHeight), "Show Presets"))
            {
                ArePresetsOpened = true;
            }
            y += buttonHeight + bigMargin;

            DrawColor(new Rect(0, y, windowWidth, smallMargin), separatorColor);
            y += smallMargin + bigMargin;

            if (Plugin.GetDecalsInfo(ItemId).Some(out var decalsInfo))
            {
                var decalsY = y;

                var (totalHeight, visibleHeight) = CalculateScrollViewTotalAndVisibleHeight(decalsInfo.Count, maxDecalsVisible, boxHeight, mediumMargin);
                var totalRect = new Rect(x, decalsY, boxWidth, totalHeight);
                var visibleRect = new Rect(x, decalsY, boxWidth + 16, visibleHeight);

                DecalsScrollPosition.y = DrawScrollBar(x + boxWidth + 3, decalsY, totalHeight, visibleHeight, DecalsScrollPosition.y, CamoEditorStyle);
                DecalsScrollPosition = GUI.BeginScrollView(visibleRect, DecalsScrollPosition, totalRect, GUIStyle.none, GUIStyle.none);

                for (var i = 0; i < decalsInfo.Count; i++)
                {
                    var decalInfo = decalsInfo[i];
                    DrawDecalElementUI
                    (
                        x, decalsY, i, decalInfo,
                        ItemId, InstanceID, Plugin, CamoEditorResources, CamoEditorStyle,
                        SetCurrentlyEditedDecal
                    );
                    decalsY += boxHeight + mediumMargin;
                }
                y += visibleHeight + mediumMargin;

                GUI.EndScrollView();
            }

            {
                var lineX = x;

                if (GUI.Button(new Rect(x, y, thirdBoxWidthButton, buttonHeight), "Add Eraser"))
                {
                    var newDecalInfo = Plugin.GetNewEraserDecalInfo(ItemType, WeaponPreviewRotator, PreviewPivot, StencilType);
                    var newDecalIndex = Plugin.AddNewEraserDecal(ItemId, InstanceID, newDecalInfo, DecalsHost, Camera);
                    SetCurrentlyEditedDecal(ItemId, InstanceID, newDecalIndex);
                }
                lineX += thirdBoxWidthButton + smallMargin;

                if (GUI.Button(new Rect(lineX, y, thirdBoxWidthButton, buttonHeight), "Add Camo"))
                {
                    var newDecalInfo = Plugin.GetNewCamoDecalInfo(DecalsHost.DecalsRoot, StencilType);
                    var newDecalIndex = Plugin.AddNewPaintDecal(ItemId, InstanceID, newDecalInfo, DecalsHost, Camera);
                    SetCurrentlyEditedDecal(ItemId, InstanceID, newDecalIndex);
                }
                lineX += thirdBoxWidthButton + smallMargin;

                if (GUI.Button(new Rect(lineX, y, thirdBoxWidthButton, buttonHeight), "Add Sticker"))
                {
                    var newDecalInfo = Plugin.GetNewStickerDecalInfo(ItemType, WeaponPreviewRotator, PreviewPivot, StencilType);
                    var newDecalIndex = Plugin.AddNewPaintDecal(ItemId, InstanceID, newDecalInfo, DecalsHost, Camera);
                    SetCurrentlyEditedDecal(ItemId, InstanceID, newDecalIndex);
                }
            }

            Tooltip.UpdateTooltipText();

			GUI.DragWindow();
        }

        private void SetCurrentlyEditedDecal(string itemId, int instanceID, int decalIndex)
        {
            var (decalInfo, decal) = Plugin.GetDecal(itemId, instanceID, decalIndex);
            var textureData = Plugin.GetTextureData(decalInfo.Texture);

            // TODO
            // these should be grouped together with decal index,
            // so we dont forget to correctly init/clean those fields

            // TODO I use DecalSettingsToolbarTyped to check if we ever opened some decal before, reliable, but dirty
            // if we havent opened any decal before, then start on default settings window, depending on decal type
            // if we switched between decals with the same PaintMode, setting window will stay the same,
            // but if we switched between paint and eraser, it will go from Items -> Items, Texture -> Mask, Mask -> Mask
            // or if we switched between eraser and paint, it will go Items -> Items, Mask -> Texture
            // which I think is really nice UX, and its very lucky that implementation is surprisingly clean
            if (DecalSettingsToolbarTyped is null)
            {
                (DecalSettingsToolbar, DecalSettingsToolbarTyped) = GetDecalSettingsToolbar(decalInfo.PaintMode);
                DecalSettingTypeIndex = Array.IndexOf(DecalSettingsToolbarTyped, GetDefaultDecalSettingType(decalInfo.PaintMode));
            }
            else
            {
                (DecalSettingsToolbar, DecalSettingsToolbarTyped) = GetDecalSettingsToolbar(decalInfo.PaintMode);
                DecalSettingTypeIndex = Math.Clamp(DecalSettingTypeIndex, 0, DecalSettingsToolbarTyped.Length - 1);
            }

            var newDecalTypeMenu = decalInfo.PaintMode == DecalPaintMode.Paint ? textureData.Type : DecalTextureType.Mask;
            DecalTypeMenuIndex = Array.IndexOf(DecalTypesToolbarTyped, newDecalTypeMenu);
            ColorTextField.SetValue(decalInfo.ColorHSVA);
            CurrentlyEditedDecalIndex = new(decalIndex);
        }

        public (string[], DecalSettingType[]) GetDecalSettingsToolbar(DecalPaintMode decalPaintMode)
        {
            if (DecalsHost is WeaponDecalsHost)
            {
                if (decalPaintMode == DecalPaintMode.Paint)
                {
                    return (DecalSettingsToolbar_Paint_Weapons, DecalSettingsToolbarTyped_Paint_Weapons);
                }
                else
                {
                    return (DecalSettingsToolbar_Eraser_Weapons, DecalSettingsToolbarTyped_Eraser_Weapons);
                }
            }
            else
            {
                if (decalPaintMode == DecalPaintMode.Paint)
                {
                    return (DecalSettingsToolbar_Paint, DecalSettingsToolbarTyped_Paint);
                }
                else
                {
                    return (DecalSettingsToolbar_Eraser, DecalSettingsToolbarTyped_Eraser);
                }
            }
        }

        public static DecalSettingType GetDefaultDecalSettingType(DecalPaintMode decalPaintMode)
        {
            return decalPaintMode == DecalPaintMode.Paint ? DecalSettingType.Texture : DecalSettingType.Mask;
        }

        public static void DrawDecalElementUI(
            int x, int y, int decalIndex, DecalInfo decalInfo,
            string itemId, int instanceID, Plugin Plugin, CamoEditorResources CamoEditorResources, CamoEditorStyle CamoEditorStyle,
            Action<string, int, int> setCurrentlyEditedDecal)
        {
            var textureData = Plugin.GetTextureData(decalInfo.Texture);
            var maskData = Plugin.GetTextureData(decalInfo.Mask);

            GUI.Box(new Rect(x, y, boxWidth, boxHeight), default(string));

            var topLineY = y + smallMargin;
            var bottomLineY = topLineY + buttonHeight + smallMargin;

            Texture2D getDecalIcon()
            {
                if (decalInfo.PaintMode == DecalPaintMode.Paint)
                {
                    return textureData.Preview;
                }
                if (decalInfo.PaintMode == DecalPaintMode.Erase)
                {
                    return maskData.Preview;
                }
                throw new ArgumentException($"unknown DecalPaintMode: {decalInfo.PaintMode}");
            }

            var textureIconX = x + smallMargin;
            var decalIcon = getDecalIcon();
            if (GUI.Button(new Rect(textureIconX, topLineY, iconSize, iconSize), decalIcon))
            {
                setCurrentlyEditedDecal(itemId, instanceID, decalIndex);
            }

            static string getDecalName(DecalInfo decalInfo)
            {
                if (!string.IsNullOrWhiteSpace(decalInfo.Name))
                {
                    return decalInfo.Name;
                }
                if (decalInfo.PaintMode == DecalPaintMode.Paint)
                {
                    return decalInfo.Texture;
                }
                if (decalInfo.PaintMode == DecalPaintMode.Erase)
                {
                    return decalInfo.Mask;
                }
                throw new ArgumentException($"unknown DecalPaintMode: {decalInfo.PaintMode}");
            }

            var labelX = textureIconX + iconSize + smallMargin + 2;
            var decalName = getDecalName(decalInfo);
            GUI.Label(new Rect(labelX, topLineY + 1, 230, iconSize), decalName, CamoEditorStyle.TextureNameStyle);

            var lineX = x + boxWidth - (smallMargin + buttonHeight) * 4;
            if (GUI.Button(new Rect(lineX, bottomLineY, buttonHeight, buttonHeight), CamoEditorStyle.DeleteDecal))
            {
                Plugin.Delete(itemId, decalIndex);
            }
            lineX += buttonHeight + smallMargin;

            if (GUI.Button(new Rect(lineX, bottomLineY, buttonHeight, buttonHeight), CamoEditorStyle.DuplicateDecal))
            {
                var newDecalIndex = Plugin.Duplicate(itemId, decalIndex);
                setCurrentlyEditedDecal(itemId, instanceID, newDecalIndex);
            }
            lineX += buttonHeight + smallMargin;

            if (GUI.Button(new Rect(lineX, bottomLineY, buttonHeight, buttonHeight), CamoEditorStyle.GetVisibilityIcon(decalInfo.IsVisible)))
            {
                Plugin.SwitchIsVisible(itemId, decalIndex, decalInfo);
            }
            lineX += buttonHeight + smallMargin;

            if (GUI.Button(new Rect(lineX, topLineY, buttonHeight, buttonHeight), CamoEditorStyle.MoveDecalLower))
            {
                Plugin.Move(itemId, decalIndex, decalIndex - 1);
            }
            if (GUI.Button(new Rect(lineX, bottomLineY, buttonHeight, buttonHeight), CamoEditorStyle.MoveDecalHigher))
            {
                Plugin.Move(itemId, decalIndex, decalIndex + 1);
            }
        }

        private void DrawColorPickerWindow(int windowID)
        {
            var decalIndex = CurrentlyEditedDecalIndex.Value;
            var (decalInfo, decal) = Plugin.GetDecal(ItemId, InstanceID, decalIndex);

            DrawColor(new Rect(0, 0, colorPickerRect.width, colorPickerRect.height), backgroundColor);

            var hsCircleX = (colorPickerRect.width - hsCircleDiameter) / 2;
            var hsCircleRect = new Rect(hsCircleX, bigMargin, hsCircleDiameter, hsCircleDiameter);

			if (GUI.RepeatButton(hsCircleRect, CamoEditorResources.ColorWheelHSV, CamoEditorStyle.ColorPickerButtonStyle))
            {
				var direction = Event.current.mousePosition - hsCircleRect.center;
				var directionScaled = direction / (hsCircleDiameter * 0.5f);
				var directionClamped = Vector2.ClampMagnitude(directionScaled, 1f);
				var directionFinal = new Vector2(directionClamped.x, -directionClamped.y);
				var angle = Mathf.Atan2(directionFinal.y, directionFinal.x) / (Mathf.PI * 2);
				if (angle < 0)
				{
					angle += 1;
				}

				var hue = angle;
				var saturation = directionClamped.magnitude;

                decalInfo.ColorHSVA.x = hue;
                decalInfo.ColorHSVA.y = saturation;
                ColorTextField.SetValue(decalInfo.ColorHSVA);
                Plugin.ApplyColor(ItemId, decalIndex);
            }

            {
                var sliderWidth = 120 + 70 - 14;

                var labelX = bigMargin;
                var sliderX = labelX + nameWidth + smallMargin - 42 - 70 + 14;
                var y = bigMargin + hsCircleDiameter + bigMargin - 9;

                GUI.Label(new Rect(labelX, y, nameWidth, buttonHeight), "H:", CamoEditorStyle.LabelStyleName);
                var newHue = GUI.HorizontalSlider(new Rect(sliderX, y + 11, sliderWidth, buttonHeight), decalInfo.ColorHSVA.x, 0f, 1f);
                if (newHue != decalInfo.ColorHSVA.x)
                {
                    decalInfo.ColorHSVA.x = newHue;
                    ColorTextField.SetValue(decalInfo.ColorHSVA);
                    Plugin.ApplyColor(ItemId, decalIndex);
                }
                y += buttonHeight + smallMargin;

                GUI.Label(new Rect(labelX, y, nameWidth, buttonHeight), "S:", CamoEditorStyle.LabelStyleName);
                var newSaturation = GUI.HorizontalSlider(new Rect(sliderX, y + 11, sliderWidth, buttonHeight), decalInfo.ColorHSVA.y, 0f, 1f);
                if (newSaturation != decalInfo.ColorHSVA.y)
                {
                    decalInfo.ColorHSVA.y = newSaturation;
                    ColorTextField.SetValue(decalInfo.ColorHSVA);
                    Plugin.ApplyColor(ItemId, decalIndex);
                }
                y += buttonHeight + smallMargin;

                GUI.Label(new Rect(labelX, y, nameWidth, buttonHeight), "V:", CamoEditorStyle.LabelStyleName);
                var newValue = GUI.HorizontalSlider(new Rect(sliderX, y + 11, sliderWidth, buttonHeight), decalInfo.ColorHSVA.z, 0f, 1f);
                if (newValue != decalInfo.ColorHSVA.z)
                {
                    decalInfo.ColorHSVA.z = newValue;
                    ColorTextField.SetValue(decalInfo.ColorHSVA);
                    Plugin.ApplyColor(ItemId, decalIndex);
                }
            }
        }

        private void DrawColorPickerWindowCloseButton(int windowID)
        {
            DrawColor(new Rect(0, 0, openCloseButtonWidth, openCloseButtonHeight), backgroundColor);
            GUI.DrawTexture(openCloseButtonIconRect, CamoEditorResources.OpenedIconColorWheel, ScaleMode.StretchToFill);
            if (GUI.Button(new Rect(0, 0, openCloseButtonWidth, openCloseButtonHeight), GUIContent.none, GUIStyle.none))
            {
                IsColorPickerOpened = false;
            }
        }

        private void DrawColorPickerWindowOpenButton(int windowID)
        {
            DrawColor(new Rect(0, 0, openCloseButtonWidth, openCloseButtonHeight), backgroundColor);
            GUI.DrawTexture(openCloseButtonIconRect, CamoEditorResources.ClosedIconColorWheel, ScaleMode.StretchToFill);
            if (GUI.Button(new Rect(0, 0, openCloseButtonWidth, openCloseButtonHeight), GUIContent.none, GUIStyle.none))
            {
                IsColorPickerOpened = true;
            }
        }

        private void DrawDecalEditUI(int windowID)
        {
            DrawColor(new Rect(0, 0, windowWidth, WindowRect.height), backgroundColor);

            var decalIndex = CurrentlyEditedDecalIndex.Value;
            var (decalInfo, decal) = Plugin.GetDecal(ItemId, InstanceID, decalIndex);

            var x = bigMargin;
            var y = bigMargin;

            DrawDecalEditUI_Header(x, ref y, decalIndex, decalInfo, decal);
            DrawDecalEditUI_Transform(x, ref y, decalIndex, decalInfo, decal);

            DrawColor(new Rect(0, y, windowWidth, smallMargin), separatorColor);
            y += smallMargin + bigMargin;

            if (DecalSettingsToolbar.Length > 1)
            {
                DecalSettingTypeIndex = GUI.Toolbar(new Rect(x, y, boxWidth, buttonHeight), DecalSettingTypeIndex, DecalSettingsToolbar);
                y += buttonHeight + mediumMargin;
            }

            if (decalInfo.PaintMode == DecalPaintMode.Paint)
            {
                if (DecalSettingType == DecalSettingType.Items)
                {
                    DrawDecalEditUI_Items(x, ref y, decalIndex, decalInfo, decal);
                }
                if (DecalSettingType == DecalSettingType.Texture)
                {
                    DrawDecalEditUI_Texture(x, ref y, decalIndex, decalInfo, decal);
                }
                if (DecalSettingType == DecalSettingType.Mask)
                {
                    DrawDecalEditUI_Mask(x, ref y, decalIndex, decalInfo, decal);
                }
            }
            if (decalInfo.PaintMode == DecalPaintMode.Erase)
            {
                if (DecalSettingType == DecalSettingType.Items)
                {
                    DrawDecalEditUI_Items(x, ref y, decalIndex, decalInfo, decal);
                }
                if (DecalSettingType == DecalSettingType.Mask)
                {
                    DrawDecalEditUI_Mask_Erase(x, ref y, decalIndex, decalInfo, decal);
                }
            }

            Tooltip.UpdateTooltipText();

			GUI.DragWindow();
        }

        private void DrawDecalEditUI_Header(int x, ref int y, int decalIndex, DecalInfo decalInfo, Decal decal)
        {
            {
                var lineX = x;
                var buttonsCount = 7;
                var backButtonWidth = boxWidth - (buttonHeight + smallMargin) * buttonsCount;

                if (GUI.Button(new Rect(lineX, y, backButtonWidth, buttonHeight), "Back"))
                {
                    CurrentlyEditedDecalIndex = default;
                    DestroyTransformHandle();
                }
                lineX += backButtonWidth + smallMargin;

                if (decalInfo.PaintMode == DecalPaintMode.Paint)
                {
                    if (GUI.Button(new Rect(lineX, y, buttonHeight, buttonHeight), CamoEditorStyle.CopyPaintData))
                    {
                        CopiedDecalInfo = new(decalInfo.GetCopy());
                    }
                    lineX += buttonHeight + smallMargin;

                    if (GUI.Button(new Rect(lineX, y, buttonHeight, buttonHeight), CamoEditorStyle.PastePaintData))
                    {
                        if (CopiedDecalInfo.Some(out var copiedDecalInfo) && copiedDecalInfo.PaintMode == DecalPaintMode.Paint)
                        {
                            Plugin.ApplyPaintInfo(ItemId, decalIndex, decalInfo, copiedDecalInfo);
                            SyncTransformHandle();
                        }
                    }
                    lineX += buttonHeight + smallMargin;
                }
                if (decalInfo.PaintMode == DecalPaintMode.Erase)
                {
                    if (GUI.Button(new Rect(lineX, y, buttonHeight, buttonHeight), CamoEditorStyle.CopyEraserData))
                    {
                        CopiedDecalInfo = new(decalInfo.GetCopy());
                    }
                    lineX += buttonHeight + smallMargin;

                    if (GUI.Button(new Rect(lineX, y, buttonHeight, buttonHeight), CamoEditorStyle.PasteEraserData))
                    {
                        if (CopiedDecalInfo.Some(out var copiedDecalInfo) && copiedDecalInfo.PaintMode == DecalPaintMode.Erase)
                        {
                            Plugin.ApplyEraserInfo(ItemId, decalIndex, decalInfo, copiedDecalInfo);
                            SyncTransformHandle();
                        }
                    }
                    lineX += buttonHeight + smallMargin;
                }

                if (GUI.Button(new Rect(lineX, y, buttonHeight, buttonHeight), CamoEditorStyle.RandomizeTexture))
                {
                    RandomizeTexture(decalIndex, decalInfo);
                }
                lineX += buttonHeight + smallMargin;

                if (GUI.Button(new Rect(lineX, y, buttonHeight, buttonHeight), CamoEditorStyle.GetStencilTypeIcon(decalInfo.StencilType)))
                {
                    Plugin.SwitchStencilType(ItemId, decalIndex, decalInfo);
                }
                lineX += buttonHeight + smallMargin;

                if (GUI.Button(new Rect(lineX, y, buttonHeight, buttonHeight), CamoEditorStyle.GetOriginModeIcon(decalInfo.OriginMode)))
                {
                    Plugin.SwitchOriginMode(ItemId, decalIndex, decalInfo);
                }
                lineX += buttonHeight + smallMargin;

                if (GUI.Button(new Rect(lineX, y, buttonHeight, buttonHeight), CamoEditorStyle.GetProjectionModeIcon(decalInfo.ProjectionMode)))
                {
                    Plugin.SwitchProjectionMode(ItemId, decalIndex, decalInfo);
                }
                lineX += buttonHeight + smallMargin;

                if (GUI.Button(new Rect(lineX, y, buttonHeight, buttonHeight), CamoEditorStyle.GetMirrorModeIcon(decalInfo.MirrorMode)))
                {
                    Plugin.SwitchMirrorMode(ItemId, decalIndex, decalInfo);
                }
            }
            y += buttonHeight + mediumMargin;


            decalInfo.Name = GUI.TextField(new Rect(x, y, boxWidth, buttonHeight), decalInfo.Name, maxDecalNameLength, CamoEditorStyle.TextFieldStyle);
            if (string.IsNullOrWhiteSpace(decalInfo.Name))
            {
                GUI.Label(new Rect(x + CamoEditorStyle.TextFieldStyle.contentOffset.x + 3, y, boxWidth, buttonHeight), "enter decal name (optional)", CamoEditorStyle.LabelStyleName);
            }
            y += buttonHeight + mediumMargin;
        }

        private void RandomizeTexture(int decalIndex, DecalInfo decalInfo)
        {
            if (decalInfo.PaintMode == DecalPaintMode.Paint)
            {
                var textureData = Plugin.GetTextureData(decalInfo.Texture);
                if (textureData.Type == DecalTextureType.Camo)
                {
                    if (Plugin.GetRandomCamo(true).Some(out var camoTexture) &&
                        Plugin.GetRandomMask(true).Some(out var maskTexture))
                    {
                        // same randomization as bot camos
                        decalInfo.ColorHSVA.w = Random.Range(0.6f, 1f);
                        decalInfo.TextureUV.x = Random.Range(-0.5f, 0.5f);
                        decalInfo.TextureUV.y = Random.Range(-0.5f, 0.5f);
                        decalInfo.TextureAngle = Random.Range(-30, 30);
                        Plugin.ApplyColor(ItemId, decalIndex);
                        Plugin.ApplyTextureUV(ItemId, decalIndex);
                        Plugin.ApplyTextureAngle(ItemId, decalIndex);
                        SelectCamoTexture(camoTexture);
                        SelectMaskTexture(maskTexture);
                    }
                }
                if (textureData.Type == DecalTextureType.Sticker)
                {
                    if (Plugin.GetRandomSticker(true).Some(out var stickerTexture))
                    {
                        SelectStickerTexture(stickerTexture);
                    }
                }
            }
            if (decalInfo.PaintMode == DecalPaintMode.Erase)
            {
                if (Plugin.GetRandomMask(true).Some(out var maskTexture))
                {
                    SelectMaskTexture(maskTexture);
                }
            }
        }

        private void DrawDecalEditUI_Transform(int x, ref int y, int decalIndex, DecalInfo decalInfo, Decal decal)
        {
            if (GUI.Button(new Rect(x, y, buttonHeight, buttonHeight), CamoEditorStyle.DecalLocalPosition))
            {
                SetupTransformHandle(HandleType.Position, decalIndex, decalInfo, decal);
            }
            {
                var valueX = x + buttonHeight + smallMargin + 7;

                GUI.Label(new Rect(valueX, y, longFieldWidth, buttonHeight), Strings.LocalPositionX.Get(decal.DecalTransform.localPosition.x), CamoEditorStyle.LabelStyleName);
                valueX += longFieldWidth + smallMargin;

                GUI.Label(new Rect(valueX, y, longFieldWidth, buttonHeight), Strings.LocalPositionY.Get(decal.DecalTransform.localPosition.y), CamoEditorStyle.LabelStyleName);
                valueX += longFieldWidth + smallMargin;

                GUI.Label(new Rect(valueX, y, longFieldWidth, buttonHeight), Strings.LocalPositionZ.Get(decal.DecalTransform.localPosition.z), CamoEditorStyle.LabelStyleName);
            }
            if (GUI.Button(new Rect(x + boxWidth - thirdBoxWidthButton, y, thirdBoxWidthButton, buttonHeight), "mirror left/right"))
            {
                Plugin.MirrorLeftRight(ItemId, decalIndex, decalInfo);
                SyncTransformHandle();
            }
            y += buttonHeight + smallMargin;


            if (GUI.Button(new Rect(x, y, buttonHeight, buttonHeight), CamoEditorStyle.DecalLocalRotation))
            {
                SetupTransformHandle(HandleType.Rotation, decalIndex, decalInfo, decal);
            }
            {
                var valueX = x + buttonHeight + smallMargin + 7;

                GUI.Label(new Rect(valueX, y, longFieldWidth, buttonHeight), Strings.LocalEulerAnglesX.Get(decal.DecalTransform.localEulerAngles.x), CamoEditorStyle.LabelStyleName);
                valueX += longFieldWidth + smallMargin;

                GUI.Label(new Rect(valueX, y, longFieldWidth, buttonHeight), Strings.LocalEulerAnglesY.Get(decal.DecalTransform.localEulerAngles.y), CamoEditorStyle.LabelStyleName);
                valueX += longFieldWidth + smallMargin;

                GUI.Label(new Rect(valueX, y, longFieldWidth, buttonHeight), Strings.LocalEulerAnglesZ.Get(decal.DecalTransform.localEulerAngles.z), CamoEditorStyle.LabelStyleName);
            }
            if (GUI.Button(new Rect(x + boxWidth - thirdBoxWidthButton, y, sixthBoxWidthButton, buttonHeight), "round"))
            {
                Plugin.RoundLocalEulerAnglesToDegree(ItemId, decalIndex, decalInfo);
                SyncTransformHandle();
            }
            if (GUI.Button(new Rect(x + boxWidth - thirdBoxWidthButton + sixthBoxWidthButton + smallMargin, y, sixthBoxWidthButton, buttonHeight), "-90°Z"))
            {
                Plugin.RotateZ(ItemId, decalIndex, decalInfo, -90);
                SyncTransformHandle();
            }
            y += buttonHeight + smallMargin;

            if (GUI.Button(new Rect(x, y, buttonHeight, buttonHeight), CamoEditorStyle.DecalLocalScale))
            {
                SetupTransformHandle(HandleType.Scale, decalIndex, decalInfo, decal);
            }
            {
                var valueX = x + buttonHeight + smallMargin + 7;

                GUI.Label(new Rect(valueX, y, longFieldWidth, buttonHeight), Strings.LocalScaleX.Get(decal.DecalTransform.localScale.x), CamoEditorStyle.LabelStyleName);
                valueX += longFieldWidth + smallMargin;

                GUI.Label(new Rect(valueX, y, longFieldWidth, buttonHeight), Strings.LocalScaleY.Get(decal.DecalTransform.localScale.y), CamoEditorStyle.LabelStyleName);
                valueX += longFieldWidth + smallMargin;

                GUI.Label(new Rect(valueX, y, longFieldWidth, buttonHeight), Strings.LocalScaleZ.Get(decal.DecalTransform.localScale.z), CamoEditorStyle.LabelStyleName);
            }
            if (GUI.Button(new Rect(x + boxWidth - thirdBoxWidthButton, y, thirdBoxWidthButton, buttonHeight), "fix scale"))
            {
                Plugin.FixScale(ItemId, decalIndex, decalInfo);
                SyncTransformHandle();
            }
            y += buttonHeight + smallMargin;

            {
                var lineX = x;
                if (GUI.Button(new Rect(lineX, y, thirdBoxWidthButton, buttonHeight), "flip horz"))
                {
                    Plugin.FlipHorizontally(ItemId, decalIndex, decalInfo);
                    SyncTransformHandle();
                }
                lineX += thirdBoxWidthButton + smallMargin;

                if (GUI.Button(new Rect(lineX, y, thirdBoxWidthButton, buttonHeight), "flip vert"))
                {
                    Plugin.FlipVertically(ItemId, decalIndex, decalInfo);
                    SyncTransformHandle();
                }
                lineX += thirdBoxWidthButton + smallMargin;

                if (GUI.Button(new Rect(lineX, y, thirdBoxWidthButton, buttonHeight), "flip dir"))
                {
                    Plugin.FlipDirection(ItemId, decalIndex, decalInfo);
                    SyncTransformHandle();
                }
            }
            y += buttonHeight + bigMargin;
        }

        private void DrawDecalEditUI_Items(int x, ref int y, int decalIndex, DecalInfo decalInfo, Decal decal)
        {
            if (DecalsHost is not WeaponDecalsHost weaponDecalsHost)
            {
                return;
            }
            if (!RendererPaths.Some(out var rendererPaths))
            {
                return;
            }

            {
                if (GUI.Button(new Rect(x, y, halfBoxWidthButton, buttonHeight), "Enable All"))
                {
                    Plugin.AddAllIncludedPaths(ItemId, decalIndex, decalInfo);
                }
                if (GUI.Button(new Rect(x + halfBoxWidthButton + smallMargin, y, halfBoxWidthButton, buttonHeight), "Disable All"))
                {
                    Plugin.ClearIncludedPaths(ItemId, decalIndex, decalInfo);
                }
                y += buttonHeight + mediumMargin;
            }

            var decalsY = y;

            var (totalHeight, visibleHeight) = CalculateScrollViewTotalAndVisibleHeight(rendererPaths.Count, maxItemsVisible, buttonHeight, smallMargin);
            var totalRect = new Rect(x, decalsY, boxWidth, totalHeight);
            var visibleRect = new Rect(x, decalsY, boxWidth + 16, visibleHeight);

            ItemsScrollPosition.y = DrawScrollBar(x + boxWidth + 3, decalsY, totalHeight, visibleHeight, ItemsScrollPosition.y, CamoEditorStyle);
            ItemsScrollPosition = GUI.BeginScrollView(visibleRect, ItemsScrollPosition, totalRect, GUIStyle.none, GUIStyle.none);

            foreach (var rendererPath in rendererPaths)
            {
                var buttonBackgroundColor = decalInfo.IsPathIncluded(rendererPath.FullPath) ? colorIncludedPath : colorExcludedPath;
                var previousBackgroundColor = GUI.backgroundColor;

                DrawOlderRelativesDownIcons(x, y, rendererPath);
                DrawSiblingsDownIcon(x, y, rendererPath);

                var offset = rendererPath.Depth * bigMargin;

                GUI.backgroundColor = buttonBackgroundColor;
                if (GUI.Button(new Rect(x + offset, y, boxWidth - offset, buttonHeight), rendererPath.ShortPath, CamoEditorStyle.DirectoryButtonStyle))
                {
                    Plugin.ToggleIncludedPath(ItemId, decalIndex, decalInfo, rendererPath.FullPath, rendererPaths);
                }
                GUI.backgroundColor = previousBackgroundColor;
                y += buttonHeight + smallMargin;
            }
            y += visibleHeight + bigMargin;

            GUI.EndScrollView();
        }

        private void DrawSiblingsDownIcon(int x, int y, in WeaponDecalsHost.RendererPath path)
        {
            if (path.Depth == 0)
            {
                return;
            }

            var offset = (path.Depth - 1) * bigMargin;

            DrawColor(new Rect(x + offset, y + 15, 10, 3), colorHierarchy);

            if (path.HasSiblingsDown)
            {
                DrawColor(new Rect(x + offset, y, 3, buttonHeight + smallMargin), colorHierarchy);
            }
            else
            {
                DrawColor(new Rect(x + offset, y, 3, 15 + 3), colorHierarchy);
            }
        }

        private void DrawOlderRelativesDownIcons(int x, int y, in WeaponDecalsHost.RendererPath path)
        {
            if (path.Depth == 0)
            {
                return;
            }

            foreach (var depth in path.OlderRelativesDown)
            {
                var offset = (depth - 1) * bigMargin;
                DrawColor(new Rect(x + offset, y, 3, buttonHeight + smallMargin), colorHierarchy);
            }
        }

        private void DrawDecalEditUI_Texture(int x, ref int y, int decalIndex, DecalInfo decalInfo, Decal decal)
        {
            var textureData = Plugin.GetTextureData(decalInfo.Texture);

            if (GUI.Button(new Rect(x, y, buttonHeight, buttonHeight), CamoEditorStyle.TextureUVOffset))
            {
                SetupTransformHandle(HandleType.TextureOffset, decalIndex, decalInfo, decal);
            }
            {
                var valueX = x + buttonHeight + smallMargin + 7;

                GUI.Label(new Rect(valueX, y, longFieldWidth, buttonHeight), Strings.TextureUVx.Get(decalInfo.TextureUV.x), CamoEditorStyle.LabelStyleName);
                valueX += longFieldWidth + smallMargin;

                GUI.Label(new Rect(valueX, y, longFieldWidth, buttonHeight), Strings.TextureUVy.Get(decalInfo.TextureUV.y), CamoEditorStyle.LabelStyleName);
            }
            if (GUI.Button(new Rect(x + boxWidth - halfBoxWidthButton, y, fourthBoxWidthButton, buttonHeight), "reset"))
            {
                Plugin.ResetTextureUVOffset(ItemId, decalIndex, decalInfo);
                SyncTransformHandle();
            }
            y += buttonHeight + smallMargin;

            if (GUI.Button(new Rect(x, y, buttonHeight, buttonHeight), CamoEditorStyle.TextureUVAngle))
            {
                SetupTransformHandle(HandleType.TextureAngle, decalIndex, decalInfo, decal);
            }
            {
                var valueX = x + buttonHeight + smallMargin + 7;

                GUI.Label(new Rect(valueX, y, longFieldWidth, buttonHeight), Strings.TextureAngle.Get(decalInfo.TextureAngle), CamoEditorStyle.LabelStyleName);
            }
            if (GUI.Button(new Rect(x + boxWidth - halfBoxWidthButton, y, fourthBoxWidthButton, buttonHeight), "reset"))
            {
                Plugin.ResetTextureAngle(ItemId, decalIndex, decalInfo);
                SyncTransformHandle();
            }
            y += buttonHeight + smallMargin;

            if (GUI.Button(new Rect(x, y, buttonHeight, buttonHeight), CamoEditorStyle.TextureUVTiling))
            {
                SetupTransformHandle(HandleType.TextureTiling, decalIndex, decalInfo, decal);
            }
            {
                var valueX = x + buttonHeight + smallMargin + 7;

                GUI.Label(new Rect(valueX, y, longFieldWidth, buttonHeight), Strings.TextureUVz.Get(decalInfo.TextureUV.z), CamoEditorStyle.LabelStyleName);
                valueX += longFieldWidth + smallMargin;

                GUI.Label(new Rect(valueX, y, longFieldWidth, buttonHeight), Strings.TextureUVw.Get(decalInfo.TextureUV.w), CamoEditorStyle.LabelStyleName);
            }
            {
                var valueX = x + boxWidth - halfBoxWidthButton;
                if (GUI.Button(new Rect(valueX, y, fourthBoxWidthButton, buttonHeight), "reset"))
                {
                    Plugin.ResetTextureUVScale(ItemId, decalIndex, decalInfo);
                    SyncTransformHandle();
                }
                valueX += fourthBoxWidthButton + smallMargin;

                if (GUI.Button(new Rect(valueX, y, fourthBoxWidthButton, buttonHeight), "fix UV"))
                {
                    Plugin.FixTextureUV(ItemId, decalIndex, decalInfo);
                    SyncTransformHandle();
                }
            }
            y += buttonHeight + mediumMargin;

            {
                var colorButtonRect = new Rect(x, y, buttonHeight, buttonHeight);

                DrawColor(colorButtonRect, decalInfo.ColorHSVA.HSVAtoRGBA().WithAlpha(1f));
                if (GUI.Button(colorButtonRect, GUIContent.none, GUIStyle.none))
                {
                    IsColorPickerOpened = !IsColorPickerOpened;
                }

                var valueX = x + buttonHeight + smallMargin + 7;

                GUI.Label(new Rect(valueX, y, longFieldWidth, buttonHeight), Strings.ColorH.Get(decalInfo.ColorHSVA.x), CamoEditorStyle.LabelStyleName);
                valueX += longFieldWidth + smallMargin;

                GUI.Label(new Rect(valueX, y, longFieldWidth, buttonHeight), Strings.ColorS.Get(decalInfo.ColorHSVA.y), CamoEditorStyle.LabelStyleName);
                valueX += longFieldWidth + smallMargin;

                GUI.Label(new Rect(valueX, y, longFieldWidth, buttonHeight), Strings.ColorV.Get(decalInfo.ColorHSVA.z), CamoEditorStyle.LabelStyleName);
                valueX += longFieldWidth + smallMargin;

                {
                    var textFieldX = x + boxWidth - fourthBoxWidthButton;
                    GUI.Label(new Rect(textFieldX - 39, y, longFieldWidth, buttonHeight), "RGB:", CamoEditorStyle.LabelStyleName);

                    if (DrawTextField(textFieldX, y, ref ColorTextField, CamoEditorStyle.RGBHexTextFieldStyle).Some(out var newColor))
                    {
                        decalInfo.ColorHSVA = newColor.WithAlpha(decalInfo.ColorHSVA.w);
                        Plugin.ApplyColor(ItemId, decalIndex);
                    }
                }
            }
            y += buttonHeight + bigMargin;


            {
                var sliderWidth = 212;

                var labelX = x;
                var sliderX = labelX + nameWidth + smallMargin - 42;
                var valueX = sliderX + sliderWidth + smallMargin;

                var opacityY = y;
                var maxAngleY = opacityY + buttonHeight + smallMargin;


                GUI.Label(new Rect(labelX, opacityY, nameWidth, buttonHeight), "Opacity:", CamoEditorStyle.LabelStyleName);
                var newAlpha = GUI.HorizontalSlider(new Rect(sliderX, opacityY + 11, sliderWidth, buttonHeight), decalInfo.ColorHSVA.w, 0f, 1f);
                if (newAlpha != decalInfo.ColorHSVA.w)
                {
                    decalInfo.ColorHSVA.w = newAlpha;
                    Plugin.ApplyColor(ItemId, decalIndex);
                }
                GUI.Label(new Rect(valueX, opacityY, longFieldWidth, buttonHeight), Strings.ColorA.Get(decalInfo.ColorHSVA.w), CamoEditorStyle.LabelStyleValue);


                GUI.Label(new Rect(labelX, maxAngleY, nameWidth, buttonHeight), "Max Angle:", CamoEditorStyle.LabelStyleName);
                var newMaxAngle = GUI.HorizontalSlider(new Rect(sliderX, maxAngleY + 11, sliderWidth, buttonHeight), decalInfo.MaxAngle, -0.1f, 1.1f);
                if (newMaxAngle != decalInfo.MaxAngle)
                {
                    decalInfo.MaxAngle = newMaxAngle;
                    Plugin.ApplyMaxAngle(ItemId, decalIndex);
                }
                GUI.Label(new Rect(valueX, maxAngleY, longFieldWidth, buttonHeight), Strings.MaxAngle.Get(decalInfo.MaxAngle), CamoEditorStyle.LabelStyleValue);


                y = maxAngleY + buttonHeight + bigMargin;
            }

            {
                GUI.Button(new Rect(x, y, iconSize, iconSize), textureData.Preview);

                var labelX = x + iconSize + smallMargin + 12;
                GUI.Label(new Rect(labelX, y + 1, 256, buttonHeight), decalInfo.Texture, CamoEditorStyle.TextureNameStyle);

                y += iconSize + bigMargin;
            }

            DrawColor(new Rect(0, y, windowWidth, smallMargin), separatorColor);
            y += smallMargin + bigMargin;

            DecalTypeMenuIndex = GUI.Toolbar(new Rect(x, y, boxWidth, buttonHeight), DecalTypeMenuIndex, DecalTypesToolbar);
            y += buttonHeight + smallMargin;

            if (DecalTypeMenu == DecalTextureType.Camo)
            {
                CamosWindow.DrawAllTextures(x, y);
            }
            if (DecalTypeMenu == DecalTextureType.Sticker)
            {
                StickersWindow.DrawAllTextures(x, y);
            }
        }

        private void DrawDecalEditUI_Mask(int x, ref int y, int decalIndex, DecalInfo decalInfo, Decal decal)
        {
            var maskData = Plugin.GetTextureData(decalInfo.Mask);

            if (GUI.Button(new Rect(x, y, buttonHeight, buttonHeight), CamoEditorStyle.MaskUVOffset))
            {
                SetupTransformHandle(HandleType.MaskOffset, decalIndex, decalInfo, decal);
            }
            {
                var valueX = x + buttonHeight + smallMargin + 7;

                GUI.Label(new Rect(valueX, y, longFieldWidth, buttonHeight), Strings.MaskUVx.Get(decalInfo.MaskUV.x), CamoEditorStyle.LabelStyleName);
                valueX += longFieldWidth + smallMargin;

                GUI.Label(new Rect(valueX, y, longFieldWidth, buttonHeight), Strings.MaskUVy.Get(decalInfo.MaskUV.y), CamoEditorStyle.LabelStyleName);
            }
            if (GUI.Button(new Rect(x + boxWidth - halfBoxWidthButton, y, fourthBoxWidthButton, buttonHeight), "reset"))
            {
                Plugin.ResetMaskUVOffset(ItemId, decalIndex, decalInfo);
                SyncTransformHandle();
            }
            y += buttonHeight + smallMargin;

            if (GUI.Button(new Rect(x, y, buttonHeight, buttonHeight), CamoEditorStyle.MaskUVAngle))
            {
                SetupTransformHandle(HandleType.MaskAngle, decalIndex, decalInfo, decal);
            }
            {
                var valueX = x + buttonHeight + smallMargin + 7;

                GUI.Label(new Rect(valueX, y, longFieldWidth, buttonHeight), Strings.MaskAngle.Get(decalInfo.MaskAngle), CamoEditorStyle.LabelStyleName);
            }
            if (GUI.Button(new Rect(x + boxWidth - halfBoxWidthButton, y, fourthBoxWidthButton, buttonHeight), "reset"))
            {
                Plugin.ResetMaskAngle(ItemId, decalIndex, decalInfo);
                SyncTransformHandle();
            }
            y += buttonHeight + smallMargin;

            if (GUI.Button(new Rect(x, y, buttonHeight, buttonHeight), CamoEditorStyle.MaskUVTiling))
            {
                SetupTransformHandle(HandleType.MaskTiling, decalIndex, decalInfo, decal);
            }
            {
                var valueX = x + buttonHeight + smallMargin + 7;

                GUI.Label(new Rect(valueX, y, longFieldWidth, buttonHeight), Strings.MaskUVz.Get(decalInfo.MaskUV.z), CamoEditorStyle.LabelStyleName);
                valueX += longFieldWidth + smallMargin;

                GUI.Label(new Rect(valueX, y, longFieldWidth, buttonHeight), Strings.MaskUVw.Get(decalInfo.MaskUV.w), CamoEditorStyle.LabelStyleName);
            }
            {
                var valueX = x + boxWidth - halfBoxWidthButton;
                if (GUI.Button(new Rect(valueX, y, fourthBoxWidthButton, buttonHeight), "reset"))
                {
                    Plugin.ResetMaskUVScale(ItemId, decalIndex, decalInfo);
                    SyncTransformHandle();
                }
            }
            y += buttonHeight + mediumMargin;

            {
                GUI.Button(new Rect(x, y, iconSize, iconSize), maskData.Preview);

                var labelX = x + iconSize + smallMargin + 12;
                GUI.Label(new Rect(labelX, y + 1, 256, buttonHeight), decalInfo.Mask, CamoEditorStyle.TextureNameStyle);

                y += iconSize + bigMargin;
            }

            DrawColor(new Rect(0, y, windowWidth, smallMargin), separatorColor);
            y += smallMargin + bigMargin;

            MasksWindow.DrawAllTextures(x, y);
        }

        private void DrawDecalEditUI_Mask_Erase(int x, ref int y, int decalIndex, DecalInfo decalInfo, Decal decal)
        {
            var maskData = Plugin.GetTextureData(decalInfo.Mask);

            if (GUI.Button(new Rect(x, y, buttonHeight, buttonHeight), CamoEditorStyle.MaskUVOffset))
            {
                SetupTransformHandle(HandleType.MaskOffset, decalIndex, decalInfo, decal);
            }
            {
                var valueX = x + buttonHeight + smallMargin + 7;

                GUI.Label(new Rect(valueX, y, longFieldWidth, buttonHeight), Strings.MaskUVx.Get(decalInfo.MaskUV.x), CamoEditorStyle.LabelStyleName);
                valueX += longFieldWidth + smallMargin;

                GUI.Label(new Rect(valueX, y, longFieldWidth, buttonHeight), Strings.MaskUVy.Get(decalInfo.MaskUV.y), CamoEditorStyle.LabelStyleName);
            }
            if (GUI.Button(new Rect(x + boxWidth - halfBoxWidthButton, y, fourthBoxWidthButton, buttonHeight), "reset"))
            {
                Plugin.ResetMaskUVOffset(ItemId, decalIndex, decalInfo);
                SyncTransformHandle();
            }
            y += buttonHeight + smallMargin;

            if (GUI.Button(new Rect(x, y, buttonHeight, buttonHeight), CamoEditorStyle.MaskUVAngle))
            {
                SetupTransformHandle(HandleType.MaskAngle, decalIndex, decalInfo, decal);
            }
            {
                var valueX = x + buttonHeight + smallMargin + 7;

                GUI.Label(new Rect(valueX, y, longFieldWidth, buttonHeight), Strings.MaskAngle.Get(decalInfo.MaskAngle), CamoEditorStyle.LabelStyleName);
            }
            if (GUI.Button(new Rect(x + boxWidth - halfBoxWidthButton, y, fourthBoxWidthButton, buttonHeight), "reset"))
            {
                Plugin.ResetMaskAngle(ItemId, decalIndex, decalInfo);
                SyncTransformHandle();
            }
            y += buttonHeight + smallMargin;

            if (GUI.Button(new Rect(x, y, buttonHeight, buttonHeight), CamoEditorStyle.MaskUVTiling))
            {
                SetupTransformHandle(HandleType.MaskTiling, decalIndex, decalInfo, decal);
            }
            {
                var valueX = x + buttonHeight + smallMargin + 7;

                GUI.Label(new Rect(valueX, y, longFieldWidth, buttonHeight), Strings.MaskUVz.Get(decalInfo.MaskUV.z), CamoEditorStyle.LabelStyleName);
                valueX += longFieldWidth + smallMargin;

                GUI.Label(new Rect(valueX, y, longFieldWidth, buttonHeight), Strings.MaskUVw.Get(decalInfo.MaskUV.w), CamoEditorStyle.LabelStyleName);
            }
            {
                var valueX = x + boxWidth - halfBoxWidthButton;
                if (GUI.Button(new Rect(valueX, y, fourthBoxWidthButton, buttonHeight), "reset"))
                {
                    Plugin.ResetMaskUVScale(ItemId, decalIndex, decalInfo);
                    SyncTransformHandle();
                }
            }
            y += buttonHeight + bigMargin;

            {
                var sliderWidth = 212;

                var labelX = x;
                var sliderX = labelX + nameWidth + smallMargin - 42;
                var valueX = sliderX + sliderWidth + smallMargin;

                GUI.Label(new Rect(labelX, y, nameWidth, buttonHeight), "Max Alpha:", CamoEditorStyle.LabelStyleName);
                var newMaxAngle = GUI.HorizontalSlider(new Rect(sliderX, y + 11, sliderWidth, buttonHeight), decalInfo.MaxAngle, 0f, 1f);
                if (newMaxAngle != decalInfo.MaxAngle)
                {
                    decalInfo.MaxAngle = newMaxAngle;
                    Plugin.ApplyMaxAngle(ItemId, decalIndex);
                }
                GUI.Label(new Rect(valueX, y, longFieldWidth, buttonHeight), Strings.MaxAngle.Get(decalInfo.MaxAngle), CamoEditorStyle.LabelStyleValue);

                y += buttonHeight + bigMargin;
            }

            {
                GUI.Button(new Rect(x, y, iconSize, iconSize), maskData.Preview);

                var labelX = x + iconSize + smallMargin + 12;
                GUI.Label(new Rect(labelX, y + 1, 256, buttonHeight), decalInfo.Mask, CamoEditorStyle.TextureNameStyle);

                y += iconSize + bigMargin;
            }

            DrawColor(new Rect(0, y, windowWidth, smallMargin), separatorColor);
            y += smallMargin + bigMargin;

            EraseMasksWindow.DrawAllTextures(x, y);
        }

        public void SetupTransformHandle(HandleType handleType)
        {
            if (CurrentlyEditedDecalIndex.Some(out var decalIndex))
            {
                var (decalInfo, decal) = Plugin.GetDecal(ItemId, InstanceID, decalIndex);
                SetupTransformHandle(handleType, decalIndex, decalInfo, decal);
            }
        }

        private void SetupTransformHandle(HandleType handleType, int decalIndex, DecalInfo decalInfo, Decal decal)
        {
            if (TransformHandle)
            {
                ForceOnEndedDraggingHandle();
                DestroyTransformHandle();
            }

            var handle = CreateTransformHandle(handleType, decalIndex, decalInfo, decal);
            var cameraProvider = new DefaultCameraProvider(Camera);
            TransformHandle = RuntimeTransformHandle.Create(handle, decal.DecalRoot, cameraProvider, 1 << LayersMaskController.WeaponPreview);
			TransformTools.SetLayersRecursively(TransformHandle.gameObject, LayersMaskController.WeaponPreview);
        }

        public ITransformHandle CreateTransformHandle(HandleType handleType, int decalIndex, DecalInfo decalInfo, Decal decal)
        {
     		if (handleType == HandleType.Position)
			{
                return new PositionHandle(Plugin, ItemId, decalIndex, decalInfo, decal, CamoEditorResources);
			}
			if (handleType == HandleType.Rotation)
			{
                return new RotationHandle(Plugin, ItemId, decalIndex, decalInfo, decal, CamoEditorResources);
			}
			if (handleType == HandleType.Scale)
			{
                return new ScaleHandle(Plugin, ItemId, decalIndex, decalInfo, decal, CamoEditorResources);
			}
            if (handleType == HandleType.TextureOffset)
            {
                return new TextureOffsetHandle(Plugin, ItemId, decalIndex, decalInfo, decal, CamoEditorResources);
            }
            if (handleType == HandleType.TextureAngle)
            {
                return new TextureAngleHandle(Plugin, ItemId, decalIndex, decalInfo, decal, CamoEditorResources);
            }
            if (handleType == HandleType.TextureTiling)
            {
                return new TextureTilingHandle(Plugin, ItemId, decalIndex, decalInfo, decal, CamoEditorResources);
            }
            if (handleType == HandleType.MaskOffset)
            {
                return new MaskOffsetHandle(Plugin, ItemId, decalIndex, decalInfo, decal, CamoEditorResources);
            }
            if (handleType == HandleType.MaskAngle)
            {
                return new MaskAngleHandle(Plugin, ItemId, decalIndex, decalInfo, decal, CamoEditorResources);
            }
            if (handleType == HandleType.MaskTiling)
            {
                return new MaskTilingHandle(Plugin, ItemId, decalIndex, decalInfo, decal, CamoEditorResources);
            }

            throw new ArgumentException($"unknown handleType: {handleType}");
        }

        private void SyncTransformHandle()
        {
            if (TransformHandle)
            {
                TransformHandle.ResetHandleTransform();
            }
        }

        public void ForceOnEndedDraggingHandle()
        {
            if (TransformHandle && TransformHandle.IsDragging)
            {
                TransformHandle.InvokeOnInteractionEnd();
            }
        }

        private void DestroyTransformHandle()
        {
            if (TransformHandle)
            {
                GameObject.Destroy(TransformHandle.gameObject);
            }
        }

        private void SelectCamoTexture(string textureName)
        {
            var decalIndex = CurrentlyEditedDecalIndex.Value;
            var (decalInfo, decal) = Plugin.GetDecal(ItemId, InstanceID, decalIndex);
            if (decalInfo.Texture != textureName)
            {
                Plugin.ChangeTexture(ItemId, decalIndex, decalInfo, textureName);
                Plugin.FixTextureUV(ItemId, decalIndex, decalInfo);
                SyncTransformHandle();
            }
        }

        private void SelectStickerTexture(string textureName)
        {
            var decalIndex = CurrentlyEditedDecalIndex.Value;
            var (decalInfo, decal) = Plugin.GetDecal(ItemId, InstanceID, decalIndex);
            if (decalInfo.Texture != textureName)
            {
                Plugin.ChangeTexture(ItemId, decalIndex, decalInfo, textureName);
                Plugin.FixScale(ItemId, decalIndex, decalInfo);
                SyncTransformHandle();
            }
        }

        private void SelectMaskTexture(string textureName)
        {
            var decalIndex = CurrentlyEditedDecalIndex.Value;
            var (decalInfo, decal) = Plugin.GetDecal(ItemId, InstanceID, decalIndex);
            if (decalInfo.Mask != textureName)
            {
                Plugin.ChangeMask(ItemId, decalIndex, decalInfo, textureName);
            }
        }

        public void Destroy()
        {
            if (RuntimeGizmos)
            {
                GameObject.Destroy(RuntimeGizmos);
            }

            DestroyTransformHandle();
        }

        public static int DivideIntCeil(int left, int right)
        {
            return (left + right - 1) / right;
        }

        public static int DivideIntRound(int left, int right)
        {
            return (left + right / 2) / right;
        }

        public static (int totalHeight, int visibleHeight) CalculateScrollViewTotalAndVisibleHeight(int totalCount, int maxCount, int itemHeight, int separatorHeight)
        {
            var totalHeight = totalCount * (itemHeight + separatorHeight) - separatorHeight;
            if (totalCount > maxCount)
            {
                var visibleHeight = maxCount * (itemHeight + separatorHeight) - separatorHeight;
                return (totalHeight, visibleHeight);
            }
            else
            {
                return (totalHeight, totalHeight);
            }
        }

        public delegate float ScrollerDelegate(Rect position, float value, float size, float leftValue, float rightValue, GUIStyle slider, GUIStyle thumb, GUIStyle leftButton, GUIStyle rightButton, bool horiz);
        public static readonly ScrollerDelegate Scroller = AccessTools.MethodDelegate<ScrollerDelegate>(AccessTools.Method(typeof(GUI), "Scroller"));

        public static float DrawScrollBar(int x, int y, int totalHeight, int visibleHeight, float scrollPosition, CamoEditorStyle camoEditorStyle)
        {
            if (totalHeight > visibleHeight)
            {
                return Scroller.Invoke(new Rect(x, y, scrollBarWidth, visibleHeight), scrollPosition, visibleHeight, 0, totalHeight, camoEditorStyle.VerticalScrollbarSliderStyle, camoEditorStyle.VerticalScrollbarThumbStyle, GUIStyle.none, GUIStyle.none, false);
            }
            return scrollPosition;
        }

        public static Option<T> DrawTextField<T>(int x, int y, ref WeaponCamoAndStickers.TextField<T> textField, GUIStyle textFieldStyle) where T : IEquatable<T>
        {
            var previousBackgroundColor = GUI.backgroundColor;
            var buttonBackgroundColor = textField.IsValid ? previousBackgroundColor : Color.red;

            GUI.backgroundColor = buttonBackgroundColor;
            var newValueString = GUI.TextField(new Rect(x, y, fourthBoxWidthButton, buttonHeight), textField.Value, textField.MaxInputLength, textFieldStyle);
            GUI.backgroundColor = previousBackgroundColor;

            if (textField.TrySetValue(newValueString, out var newValueOption) && newValueOption.Some(out var newValue))
            {
                return new(newValue);
            }

            return default;
        }

        public void DrawDecalProjectionBox()
        {
            if (CurrentlyEditedDecalIndex.Some(out var currentlyEditedDecalIndex) && RuntimeGizmos)
            {
                var (decalInfo, decal) = Plugin.GetDecal(ItemId, InstanceID, currentlyEditedDecalIndex);
                DrawDecalProjectionBox(RuntimeGizmos, decalInfo, decal);
            }
        }

        public static void DrawDecalProjectionBox(RuntimeGizmos runtimeGizmos, DecalInfo decalInfo, Decal decal)
        {
			switch (decalInfo.MirrorMode)
			{
				case DecalMirrorMode.Disabled:
				{
					DrawDecal(decal, decalInfo.OriginMode, runtimeGizmos);
					break;
				}
				case DecalMirrorMode.Enabled:
				{
					DrawDecal(decal, decalInfo.OriginMode, runtimeGizmos);
					DrawDecalMirrored(decal, decalInfo.OriginMode, runtimeGizmos);
					break;
				}
				case DecalMirrorMode.EnabledNoFlip:
				{
					DrawDecal(decal, decalInfo.OriginMode, runtimeGizmos);
					DrawDecalMirrored(decal, decalInfo.OriginMode, runtimeGizmos);
					break;
				}
			}
        }

		private static void DrawDecal(Decal decal, DecalOriginMode originMode, RuntimeGizmos runtimeGizmos)
		{
			DrawDecal(decal.DecalTransform.localToWorldMatrix, originMode, runtimeGizmos);
		}

		private static void DrawDecalMirrored(Decal decal, DecalOriginMode originMode, RuntimeGizmos runtimeGizmos)
		{
			var localPosition = decal.DecalTransform.localPosition;
			var localRotation = decal.DecalTransform.localRotation;
			var localScale = decal.DecalTransform.localScale;

            // horizontal flip is irrelevant in wireframe
			Plugin.MirrorLeftRight(ref localPosition, ref localRotation, ref localScale);

			var localMatrix = Matrix4x4.TRS(localPosition, localRotation, localScale);
			var localToWorldMatrix = decal.DecalRoot.localToWorldMatrix * localMatrix;

			DrawDecal(localToWorldMatrix, originMode, runtimeGizmos);
		}

        private static void DrawDecal(in Matrix4x4 localToWorldMatrix, DecalOriginMode originMode, RuntimeGizmos runtimeGizmos)
        {
            if (originMode == DecalOriginMode.Center)
            {
                runtimeGizmos.Cubes.Add(localToWorldMatrix);
            }
            if (originMode == DecalOriginMode.Face)
            {
    			var offset = new Vector3(0, -0.5f, 0);
    			var resultMatrix = localToWorldMatrix * Matrix4x4.Translate(offset);
                runtimeGizmos.Cubes.Add(resultMatrix);
            }
        }
    }

    public class PresetsWindow
    {
        public CamoEditorResources CamoEditorResources;
        public CamoEditorStyle CamoEditorStyle;
        public TextField<string> textField = new(v => v, TryParsePresetName, maxPresetNameLength);
        public Vector2 presetsScrollPosition;
        public int MaxPresetsVisible;

        public Action<string> SavePreset;
        public Action<string> SwitchToPreset;
        public Action<string> DeletePreset;

        public PresetsWindow(CamoEditorResources camoEditorResources, CamoEditorStyle camoEditorStyle)
        {
            CamoEditorResources = camoEditorResources;
            CamoEditorStyle = camoEditorStyle;
        }

        public static Option<string> TryParsePresetName(string presetName)
        {
            if (SafeIO.IsValidFileName(presetName))
            {
                return new(presetName);
            }

            return default;
        }

        public void DrawPresetNameTextField(ref int x, ref int y)
        {
            // save button turns green only if there is valid input,
            // text field goes red only if there is actual invalid input, stays default if no input
            var previousBackgroundColor = GUI.backgroundColor;
            var hasInvalidInput = !string.IsNullOrWhiteSpace(textField.Value) && !textField.IsValid;
            var buttonBackgroundColor = hasInvalidInput ? Color.red : previousBackgroundColor;

            GUI.backgroundColor = buttonBackgroundColor;
            var presetButtonWidth = boxWidth - buttonHeight - smallMargin;
            var newPresetName = GUI.TextField(new Rect(x, y, presetButtonWidth, buttonHeight), textField.Value, maxPresetNameLength, CamoEditorStyle.TextFieldStyle);
            GUI.backgroundColor = previousBackgroundColor;

            textField.TrySetValue(newPresetName, out _);
            if (string.IsNullOrWhiteSpace(textField.Value))
            {
                GUI.Label(new Rect(x + CamoEditorStyle.TextFieldStyle.contentOffset.x + 3, y, presetButtonWidth, buttonHeight), "enter new preset name", CamoEditorStyle.LabelStyleName);
            }

            var saveX = x + boxWidth - buttonHeight;
            var saveIcon = textField.IsValid ? CamoEditorResources.SaveIcon : CamoEditorResources.SaveErrorIcon;
            if (GUI.Button(new Rect(saveX, y, buttonHeight, buttonHeight), saveIcon))
            {
                if (textField.IsValid)
                {
                    SavePreset(textField.Value);
                }
            }
            y += buttonHeight + mediumMargin;
        }

        public void DrawPresets<T>(ref int x, ref int y, Dictionary<string, T>.KeyCollection presetNames)
        {
            var presetButtonWidth = boxWidth - buttonHeight - smallMargin;

            var presetsCount = presetNames.Count;
            if (presetsCount > 0)
            {
                var decalsY = y;

                var (totalHeight, visibleHeight) = CamoEditor.CalculateScrollViewTotalAndVisibleHeight(presetsCount, MaxPresetsVisible, buttonHeight, smallMargin);
                var totalRect = new Rect(x, decalsY, boxWidth, totalHeight);
                var visibleRect = new Rect(x, decalsY, boxWidth + 16, visibleHeight);

                presetsScrollPosition.y = CamoEditor.DrawScrollBar(x + boxWidth + 3, decalsY, totalHeight, visibleHeight, presetsScrollPosition.y, CamoEditorStyle);
                presetsScrollPosition = GUI.BeginScrollView(visibleRect, presetsScrollPosition, totalRect, GUIStyle.none, GUIStyle.none);

                Option<string> deletedPresetNameOption = default;
                foreach (var presetName in presetNames)
                {
                    if (GUI.Button(new Rect(x, decalsY, presetButtonWidth, buttonHeight), presetName))
                    {
                        textField.SetValue(presetName);
                        SwitchToPreset(presetName);
                    }
                    if (GUI.Button(new Rect(x + presetButtonWidth + smallMargin, decalsY, buttonHeight, buttonHeight), CamoEditorResources.DeleteIcon))
                    {
                        // theres no way user will click on multiple buttons in one frame, right?
                        deletedPresetNameOption = new(presetName);
                    }
                    decalsY += buttonHeight + smallMargin;
                }
                if (deletedPresetNameOption.Some(out var deletedPresetName))
                {
                    DeletePreset(deletedPresetName);
                }
                y += visibleHeight + bigMargin;

                GUI.EndScrollView();
            }
            else
            {
                GUI.Label(new Rect(x, y, boxWidth, buttonHeight), "No Presets Available", CamoEditorStyle.LabelStyleValue);
                y += buttonHeight + bigMargin;
            }
        }
    }

    public class TexturesWindow
    {
        public CamoEditorResources CamoEditorResources;
        public CamoEditorStyle CamoEditorStyle;
        public TexturesDirectory TexturesDirectory;
        public Vector2 ScrollPosition;
        public int MaxVisibleHeight;

        public Func<string, DecalTextureData> GetTextureData;
        public Func<string, bool> IsFavouriteTexture;
        public Action<string> SelectTexture;
        public Action<string> ToggleFavouriteTexture;

        public TexturesWindow(DecalTextureType textureType, Plugin plugin, CamoEditorResources camoEditorResources, CamoEditorStyle camoEditorStyle)
        {
            CamoEditorResources = camoEditorResources;
            CamoEditorStyle = camoEditorStyle;
            TexturesDirectory = plugin.GetTexturesDirectory(textureType);
            GetTextureData = plugin.GetTextureData;
            IsFavouriteTexture = plugin.IsFavouriteTexture;
            ToggleFavouriteTexture = plugin.ToggleFavouriteTexture;
        }

        public void DrawAllTextures(int x, int y)
        {
            var (totalHeight, visibleHeight) = CamoEditor.CalculateTexturesDirectoryHeight(TexturesDirectory, MaxVisibleHeight);
            var totalRect = new Rect(x, y, boxWidth, totalHeight);
            var visibleRect = new Rect(x, y, boxWidth + 16, visibleHeight);
            var visibleRectInner = new Rect(x, y + ScrollPosition.y, boxWidth, visibleHeight);

            ScrollPosition.y = CamoEditor.DrawScrollBar(x + boxWidth + 3, y, totalHeight, visibleHeight, ScrollPosition.y, CamoEditorStyle);
            ScrollPosition = GUI.BeginScrollView(visibleRect, ScrollPosition, totalRect, GUIStyle.none, GUIStyle.none);

            DrawAllTextures(ref x, ref y, visibleRectInner, TexturesDirectory, false);

            GUI.EndScrollView();
        }

        private void DrawAllTextures(ref int x, ref int y, Rect visibleRectInner, TexturesDirectory texturesDirectory, bool drawName)
        {
            if (drawName)
            {
                var buttonRect = new Rect(x, y, boxWidth, buttonHeight);
                if (buttonRect.Overlaps(visibleRectInner))
                {
                    if (GUI.Button(buttonRect, texturesDirectory.Name, CamoEditorStyle.DirectoryButtonStyle))
                    {
                        texturesDirectory.IsClosed = !texturesDirectory.IsClosed;
                    }

                    var iconSize = 20;
                    var iconMargin = (buttonHeight - iconSize) / 2;
                    var icon = texturesDirectory.IsClosed ? CamoEditorResources.MoveUpIcon : CamoEditorResources.MoveDownIcon;
                    GUI.DrawTexture(new Rect(x + boxWidth - smallMargin - buttonHeight + iconMargin, y + iconMargin, iconSize, iconSize), icon);
                }

                y += buttonHeight + smallMargin;
            }

            if (texturesDirectory.IsClosed)
            {
                return;
            }

            foreach (var subDirectory in texturesDirectory.Directories)
            {
                DrawAllTextures(ref x, ref y, visibleRectInner, subDirectory, true);
            }

            var textures = texturesDirectory.Textures;
            for (var i = 0; i < textures.Length; i++)
            {
                var ix = i % iconColumns;
                var iy = i / iconColumns;

                var xi = x + ix * (iconSize + smallMargin);
                var yi = y + iy * (iconSize + smallMargin);

                var buttonRect = new Rect(xi, yi, iconSize, iconSize);
                if (!buttonRect.Overlaps(visibleRectInner))
                {
                    continue;
                }

                var textureName = textures[i];
                var textureData = GetTextureData(textureName);
                if (GUI.Button(buttonRect, textureData.Preview))
                {
                    var e = Event.current;
                    if (e.button == 0) // left click
                    {
                        SelectTexture(textureName);
                    }
                    if (e.button == 1) // right click
                    {
                        ToggleFavouriteTexture(textureName);
                    }
                }
                if (textureData.Format == DecalTextureFormat.Video)
                {
                    GUI.DrawTexture(new Rect(xi + smallMargin, yi + smallMargin, smallIconSize, smallIconSize), CamoEditorResources.PlayIcon);
                }
                if (IsFavouriteTexture(textureName))
                {
                    GUI.DrawTexture(new Rect(xi + iconSize - 3 - smallIconSize, yi + iconSize - 3 - smallIconSize, smallIconSize, smallIconSize), CamoEditorResources.FavouriteIcon);
                }
            }

            var totalRows = CamoEditor.DivideIntCeil(textures.Length, iconColumns);
            y += (iconSize + smallMargin) * totalRows;
        }

    }

    public class TooltipWindow
    {
        private readonly int WindowID;
        private readonly CamoEditorStyle CamoEditorStyle;
        private readonly GUIContent Tooltip;
        private string TooltipText;
        private Vector2 TooltipSize;

        public TooltipWindow(int windowID, CamoEditorStyle camoEditorStyle)
        {
            WindowID = windowID;
            CamoEditorStyle = camoEditorStyle;
            TooltipText = "";
            Tooltip = new GUIContent(TooltipText);
        }

        public void UpdateTooltipText()
        {
            if (Event.current.type != EventType.Repaint)
            {
                return;
            }

            var newTooltipText = GUI.tooltip;
            if (newTooltipText == TooltipText)
            {
                return;
            }

            Tooltip.text = newTooltipText;
            TooltipText = newTooltipText;
            TooltipSize = GUI.skin.box.CalcSize(Tooltip);
        }

        public void Draw()
        {
            if (!string.IsNullOrEmpty(TooltipText))
            {
                var mouse = Event.current.mousePosition;
                var tooltipRect = new Rect(mouse.x + 15, mouse.y + 15, TooltipSize.x, TooltipSize.y);
                GUI.Window(WindowID, tooltipRect, DrawTooltipWindow, GUIContent.none);
                GUI.BringWindowToFront(WindowID);
            }
        }

        private void DrawTooltipWindow(int windowID)
        {
            var tooltipRect = new Rect(0, 0, TooltipSize.x, TooltipSize.y);
            CamoEditor.DrawColor(tooltipRect, separatorColor);
            GUI.Label(tooltipRect, TooltipText, CamoEditorStyle.LabelStyleValue);
        }
    }
}
