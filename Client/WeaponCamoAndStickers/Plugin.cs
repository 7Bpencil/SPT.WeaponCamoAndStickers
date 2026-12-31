// Copyright (c) 2026 7Bpencil
// SPDX-License-Identifier: Apache-2.0

using BepInEx;
using BepInEx.Bootstrap;
using BepInEx.Configuration;
using BepInEx.Logging;
using BepInEx.Unity.IL2CPP;
using Il2CppInterop.Runtime.Injection;
using Il2CppInterop.Runtime.InteropTypes.Arrays;
using Comfort.Common;
using Diz.Skinning;
using EFT;
using EFT.AssetsManager;
using EFT.Interactive;
using EFT.InventoryLogic;
using EFT.Visual;
using EFT.UI.WeaponModding;
using SevenBoldPencil.Common;
using SPTushonka.Reflection.Il2Cpp;
using System;
using System.IO;
using System.Reflection;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Networking;
using UnityEngine.Video;

using SystemObject = System.Object;

// WMS is parent of WeaponModdingScreen, EMS is a parent of EditBuildScreen,
// we have to patch both because if method is defined on Generic<T>,
// and some mod patches it on Generic<A>, and another mod patches it on Generic<B>,
// the patch that got registered later wins and other never gets called,
// but if we push our patches to both generics, we can be sure
// that at least one of our patches will be called

using WMS = EFT.UI.ItemObserveScreen<EFT.UI.WeaponModding.WeaponModdingScreen.WeaponModdingScreenController, EFT.UI.WeaponModding.WeaponModdingScreen>;
using EBS = EFT.UI.ItemObserveScreen<EFT.UI.EditBuildScreen.EditBuildScreenController, EFT.UI.EditBuildScreen>;

namespace SevenBoldPencil.WeaponCamoAndStickers
{
    public enum ItemType
    {
        Weapon,
        Knife,
        Headwear,
        FaceCover,
        Container,
        Armor,
        Vest,
        Backpack,
        ArmBand,
        Magazine,
        Headphones,
        PackNStrapCustomBelt
    }

    public interface IDecalsHost
    {
        public Transform GetDecalRoot(string bone);
        public int GetGameObjectLayer();
        public (Vector3, float) GetBoundingSphere();
    }

    public class SimpleDecalsHost : IDecalsHost
    {
        public readonly Transform DecalsRoot;
        public readonly Vector3 PivotOffset;

        public SimpleDecalsHost(ItemType itemType, AssetPoolObject assetPoolObject)
        {
            DecalsRoot = Plugin.GetDecalsRoot(itemType, assetPoolObject);
            if (assetPoolObject.TryGetComponent<PreviewPivot>(out var previewPivot))
            {
                var pivotPositionWorld = assetPoolObject.transform.TransformPoint(previewPivot.pivotPosition);
                PivotOffset = DecalsRoot.InverseTransformPoint(pivotPositionWorld);
            }
        }

        public Transform GetDecalRoot(string bone)
        {
            return DecalsRoot;
        }

        public int GetGameObjectLayer()
        {
            return DecalsRoot.gameObject.layer;
        }

        public (Vector3, float) GetBoundingSphere()
        {
			var center = DecalsRoot.TransformPoint(PivotOffset);
            return (center, 1); // sphere of 1m radius around item pivot point
        }
    }

    public class ItemDecalsHost : SimpleDecalsHost
    {
        public readonly record struct RendererData
        (
            Renderer Renderer,
            Matrix4x4 RendererToRoot,
            Bounds MeshBounds,
            int SubMeshesCount
        );

        public readonly List<RendererData> Renderers;

        public ItemDecalsHost(ItemType itemType, AssetPoolObject assetPoolObject) : base(itemType, assetPoolObject)
        {
            Renderers = GetRenderers(DecalsRoot, assetPoolObject);
        }

        public static List<RendererData> GetRenderers(Transform decalsRoot, AssetPoolObject assetPoolObject)
        {
            if (assetPoolObject is MagazineInHandsVisualController magazine)
            {
                if (magazine._magazineInHandsVisual is BeltMagazineInHandsVisual)
                {
                    return GetRenderersBeltBox(decalsRoot, assetPoolObject);
                }
            }

            return GetRenderersNaive(decalsRoot, assetPoolObject);
        }

        public static List<RendererData> GetRenderersNaive(Transform decalsRoot, AssetPoolObject assetPoolObject)
        {
            var renderers = assetPoolObject.Renderers;
            var result = new List<RendererData>(renderers.Count);
            foreach (var renderer in renderers)
            {
                if (renderer && renderer is MeshRenderer)
                {
                    TryAddRenderer(renderer, result, decalsRoot);
                }
            }
            return result;
        }

        public static List<RendererData> GetRenderersBeltBox(Transform decalsRoot, AssetPoolObject assetPoolObject)
        {
            // mg belt boxes have a lot of renderers because of belt links (up to 150 renderers total),
            // no reason to spend perf on drawing decals on top of them

            var renderers = assetPoolObject.Renderers;
            var result = new List<RendererData>(10); // the most I have seen is 7
            foreach (var renderer in renderers)
            {
                if (renderer && renderer is MeshRenderer && !IsBeltLink(renderer, decalsRoot))
                {
                    TryAddRenderer(renderer, result, decalsRoot);
                }
            }
            return result;
        }

        public static bool IsBeltLink(Renderer renderer, Transform decalsRoot)
        {
            if (HasBeltLinkName(renderer))
            {
                return true;
            }

            // if name is unknown then we have to check if any parent
            // of that renderer is a belt link, this is just to catch
            // mgs that will be made after I stop maintaining this mod

            var parentTransform = renderer.transform;
            while (parentTransform)
            {
                if (parentTransform == decalsRoot)
                {
                    return false;
                }
                if (parentTransform.name.StartsWith("belt_link"))
                {
                    return true;
                }
                parentTransform = parentTransform.parent;
            }

            return false;
        }

        // name check is a fast filter for belt links on mgs that I know of.
        // I measured, name check is literally 10 times faster than walking hierarchy.
        // Worst case is RPD Buben, it has 155 renderers, for contrast:
        // PKM - 59, M60 - 28, M249 - 18, EVOLYS - 18/17
        public static bool HasBeltLinkName(Renderer renderer)
        {
            var rendererName = renderer.name;
            if (rendererName.StartsWith("belt_clip"))
            {
                return true;
            }
            if (rendererName.StartsWith("ammo_belt_link"))
            {
                return true;
            }
            if (rendererName.StartsWith("belt_link"))
            {
                return true;
            }
            return false;
        }

        public static void TryAddRenderer(Renderer renderer, List<RendererData> result, Transform decalsRoot)
        {
            if (renderer.TryGetComponent<MeshFilter>(out var meshFilter))
            {
                var mesh = meshFilter.sharedMesh;
                if (mesh)
                {
                    var rendererToRoot = WeaponDecalsHost.GetChildToParentMatrix(renderer.transform, decalsRoot);
                    result.Add(new(renderer, rendererToRoot, mesh.bounds, mesh.subMeshCount));
                }
            }
        }
    }

    public class WeaponDecalsHost : SimpleDecalsHost
    {
        public readonly record struct RendererData
        (
            Matrix4x4 RendererToRoot,
            Bounds MeshBounds,
            int SubMeshesCount,
            string Path
        );

        public readonly record struct SlotData
        (
            Matrix4x4 SlotToRoot,
            string Path
        );

        public readonly Dictionary<Renderer, RendererData> Renderers;
        public readonly Dictionary<Slot, SlotData> Slots;

        public WeaponDecalsHost(ItemType itemType, WeaponPrefab weaponPrefab, CollectionsCache cache) : base(itemType, weaponPrefab)
        {
            var weapon = weaponPrefab._weaponData;
            (Renderers, Slots) = GetRendererTransforms(DecalsRoot, weaponPrefab, weapon, cache);
        }

        public static (Dictionary<Renderer, RendererData>, Dictionary<Slot, SlotData>) GetRendererTransforms(Transform decalsRoot, AssetPoolObject weaponPrefab, CompoundItem weapon, CollectionsCache cache)
        {
            // I would love to use LODGroups or AssetPoolObject.Renderers,
            // but bsg and modders cant be bothered to setup their items correctly,
            // most modded items dont have lods, and some renderers are not included in Renderers array,
            // so we have to brute force via GetComponentsInChildren<MeshRenderer>

            var weaponPrefabTransform = weaponPrefab.transform;
            var allWeaponContainers = weaponPrefab.ContainerCollectionView.ContainerBones;
            var result = new Dictionary<Renderer, RendererData>();
            var slots = new Dictionary<Slot, SlotData>(allWeaponContainers.Count);

            using (cache)
            {
                var (meshRenderers, slotTransforms, _) = cache;

                var hasBeltLinks = false;
                CollectSlots(allWeaponContainers, weapon, decalsRoot, "", slots, slotTransforms, ref hasBeltLinks);

                // decals root is container/prefab/Weapon_root/Weapon_root_anim/weapon
                // all mesh renderers on a weapon should be under it, I think some poorly made
                // modded weapons ignore that rule, but fuck them. Benefit of checking only
                // under decals root is that it skips entire first person hands bone hierarchy
                // (Base HumanLCollarbone and Base HumanRCollarbone) and muzzle flash meshes

                decalsRoot.GetComponentsInChildren<MeshRenderer>(true, meshRenderers);
                foreach (var renderer in meshRenderers)
                {
                    TryAddRenderer(
                        renderer,
                        result,
                        slotTransforms,
                        decalsRoot,
                        hasBeltLinks
                    );
                }
            }

            return (result, slots);
        }

        public readonly record struct RendererPathEarly
        (
            string FullPath,
            string ShortPath,
            int Depth
        );

        public readonly record struct RendererPath
        (
            string FullPath,
            string ShortPath,
            int Depth,
            bool HasSiblingsDown,
            List<int> OlderRelativesDown
        );

        public static List<RendererPath> GetRendererPaths(WeaponDecalsHost weaponDecalsHost)
        {
            var set = new HashSet<string>();
            foreach (var rendererData in weaponDecalsHost.Renderers.Values)
            {
                set.Add(rendererData.Path);
            }

            var list = new List<string>(set);
            list.Sort();

            var rootRenderers = new List<string>();
            var childRenderers = new List<RendererPathEarly>();
            foreach (var path in list)
            {
                if (path.StartsWith("mod_"))
                {
                    var split = path.Split("/");
                    childRenderers.Add(new(path, split[^1], split.Length - 1));
                }
                else
                {
                    rootRenderers.Add(path);
                }
            }

            var result = new List<RendererPath>(rootRenderers.Count + childRenderers.Count);
            foreach (var path in rootRenderers)
            {
                result.Add(new(path, path, 0, false, null));
            }
            for (var i = 0; i < childRenderers.Count; i++)
            {
                var child = childRenderers[i];
                var hasSiblingsDown = SearchForSiblingDown(i, child.Depth, childRenderers);
                var olderRelativesDown = SearchForOlderRelativesDown(i, child.Depth, childRenderers);
                result.Add(new(child.FullPath, child.ShortPath, child.Depth, hasSiblingsDown, olderRelativesDown));
            }
            return result;
        }

        // if theres a path with lower level, then theres no siblings, so └
        // if theres a path with the same level, then we met a sibling ├
        // if theres only paths with lower levels, then we only have children: └
        public static bool SearchForSiblingDown(int i, int targetDepth, List<RendererPathEarly> childRenderers)
        {
            if (targetDepth == 0)
            {
                return false;
            }
            for (var k = i + 1; k < childRenderers.Count; k++)
            {
                var childDown = childRenderers[k];
                if (childDown.Depth < targetDepth)
                {
                    return false;
                }
                if (childDown.Depth == targetDepth)
                {
                    return true;
                }
            }
            return false;
        }

        // if depth > 1 then there can be additional │ on the left
        // scan down and check if theres any lower path with depth > 0,
        // if there is, add it depth to the list
        public static List<int> SearchForOlderRelativesDown(int i, int targetDepth, List<RendererPathEarly> childRenderers)
        {
            if (targetDepth == 0)
            {
                return null;
            }
            var result = new List<int>();
            var lowestRelativeDepth = targetDepth;
            for (var k = i + 1; k < childRenderers.Count; k++)
            {
                var childDown = childRenderers[k];
                if (childDown.Depth == 0)
                {
                    // we met root slot which breaks the line
                    break;
                }
                if (childDown.Depth < lowestRelativeDepth)
                {
                    lowestRelativeDepth = childDown.Depth;
                    result.Add(childDown.Depth);
                }
            }
            return result;
        }

        public static void TryAddRenderer(
            MeshRenderer renderer,
            Dictionary<Renderer, RendererData> result,
            Dictionary<Transform, string> slotTransforms,
            Transform decalsRoot,
            bool hasBeltLinks)
        {
            if (!renderer)
            {
                return;
            }
            if (result.ContainsKey(renderer))
            {
                return;
            }

            // saves a lot of time on MGs with a lot of belt link renderers
            if (hasBeltLinks && ItemDecalsHost.HasBeltLinkName(renderer))
            {
                return;
            }
            if (!renderer.TryGetComponent<MeshFilter>(out var meshFilter))
            {
                return;
            }
            var mesh = meshFilter.sharedMesh;
            if (!mesh)
            {
                return;
            }

            var parentTransform = renderer.transform;
            while (parentTransform)
            {
                var parentTransformName = parentTransform.name;

                if (parentTransformName.StartsWith("patron"))
                {
                    // dont paint bullets
                    return;
                }
                if (parentTransformName.StartsWith("belt_link"))
                {
                    // dont paint belt links
                    return;
                }
                if (slotTransforms.TryGetValue(parentTransform, out var slotPath))
                {
                    var rendererToRoot = GetChildToParentMatrix(renderer.transform, decalsRoot);
                    result.Add(renderer, new(rendererToRoot, mesh.bounds, mesh.subMeshCount, slotPath));
                    return;
                }
                if (parentTransform == decalsRoot)
                {
                    var rendererToRoot = GetChildToParentMatrix(renderer.transform, decalsRoot);
                    var path = GetRendererName(renderer.name);
                    result.Add(renderer, new(rendererToRoot, mesh.bounds, mesh.subMeshCount, path));
                    return;
                }
                parentTransform = parentTransform.parent;
            }
        }

        public static string GetRendererName(string rendererName)
        {
            // collapse LOD0 and LOD1 to single name, so one name in ui controls both lods
            return rendererName.Replace("_LOD0", "").Replace("_LOD1", "");
        }

        public static void CollectSlots(
            Il2CppSystem.Collections.Generic.Dictionary<IContainer, ContainerCollectionView.SlotView> allWeaponContainers,
            CompoundItem compoundItem,
            Transform decalsRoot,
            string path,
            Dictionary<Slot, SlotData> slots,
            Dictionary<Transform, string> slotTransforms,
            ref bool hasBeltLinks)
        {
            foreach (var slot in compoundItem.Slots)
            {
                if (!allWeaponContainers.TryGetValue(slot, out var slotView))
                {
                    continue;
                }
                if (!slotView.Bone)
                {
                    continue;
                }

                // save empty slots too, so decal host can recognize items attaching to that slot in raid,
                // but dont show them in decal editor ui to not overclutter it

                var pathNew = Concat(path, slot.ID);
                var slotToRoot = GetChildToParentMatrix(slotView.Bone, decalsRoot);
                slots.Add(slot, new(slotToRoot, pathNew));
                slotTransforms.Add(slotView.Bone, pathNew);

                if (slotView.Item == null || !slotView.ItemView)
                {
                    continue;
                }

                if (SlotHasBeltLinks(slotView))
                {
                    hasBeltLinks = true;
                }

                if (slotView.Item is CompoundItem childCompoundItem)
                {
                    CollectSlots(allWeaponContainers, childCompoundItem, decalsRoot, pathNew, slots, slotTransforms, ref hasBeltLinks);
                }
            }
        }

        public static bool SlotHasBeltLinks(ContainerCollectionView.SlotView slotView)
        {
            if (slotView.Item is Magazine &&
                slotView.ItemView.TryGetComponent<AssetPoolObject>(out var assetPoolObject) &&
                assetPoolObject is MagazineInHandsVisualController magazine)
            {
                if (magazine._magazineInHandsVisual is BeltMagazineInHandsVisual)
                {
                    return true;
                }
            }

            return false;
        }

        // TODO horrible!
        public static string Concat(string oldString, string newString)
        {
            return oldString == "" ? newString : $"{oldString}/{newString}";
        }

        public static Matrix4x4 GetChildToParentMatrix(Transform child, Transform parent)
        {
            return parent.worldToLocalMatrix * child.localToWorldMatrix;
        }
    }

    public class SkinnedDecalsHost : IDecalsHost
    {
        public readonly Transform DefaultDecalsRoot;
        public readonly Skeleton Skeleton;

        public SkinnedDecalsHost(Skeleton skeleton, string defaultBonePath = "Root_Joint/Base HumanPelvis")
        {
            DefaultDecalsRoot = skeleton.Bones[defaultBonePath];
            Skeleton = skeleton;
        }

        public Transform GetDecalRoot(string bone)
        {
		    if (string.IsNullOrWhiteSpace(bone))
            {
                return DefaultDecalsRoot;
            }
			if (Skeleton.Bones.TryGetValue(bone, out var boneTransform))
            {
                return boneTransform;
            }

            return DefaultDecalsRoot;
        }

        public int GetGameObjectLayer()
        {
            return DefaultDecalsRoot.gameObject.layer;
        }

        public (Vector3, float) GetBoundingSphere()
        {
            return (DefaultDecalsRoot.position, 1); // 1m radius sphere around pelvis
        }
    }

    public class ItemsWithDecals
    {
        // yes, there can be multiple items with same Id,
        // for example when you open item preview of weapon you already hold in hands,
        // or when hideout shooting range clones weapon (we pretend that they have the same Id)
        public Dictionary<int, ItemWithDecals> Items; // TODO iterating dict is probably not the best idea, but list in annoying
        public List<DecalInfo> DecalsInfo;
    }

    public class ItemWithDecals
    {
        public IDecalsHost DecalsHost;
        public List<Decal> Decals;
    }

    public class DecalInfo
    {
        public const int CurrentSchemaVersion = 12;

        public int SchemaVersion;
        public long SaveTime;
        public string Name;
        public string Texture;
        public Vector4 TextureUV;
        public float TextureAngle;
        public Vector4 ColorHSVA;
        public string Mask;
        public Vector4 MaskUV;
        public float MaskAngle;
        public string Bone;
        public Vector3 LocalPosition;
        public Vector3 LocalEulerAngles;
        public Vector3 LocalScale;
        public float MaxAngle;
        public bool IsVisible;
        public DecalMirrorMode MirrorMode;
        public DecalPaintMode PaintMode;
        public byte StencilType;
        public Option<HashSet<string>> IncludedPathsOption; // Option mainly for compatibility reasons
        public DecalOriginMode OriginMode;
        public DecalProjectionMode ProjectionMode;

        public bool IsPathIncluded(string path)
        {
            if (IncludedPathsOption.Some(out var includedPaths))
            {
                return includedPaths.Contains(path);
            }
            return true;
        }

        public DecalInfo GetCopy()
        {
            var newDecalInfo = (DecalInfo)MemberwiseClone();
            if (IncludedPathsOption.Some(out var includedPaths))
            {
                newDecalInfo.IncludedPathsOption = new(new(includedPaths));
            }
            return newDecalInfo;
        }
    }

    public enum DecalPaintMode : byte
    {
        Paint,
        Erase,
    }

    public enum DecalMirrorMode : byte
    {
        Disabled,
        Enabled,
        EnabledNoFlip,
        MODES_COUNT,
    }

    // Face mode is more intuitive for stickers,
    // Origin mode makes more sense for camos
    public enum DecalOriginMode : byte
    {
        Face,
        Center,
        MODES_COUNT,
    }

	public enum DecalProjectionMode : byte
	{
		One,
		Two,
		Six,
        MODES_COUNT,
	}

    public class DecalTextureData
    {
        public Texture2D Preview;
        public Vector2Int OriginalSize;
        public DecalTextureType Type;
        public DecalTextureFormat Format;
        public string FilePath;
        public bool Error; // this flag is needed so we dont try to load corrupted asset over and over again
    }

    public enum DecalTextureType
    {
        Camo,
        Sticker,
        Mask
    }

    public enum DecalTextureFormat
    {
        Unknown,
        PNG,
        Video,
    }

    public abstract class DecalTextureAsset
    {
        public bool IsLoaded;
        public int InstancesCount;
        public Dictionary<SystemObject, Action<SystemObject, Texture>> WaitingAfterLoad;
        public Texture Texture;

        public abstract void Release();
    }

    public class DecalTexturePNG : DecalTextureAsset
    {
        public override void Release()
        {
            GameObject.Destroy(Texture);
        }
    }

    public class DecalTextureVideo : DecalTextureAsset
    {
        public VideoPlayer VideoPlayer;

        public override void Release()
        {
            VideoPlayer.Stop();
            GameObject.Destroy(VideoPlayer);
            GameObject.Destroy(Texture);
        }
    }

    public class TexturesDirectory
    {
        public bool IsClosed;
        public string Name;
        public string[] Textures;
        public TexturesDirectory[] Directories;
    }

    public class ClosedTexturesDirectories
    {
        public HashSet<string> CamosDirectory;
        public HashSet<string> StickersDirectory;
        public HashSet<string> MasksDirectory;
    }

    public record CollectionsCache
    (
        Il2CppSystem.Collections.Generic.List<MeshRenderer> MeshRenderersCache,
        Dictionary<Transform, string> SlotTransformsCache,
        List<Slot> RemovedSlotsCache) : IDisposable
    {
        // decked out RPD has 339 renderers when loaded,
        // decked out M4 has 30 slots,
        // removing scope rings with optics and red dot takes 5 slots
        public CollectionsCache() : this(new(350), new(40), new(10)) {}

        public void Dispose()
        {
            MeshRenderersCache.Clear();
            SlotTransformsCache.Clear();
            RemovedSlotsCache.Clear();
        }
    }

    public class Runner : MonoBehaviour
    {
        public void OnGUI() => Plugin.Instance.OnGUI();
        public void Update() => Plugin.Instance.Update();
        public void LateUpdate() => Plugin.Instance.LateUpdate();
    }

    [BepInPlugin("7Bpencil.WeaponCamoAndStickers", "7Bpencil.WeaponCamoAndStickers", PluginVersion)]
    [BepInDependency("com.fika.core", BepInDependency.DependencyFlags.SoftDependency)]
    [BepInDependency("com.wtt.packnstrap", BepInDependency.DependencyFlags.SoftDependency)]
    public class Plugin : BasePlugin
    {
        public const string PluginVersion = "1.22.0";
        public const string DefaultCamoName = "builtin/camos/default.png";
        public const string DefaultStickerName = "builtin/stickers/default.png";
        public const string DefaultMaskName = "builtin/masks/default.png";
        public const string ErrorTextureFilePath = "builtin/error.png";
        public const string BuiltinDirectoryName = "builtin";
        public const int MaxVideoLoadTicks = 300; // most videos I tried took 5-10 ticks to load, so 300 should be enough (around 5 sec)

        public static Plugin Instance;

        public static ConfigEntry<bool> PlayVideoAudio;
        public static ConfigEntry<float> UIScale;
        public static ConfigEntry<KeyboardShortcut> MoveButton;
        public static ConfigEntry<KeyboardShortcut> RotateButton;
        public static ConfigEntry<KeyboardShortcut> ScaleButton;
        public static ConfigEntry<int> GoonsWeaponCamoSpawnChance;
        public static ConfigEntry<int> PMCWeaponCamoSpawnChance;
        public static ConfigEntry<int> OtherBossesWeaponCamoSpawnChance;
        public static ConfigEntry<int> ScavsWeaponCamoSpawnChance;
        public static ConfigEntry<bool> AllowVideosForRandomBotCamos;

		public ManualLogSource Logger;
        public Runner Runner;

        private string TexturesDir;
        private string PreviewsDir;
        private string ItemsDir;
        private string PresetsDir;
        private string ClosedDirectoriesPath;
        private string FavouriteTexturesPath;
        private Shader DecalShader;
        private Shader CombineTexturesShader; // used by MaterialEditor
        private Texture2D ErrorTexture;
        private DecalTextureData ErrorTextureData;
        private CamoEditorResources CamoEditorResources;
        private Dictionary<string, DecalTextureData> DecalTextures;
        private Dictionary<string, DecalTextureAsset> DecalTextureAssets;
        private ClosedTexturesDirectories ClosedDirectories;
        private TexturesDirectory CamosDirectory;
        private TexturesDirectory StickersDirectory;
        private TexturesDirectory MasksDirectory;
        private string[] Camos;
        private string[] Stickers;
        private string[] Masks;
        private HashSet<string> FavouriteTextures;

        private Dictionary<string, List<DecalInfo>> DecalPresets;
        private Dictionary<string, ItemsWithDecals> ItemsWithDecals;
        private Dictionary<string, string> Clones;
        private Dictionary<int, string> InstanceIdToItemId;
        private Dictionary<int, string> DressesWaitingToBeSkinned;
        private HashSet<string> WeaponsWaitingForRandomCamo;
        private HashSet<string> BotWeapons;

        private DecalRenderer DecalRenderer;
        private Option<CamoEditor> CamoEditor;
        private Option<CamoEditorError> CamoEditorError;
        private bool IsCamoEditorWaitingForWeaponPreview;

        public bool IsFikaSupportEnabled;
        public bool IsFikaHeadless;
        public Option<bool> IsFikaServer;
        public Action<Dictionary<string, List<DecalInfo>>> OnBotWeaponCamoGenerated;
        public Dictionary<string, WeaponPrefab> WeaponsWaitingForRemoteCamo;

        public bool IsPackNStrapSupportEnabled;

        public CollectionsCache CollectionsCache = new();

        public void StartCoroutine(IEnumerator routine)
        {
            BepInEx.Unity.IL2CPP.Utils.MonoBehaviourExtensions.StartCoroutine(Runner, routine);
        }

        public override void Load()
        {
            Instance = this;
			Logger = Log;
            Runner = AddComponent<Runner>();

            PlayVideoAudio = Config.Bind<bool>("Main", "Video | Play Audio", false, "");
            PlayVideoAudio.SettingChanged += (_, _) => ChangeAudioOnAllVideos(PlayVideoAudio.Value);
            UIScale = Config.Bind<float>("Main", "Camo Editor | UI Scale", 1f, new ConfigDescription("", new AcceptableValueRange<float>(0.5f, 2f)));
            MoveButton = Config.Bind("Main", "Camo Editor | Keybinds | Move", new KeyboardShortcut(KeyCode.G), "");
            RotateButton = Config.Bind("Main", "Camo Editor | Keybinds | Rotate", new KeyboardShortcut(KeyCode.R), "");
            ScaleButton = Config.Bind("Main", "Camo Editor | Keybinds | Scale", new KeyboardShortcut(KeyCode.S), "");
            GoonsWeaponCamoSpawnChance = Config.Bind<int>("Main", "Raid | Camo Spawn Chance | Goons", 100, new ConfigDescription("", new AcceptableValueRange<int>(0, 100)));
            PMCWeaponCamoSpawnChance = Config.Bind<int>("Main", "Raid | Camo Spawn Chance | PMC", 33, new ConfigDescription("", new AcceptableValueRange<int>(0, 100)));
            OtherBossesWeaponCamoSpawnChance = Config.Bind<int>("Main", "Raid | Camo Spawn Chance | Other Bosses", 50, new ConfigDescription("", new AcceptableValueRange<int>(0, 100)));
            ScavsWeaponCamoSpawnChance = Config.Bind<int>("Main", "Raid | Camo Spawn Chance | Scavs", 0, new ConfigDescription("", new AcceptableValueRange<int>(0, 100)));
            AllowVideosForRandomBotCamos = Config.Bind<bool>("Main", "Raid | Allow videos for random bot camos", false);

            var assemblyDir = Path.GetDirectoryName(Assembly.GetExecutingAssembly().Location);
            TexturesDir = Path.Combine(assemblyDir, "textures");
            PreviewsDir = Path.Combine(assemblyDir, "temp", "previews");
            ItemsDir = Path.Combine(assemblyDir, "items");
            PresetsDir = Path.Combine(assemblyDir, "presets");
            ClosedDirectoriesPath = Path.Combine(assemblyDir, "temp", "closed-directories.json");
            FavouriteTexturesPath = Path.Combine(assemblyDir, "temp", "favourite-textures.json");

			var bundlePath = Path.Combine(assemblyDir, "bundles", "weapon-camo-and-stickers");
            var bundle = AssetBundle.LoadFromFile(bundlePath);
            DecalShader = bundle.LoadAsset<Shader>("Assets/WeaponCamoAndStickers/Shaders/Decal.shader");
            CombineTexturesShader = bundle.LoadAsset<Shader>("Assets/WeaponCamoAndStickers/Shaders/CombineTextures.shader");
            ErrorTexture = bundle.LoadAsset<Texture2D>("Assets/WeaponCamoAndStickers/Textures/missing.png");
            ErrorTextureData = new()
            {
                Preview = ErrorTexture,
                OriginalSize = new(ErrorTexture.width, ErrorTexture.height),
                Type = DecalTextureType.Camo,
                Format = DecalTextureFormat.PNG,
                FilePath = ErrorTextureFilePath,
                Error = true,
            };
            CamoEditorResources = new(bundle);
            bundle.UnloadAsync(false);

            DecalTextures = new();
            DecalTextureAssets = new();

            ClosedDirectories = LoadClosedTexturesDirectories();
            (CamosDirectory, Camos) = LoadTexturesFromDirectory(DecalTextureType.Camo, "camos", ClosedDirectories.CamosDirectory, DefaultCamoName, DecalTextureFormat.PNG, Texture2D.whiteTexture);
            (StickersDirectory, Stickers) = LoadTexturesFromDirectory(DecalTextureType.Sticker, "stickers", ClosedDirectories.StickersDirectory, DefaultStickerName, DecalTextureFormat.PNG, Texture2D.whiteTexture);
            (MasksDirectory, Masks) = LoadTexturesFromDirectory(DecalTextureType.Mask, "masks", ClosedDirectories.MasksDirectory, DefaultMaskName, DecalTextureFormat.PNG, Texture2D.whiteTexture);
            FavouriteTextures = LoadFavouriteTextures();

            DecalPresets = LoadDecalPresets();
            ItemsWithDecals = LoadItemsWithDecals();
            Clones = new();
            InstanceIdToItemId = new();
            DressesWaitingToBeSkinned = new();
            WeaponsWaitingForRandomCamo = new();
            BotWeapons = new();

            DecalRenderer = new(ItemsWithDecals, InstanceIdToItemId);

            WeaponsWaitingForRemoteCamo = new();

            new Patch_ItemObserveScreen_CreateModSlotViews<WMS>().Enable();
            new Patch_ItemObserveScreen_CreateModSlotViews<EBS>().Enable();
            new Patch_WeaponPreview_CG_SetupItemPreview_method_1().Enable();
            new Patch_WeaponPreview_Rotate().Enable();
            new Patch_ScrollTrigger_OnScroll().Enable();
            new Patch_ItemUiContext_GetItemContextInteractions().Enable();
            new Patch_InteractionButtonsContainer_CreateDynamicContextButton().Enable();
            new Patch_ItemObserveScreen_Close<WMS>().Enable();
            new Patch_ItemObserveScreen_Close<EBS>().Enable();
            new Patch_ObjectsFactory_CreateItemAsync().Enable();
            new Patch_WeaponPrefab_InitHotObjects().Enable();
            new Patch_Firearms_SetupMod().Enable();
            new Patch_Firearms_RemoveMod().Enable();
            new Patch_PlayerBody_SlotView_CreateAndParent().Enable();
            new Patch_AssetPoolObject_ReturnToPool().Enable();
            new Patch_AssetPoolObject_OnDestroy().Enable();
            new Patch_PlayerBody_SetSkin_CreateItem().Enable();
            new Patch_LoddedSkin_Unskin().Enable();
            new Patch_ItemExtensions_CloneItemInternal().Enable();
            new Patch_ClientApplicationInitOperation_CursorVisibilityChangedHandler().Enable();
            new Patch_PlayerBody_SetSkin().Enable();
            new Patch_BotCreatorClient_CreateBot().Enable();
            new Patch_LootItem_SetShift().Enable();
            new Patch_BaseLocalGame_GameEnd().Enable();
            new Patch_IconsHash_GetItemHash().Enable();
            new Patch_ItemIconCreator_PoseModelByPivot().Enable();
            new Patch_ItemIconCreator_PoseModelByBounds().Enable();
            new Patch_IconCamera_Render().Enable();

            TryEnableFikaSupport(assemblyDir);

            // TODO
            // maybe apply camo texture on top of diffuse texture?

            // TODO
            // hear me out: we can place 3D models as decorations on guns and equipment

            // TODO
            // figure out optimal settings for preview textures and full size textures
            // depending on will they be thrown away, written on disk, etc.

            // TODO
            // highlight currently selected texture

            // TODO
            // mark as favourite + favourite folder at the top

            // TODO
            // clean all orphan items

			// TODO
			// instancing: not really possible in Unity on D3D11 (no bindless textures)

			// TODO
			// add tooltips on all UI elements
        }

        public void TryEnableFikaSupport(string mainAssemblyDir)
        {
            if (!IL2CPPChainloader.Instance.Plugins.ContainsKey("com.fika.core"))
            {
                return;
            }

            var fikaAssemblyPath = Path.Combine(mainAssemblyDir, "7Bpencil.WeaponCamoAndStickers.Fika.dll");
            if (!File.Exists(fikaAssemblyPath))
            {
                return;
            }

            var fikaAssembly = Assembly.LoadFrom(fikaAssemblyPath);
            var fikaPluginType = fikaAssembly.GetType("SevenBoldPencil.WeaponCamoAndStickers.Fika.Plugin");
            var fikaPluginAwake = fikaPluginType.GetMethod("Awake");
            var fikaPlugin = Activator.CreateInstance(fikaPluginType);
            fikaPluginAwake.Invoke(fikaPlugin, null);
        }

        public ClosedTexturesDirectories LoadClosedTexturesDirectories()
        {
            if (SafeJson.ReadFile<ClosedTexturesDirectories>(ClosedDirectoriesPath).Ok(out var result, out var e))
            {
                return result;
            }
            else
            {
                Logger.Log(LogLevel.Error, "ClosedDirectories", "Failed to load from disk, rolling back to default", e);
            }

            return new ClosedTexturesDirectories()
            {
                CamosDirectory = new(),
                StickersDirectory = new(),
                MasksDirectory = new(),
            };
        }

        public void SaveClosedTexturesDirectoriesToDisk()
        {
            ClosedDirectories.CamosDirectory.Clear();
            ClosedDirectories.StickersDirectory.Clear();
            ClosedDirectories.MasksDirectory.Clear();

            SaveClosedTexturesDirectories(CamosDirectory, ClosedDirectories.CamosDirectory);
            SaveClosedTexturesDirectories(StickersDirectory, ClosedDirectories.StickersDirectory);
            SaveClosedTexturesDirectories(MasksDirectory, ClosedDirectories.MasksDirectory);

            SafeJson.WriteFileAsync(ClosedDirectoriesPath, ClosedDirectories);
        }

        public void SaveClosedTexturesDirectories(TexturesDirectory directory, HashSet<string> result)
        {
            if (directory.IsClosed)
            {
                result.Add(directory.Name);
            }
            foreach (var subDirectory in directory.Directories)
            {
                SaveClosedTexturesDirectories(subDirectory, result);
            }
        }

        public (TexturesDirectory, string[]) LoadTexturesFromDirectory(
            DecalTextureType textureType,
            string subfolder,
            HashSet<string> closedDirectories,
            string defaultTextureName,
            DecalTextureFormat defaultTextureFormat,
            Texture2D defaultTexture)
        {
            TexturesDirectory directory;

            var directoryPath = Path.Combine(TexturesDir, subfolder);
            if (Directory.Exists(directoryPath))
            {
                directory = WalkTextureDirectory(directoryPath, directoryPath, textureType, closedDirectories, 1);
            }
            else
            {
                var directoryName = GetDirectoryName(directoryPath, directoryPath);
                directory = new TexturesDirectory()
                {
                    IsClosed = closedDirectories.Contains(directoryName),
                    Name = directoryName,
                    Textures = [],
                    Directories = new TexturesDirectory[1] // reserve space for builtin folder
                };
            }

            AddBuiltinDirectory(defaultTexture, defaultTextureName, textureType, defaultTextureFormat, directory, closedDirectories);

            var totalTextures = CollectAllTexturesFromDirectory(directory);
            return (directory, totalTextures);
        }

        public string[] CollectAllTexturesFromDirectory(TexturesDirectory directory)
        {
            var totalTexturesCount = 0;
            GetTotalTexturesCountInDirectory(directory, ref totalTexturesCount);

            var totalTextures = new string[totalTexturesCount];
            var totalTextureIndex = 0;
            AddTexturesFromDirectory(directory, totalTextures, ref totalTextureIndex);

            return totalTextures;
        }

        public void GetTotalTexturesCountInDirectory(TexturesDirectory directory, ref int count)
        {
            count += directory.Textures.Length;
            foreach (var subDirectory in directory.Directories)
            {
                GetTotalTexturesCountInDirectory(subDirectory, ref count);
            }
        }

        public void AddTexturesFromDirectory(TexturesDirectory directory, string[] array, ref int index)
        {
            for (var i = 0; i < directory.Textures.Length; i++)
            {
                array[index + i] = directory.Textures[i];
            }
            index += directory.Textures.Length;

            foreach (var subDirectory in directory.Directories)
            {
                AddTexturesFromDirectory(subDirectory, array, ref index);
            }
        }

        public string GetDirectoryName(string directoryPath, string rootPath)
        {
            if (directoryPath == rootPath)
            {
                return "";
            }

            var directoryName = directoryPath
                .Replace(rootPath, "")
                .Remove(0, 1) // remove first slash
                .Replace(@"\", @"/"); // replace windows slashes with unix ones

            return directoryName;
        }

        public (string name, string extension) GetTextureName(string filePath)
        {
            var extension = Path.GetExtension(filePath);
            var textureName = filePath
                .Replace(TexturesDir, "")
                .Remove(0, 1) // remove first slash
                .Replace(@"\", @"/"); // replace windows slashes with unix ones

            return (textureName, extension);
        }

        public TexturesDirectory WalkTextureDirectory(string directoryPath, string rootPath, DecalTextureType textureType, HashSet<string> closedDirectories, int suffix = 0)
        {
            // we check every file in directory even if its not a supported type,
            // this way user can see what files are broken (they will have error texture), and remove them (or not),
            // this also makes it easier to architect loading big assets asynchronously

            var filePaths = SafeIO.GetFiles(directoryPath);
            var textures = new string[filePaths.Length];
            for (var i = 0; i < filePaths.Length; i++)
            {
                var filePath = filePaths[i];
                var textureIndex = i;
                TryLoadTexture(filePath, textureType, textureIndex, textures);
            }

            var directoryPaths = SafeIO.GetDirectories(directoryPath);
            var directories = new TexturesDirectory[directoryPaths.Length + suffix]; // suffix to reserve space for builtin folder
            for (var i = 0; i < directoryPaths.Length; i++)
            {
                var subDirectoryPath = directoryPaths[i];
                directories[i] = WalkTextureDirectory(subDirectoryPath, rootPath, textureType, closedDirectories);
            }

            var directoryName = GetDirectoryName(directoryPath, rootPath);
            return new()
            {
                IsClosed = closedDirectories.Contains(directoryName),
                Name = directoryName,
                Textures = textures,
                Directories = directories
            };
        }

        public void AddBuiltinDirectory(
            Texture2D texture,
            string textureName,
            DecalTextureType textureType,
            DecalTextureFormat textureFormat,
            TexturesDirectory root,
            HashSet<string> closedDirectories)
        {
            var builtinDirectory = new TexturesDirectory()
            {
                IsClosed = closedDirectories.Contains(BuiltinDirectoryName),
                Name = BuiltinDirectoryName,
                Textures = [textureName],
                Directories = []
            };
            root.Directories[root.Directories.Length - 1] = builtinDirectory;
            AddTexture(texture, new(texture.width, texture.height), new()
            {
                FilePath = textureName,
                Name = textureName,
                Type = textureType,
                Format = textureFormat,
            });
            DecalTextureAssets.Add(textureName, new DecalTexturePNG()
            {
                IsLoaded = true,
                InstancesCount = 1,
                WaitingAfterLoad = null,
                Texture = texture,
            });
        }

        public void TryLoadTexture(
            string textureFilePath,
            DecalTextureType textureType,
            int textureIndex,
            string[] textures)
        {
            var (textureName, extension) = GetTextureName(textureFilePath);
            var textureFormat = GetTextureFormatFromExtension(extension);
            var param = new AddTexturePararms()
            {
                FilePath = textureFilePath,
                Name = textureName,
                Type = textureType,
                Format = textureFormat,
            };

            textures[textureIndex] = textureName;

            if (textureFormat == DecalTextureFormat.Unknown)
            {
                AddTextureError(param);
                return;
            }

            var previewFilePath = Path.Combine(PreviewsDir, textureName);
            if (File.Exists(previewFilePath))
            {
                try
                {
                    LoadPreviewFromDisk(previewFilePath, param);
                }
                catch
                {
                    AddTextureError(param);
                }
            }
            else
            {
                CreatePreviewAndStoreOnDisk(previewFilePath, param);
            }
        }

        public static DecalTextureFormat GetTextureFormatFromExtension(string extension)
        {
            if (EIC(extension, ".png"))
            {
                return DecalTextureFormat.PNG;
            }
            if (EIC(extension, ".mp4") || EIC(extension, ".webm"))
            {
                return DecalTextureFormat.Video;
            }

            return DecalTextureFormat.Unknown;
        }

        public static bool EIC(string current, string target)
        {
            return target.Equals(current, StringComparison.OrdinalIgnoreCase);
        }

        public void LoadPreviewFromDisk(string previewFilePath, AddTexturePararms param)
        {
            using var stream = File.Open(previewFilePath, FileMode.Open);
            using var reader = new BinaryReader(stream);

            var originalWidth = reader.ReadInt32();
            var originalHeight = reader.ReadInt32();
            var remaining = stream.Length - stream.Position;
            var previewBytes = reader.ReadBytes((int)remaining);

            // preview will look blurry with mip chain
            var preview = new Texture2D(2, 2, TextureFormat.RGBA32, mipChain: false, linear: false, createUninitialized: true);
            if (ImageConversion.LoadImage(preview, previewBytes, markNonReadable: true))
            {
                AddTexture(preview, new(originalWidth, originalHeight), param);
            }
            else
            {
                AddTextureError(param);
                GameObject.Destroy(preview);
            }
        }

        public void CreatePreviewAndStoreOnDisk(string previewFilePath, AddTexturePararms param)
        {
            if (param.Format == DecalTextureFormat.PNG)
            {
                StartCoroutine(CreatePreviewAndStoreOnDisk_PNG(previewFilePath, param));
            }
            if (param.Format == DecalTextureFormat.Video)
            {
                StartCoroutine(CreatePreviewAndStoreOnDisk_Video(previewFilePath, param));
            }
        }

        public IEnumerator CreatePreviewAndStoreOnDisk_PNG(string previewFilePath, AddTexturePararms param)
        {
            var textureParams = DownloadedTextureParams.Default;
            textureParams.mipmapChain = false;
            textureParams.readable = false;

            using var uwr = UnityWebRequestTexture.GetTexture(param.FilePath, textureParams);
            uwr.timeout = 5;

            yield return uwr.SendWebRequest();

            if (uwr.result != UnityWebRequest.Result.Success)
            {
                AddTextureError(param);
                yield break;
            }

            var texture = DownloadHandlerTexture.GetContent(uwr);
            var (preview, originalSize) = CreatePreviewAndStoreOnDisk_Texture(previewFilePath, texture);
            AddTexture(preview, originalSize, param);
            GameObject.Destroy(texture);
        }

        private (Texture2D, Vector2Int) CreatePreviewAndStoreOnDisk_Texture(string previewFilePath, Texture texture)
        {
            const int previewMaxSize = 128;

            var textureSize = new Vector2Int(texture.width, texture.height);
            var textureMaxSize = Math.Max(textureSize.x, textureSize.y);
            var previewSize = (textureSize * previewMaxSize) / textureMaxSize;

            var previousActive = RenderTexture.active;
            var tmpRT = RenderTexture.GetTemporary(previewSize.x, previewSize.y, 0, RenderTextureFormat.ARGB32);

            Graphics.Blit(texture, tmpRT);

            RenderTexture.active = tmpRT;
            var preview = new Texture2D(previewSize.x, previewSize.y, TextureFormat.RGBA32, mipChain: false, linear: false, createUninitialized: false);
            preview.ReadPixels(new Rect(0, 0, previewSize.x, previewSize.y), 0, 0, false);
            preview.Apply();

            RenderTexture.active = previousActive;
            RenderTexture.ReleaseTemporary(tmpRT);

            try
            {
                var previewFileInfo = new FileInfo(previewFilePath);
                Directory.CreateDirectory(previewFileInfo.Directory.FullName);
                using var stream = File.Open(previewFileInfo.FullName, FileMode.Create);
                using var writer = new BinaryWriter(stream);

                writer.Write(textureSize.x);
                writer.Write(textureSize.y);
                writer.Write(preview.EncodeToPNG());
            }
            catch (Exception e)
            {
                Logger.Log(LogLevel.Error, "Texture", "Failed to save preview", previewFilePath, e);
            }

            return (preview, textureSize);
        }

        public IEnumerator CreatePreviewAndStoreOnDisk_Video(string previewFilePath, AddTexturePararms param)
        {
            var loadTicks = 0;
            var hitError = false;

            bool hitErrorOrTimeout()
            {
                return hitError || loadTicks >= MaxVideoLoadTicks;
            }

            var videoPlayer = Runner.gameObject.AddComponent<VideoPlayer>();
            videoPlayer.errorReceived += (_, message) =>
            {
                Logger.Log(LogLevel.Error, "Texture", "Video error", message);
                hitError = true;
            };
            videoPlayer.audioOutputMode = GetVideoAudioOutputMode(false);
            videoPlayer.playOnAwake = false;
            videoPlayer.url = param.FilePath;
            videoPlayer.renderMode = VideoRenderMode.RenderTexture;
            videoPlayer.Prepare();

            while (!videoPlayer.isPrepared && !hitErrorOrTimeout())
            {
                yield return null;
                loadTicks++;
            }

            if (hitErrorOrTimeout())
            {
                AddTextureError(param);
                videoPlayer.Stop();
                GameObject.Destroy(videoPlayer);
                yield break;
            }

            var renderTexture = new RenderTexture((int)videoPlayer.width, (int)videoPlayer.height, 0);
            videoPlayer.targetTexture = renderTexture;
            videoPlayer.Play();

            while (videoPlayer.frame <= 1 && !hitErrorOrTimeout())
            {
                yield return null;
                loadTicks++;
            }

            if (hitErrorOrTimeout())
            {
                AddTextureError(param);
                videoPlayer.Stop();
                GameObject.Destroy(videoPlayer);
                GameObject.Destroy(renderTexture);
                yield break;
            }

            videoPlayer.Pause();

            var (preview, originalSize) = CreatePreviewAndStoreOnDisk_Texture(previewFilePath, renderTexture);
            AddTexture(preview, originalSize, param);

            videoPlayer.Stop();
            GameObject.Destroy(videoPlayer);
            GameObject.Destroy(renderTexture);
        }

        public struct AddTexturePararms
        {
            public string FilePath;
            public string Name;
            public DecalTextureType Type;
            public DecalTextureFormat Format;
        }

        public void AddTexture(Texture2D preview, Vector2Int originalSize, AddTexturePararms param, bool error = false)
        {
            var textureData = new DecalTextureData()
            {
                Preview = preview,
                OriginalSize = originalSize,
                Type = param.Type,
                Format = param.Format,
                FilePath = param.FilePath,
                Error = error,
            };

            DecalTextures.Add(param.Name, textureData);
        }

        public void AddTextureError(AddTexturePararms param)
        {
            AddTexture(ErrorTexture, new(ErrorTexture.width, ErrorTexture.height), param, error: true);
            Logger.Log(LogLevel.Error, "Texture", "Failed to load texture", param.Name);
        }

        public HashSet<string> LoadFavouriteTextures()
        {
            if (SafeJson.ReadFile<HashSet<string>>(FavouriteTexturesPath).Ok(out var result, out var e))
            {
                return result;
            }
            else
            {
                Logger.Log(LogLevel.Error, "FavouriteTextures", "Failed to load from disk, rolling back to default", e);
            }

            return new();
        }

        public void SaveFavouriteTexturesToDisk()
        {
            SafeJson.WriteFileAsync(FavouriteTexturesPath, FavouriteTextures);
        }

        public Dictionary<string, List<DecalInfo>> LoadDecalPresets()
        {
            var filePaths = SafeIO.GetFiles(PresetsDir, "*.json");
            var result = new Dictionary<string, List<DecalInfo>>();

            foreach (var filePath in filePaths)
            {
                var presetName = Path.GetFileNameWithoutExtension(filePath);
                if (SafeJson.ReadFile<List<DecalInfo>>(filePath).Ok(out var decalsInfo, out var e))
                {
                    UpgradeOldVersionsOfDecalsInfo(decalsInfo);
                    result.Add(presetName, decalsInfo);
                }
                else
                {
                    Logger.Log(LogLevel.Error, "Preset", "Failed to load from disk", presetName, e);
                }
            }

            return result;
        }

        public Dictionary<string, ItemsWithDecals> LoadItemsWithDecals()
        {
            var filePaths = SafeIO.GetFiles(ItemsDir, "*.json");
            var result = new Dictionary<string, ItemsWithDecals>();

            foreach (var filePath in filePaths)
            {
                var itemId = Path.GetFileNameWithoutExtension(filePath);
                if (SafeJson.ReadFile<List<DecalInfo>>(filePath).Ok(out var decalsInfo, out var e))
                {
                    UpgradeOldVersionsOfDecalsInfo(decalsInfo);
                    var itemsWithDecals = new ItemsWithDecals()
                    {
                        Items = new(),
                        DecalsInfo = decalsInfo,
                    };

                    result.Add(itemId, itemsWithDecals);
                }
                else
                {
                    Logger.Log(LogLevel.Error, "Item", "Failed to load from disk", itemId, e);
                }
            }

            return result;
        }

        public static void UpgradeOldVersionsOfDecalsInfo(List<DecalInfo> decalsInfo)
        {
            var time = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds();
            foreach (var decalInfo in decalsInfo)
            {
                if (decalInfo.SchemaVersion == 0)
                {
                    decalInfo.SchemaVersion = 1;
                    // I forgot to set schema version, so now
                    // there are camos with schema version 0
                    // and non null names...
                    if (decalInfo.Name == null)
                    {
                        decalInfo.Name = "";
                    }
                }
                if (decalInfo.SchemaVersion == 1)
                {
                    decalInfo.SchemaVersion = 2;
                    decalInfo.TextureUV = UpgradeUV_from_1_to_2(decalInfo.TextureUV);
                    decalInfo.MaskUV = UpgradeUV_from_1_to_2(decalInfo.MaskUV);
                }
                if (decalInfo.SchemaVersion == 2)
                {
                    decalInfo.SchemaVersion = 3;
                    decalInfo.SaveTime = time; // this wont cause any issues, right?
                }
                if (decalInfo.SchemaVersion == 3)
                {
                    // here I realized that extension is useful
                    decalInfo.SchemaVersion = 4;
                    decalInfo.Texture += ".png";
                    decalInfo.Mask += ".png";
                }
                if (decalInfo.SchemaVersion == 4)
                {
                    decalInfo.SchemaVersion = 5;
                    decalInfo.IsVisible = true;
                }
                if (decalInfo.SchemaVersion == 5)
                {
                    decalInfo.SchemaVersion = 6;
                    decalInfo.MirrorMode = DecalMirrorMode.Disabled;
                }
                if (decalInfo.SchemaVersion == 6)
                {
                    decalInfo.SchemaVersion = 7;
                    decalInfo.PaintMode = DecalPaintMode.Paint;
                }
                if (decalInfo.SchemaVersion == 7)
                {
                    decalInfo.SchemaVersion = 8;
                    decalInfo.StencilType = 2;
                }
                if (decalInfo.SchemaVersion == 8)
                {
                    decalInfo.SchemaVersion = 9;
                    decalInfo.Bone = "";
                }
                if (decalInfo.SchemaVersion == 9)
                {
                    decalInfo.SchemaVersion = 10;
                    decalInfo.IncludedPathsOption = default;
                }
                if (decalInfo.SchemaVersion == 10)
                {
                    decalInfo.SchemaVersion = 11;
                    decalInfo.OriginMode = DecalOriginMode.Face;
                }
                if (decalInfo.SchemaVersion == 11)
                {
                    decalInfo.SchemaVersion = 12;
                    decalInfo.ProjectionMode = DecalProjectionMode.One;
                }
            }
        }

        public static Vector4 UpgradeUV_from_1_to_2(Vector4 uv)
        {
            var size = new Vector2(uv.z, uv.w);
            var offset = 0.5f * (Vector2.one - UVTools.Divide(Vector2.one, size));
            var result = new Vector4(offset.x, offset.y, size.x, size.y);
            return result;
        }

        public void Update()
        {
            CheckCamoEditorKeybinds();
        }

        public void CheckCamoEditorKeybinds()
        {
            if (CamoEditor.Some(out var camoEditor))
            {
                if (Input.GetKeyDown(MoveButton.Value.MainKey))
                {
                    camoEditor.SetupTransformHandle(HandleType.Position);
                }
                else if (Input.GetKeyDown(RotateButton.Value.MainKey))
                {
                    camoEditor.SetupTransformHandle(HandleType.Rotation);
                }
                else if (Input.GetKeyDown(ScaleButton.Value.MainKey))
                {
                    camoEditor.SetupTransformHandle(HandleType.Scale);
                }
            }
        }

        public void LateUpdate()
        {
            if (CamoEditor.Some(out var camoEditor))
            {
                camoEditor.DrawDecalProjectionBox();
            }
        }

        public void OnGUI()
        {
            if (CamoEditor.Some(out var camoEditor))
            {
                camoEditor.DrawWindow();
            }
            if (CamoEditorError.Some(out var camoEditorError))
            {
                camoEditorError.DrawWindow();
            }
        }

        // TODO this sometimes panics, no idea why
        public (DecalInfo, Decal) GetDecal(string itemId, int instanceID, int decalIndex)
        {
            var itemsWithDecals = ItemsWithDecals[itemId];
            var decalInfo = itemsWithDecals.DecalsInfo[decalIndex];
            var decal = itemsWithDecals.Items[instanceID].Decals[decalIndex];
            return (decalInfo, decal);
        }

        public Option<List<DecalInfo>> GetDecalsInfo(string itemId)
        {
            if (ItemsWithDecals.TryGetValue(itemId, out var itemsWithDecals))
            {
                return new(itemsWithDecals.DecalsInfo);
            }

            return default;
        }

        public int GetDecalsCount(string itemId)
        {
            if (ItemsWithDecals.TryGetValue(itemId, out var itemsWithDecals))
            {
                return itemsWithDecals.DecalsInfo.Count;
            }

            return 0;
        }

        public bool HasAnyItemsWithDecals()
        {
            return ItemsWithDecals.Count > 0;
        }

        public long GetDecalsSaveTime(string itemId)
        {
            if (GetDecalsInfo(itemId).Some(out var decalsInfo) && decalsInfo.Count > 0)
            {
                return decalsInfo[0].SaveTime;
            }

            return 0;
        }

        public bool HasModelDecals(GameObject model)
        {
            if (!HasAnyItemsWithDecals())
            {
                return false;
            }

            foreach (var assetPoolObject in model.GetComponentsInChildren<AssetPoolObject>(true))
            {
                if (InstanceIdToItemId.TryGetValue(assetPoolObject.gameObject.GetInstanceID(), out var itemId) && GetDecalsCount(itemId) > 0)
                {
                    return true;
                }
            }

            return false;
        }

        public int GetPresetsCount()
        {
            return DecalPresets.Count;
        }

        public Dictionary<string, List<DecalInfo>>.KeyCollection GetPresetNames()
        {
            return DecalPresets.Keys;
        }

        public DecalTextureData GetTextureData(string textureName)
        {
			if (DecalTextures.TryGetValue(textureName, out var textureData))
            {
                return textureData;
            }

            return ErrorTextureData;
        }

        public void AcquireDecalTextureAsset(SystemObject key, string textureName, Action<SystemObject, Texture> beforeLoad, Action<SystemObject, Texture> afterLoad)
        {
            Logger.Log(LogLevel.Info, "Texture", "Increment", textureName);

            var textureData = GetTextureData(textureName);

            // set low res version immediately, otherwise texture will flash white which is disturbing
            beforeLoad(key, textureData.Preview);

            if (textureData.Error)
            {
                AcquireDecalTextureError(key, afterLoad);
                return;
            }

            if (DecalTextureAssets.TryGetValue(textureData.FilePath, out var asset))
            {
                asset.InstancesCount++;
                if (asset.IsLoaded)
                {
                    afterLoad(key, asset.Texture);
                    Logger.Log(LogLevel.Info, "Texture", "Load from cache", textureName);
                }
                else
                {
                    asset.WaitingAfterLoad.Add(key, afterLoad);
                    Logger.Log(LogLevel.Info, "Texture", "Already loading", textureName);
                }
            }
            else
            {
                Logger.Log(LogLevel.Info, "Texture", "Start loading from disk", textureName);
                if (textureData.Format == DecalTextureFormat.PNG)
                {
                    StartCoroutine(LoadPNG(key, textureName, textureData, afterLoad));
                }
                if (textureData.Format == DecalTextureFormat.Video)
                {
                    StartCoroutine(LoadVideo(key, textureName, textureData, afterLoad));
                }
            }
        }

        public IEnumerator LoadPNG(SystemObject key, string textureName, DecalTextureData textureData, Action<SystemObject, Texture> afterLoad)
        {
            if (!File.Exists(textureData.FilePath))
            {
                textureData.Error = true;
                AcquireDecalTextureError(key, afterLoad);
                Logger.Log(LogLevel.Error, "Texture", "Failed to load from disk", textureName);
                yield break;
            }

            var asset = new DecalTexturePNG()
            {
                IsLoaded = false,
                InstancesCount = 1,
                WaitingAfterLoad = new() { { key, afterLoad } },
                Texture = null,
            };
            DecalTextureAssets.Add(textureData.FilePath, asset);

            var textureParams = DownloadedTextureParams.Default;
            textureParams.mipmapChain = false;
            textureParams.readable = false;

            using var uwr = UnityWebRequestTexture.GetTexture(textureData.FilePath, textureParams);
            uwr.timeout = 5;

            yield return uwr.SendWebRequest();

            if (uwr.result != UnityWebRequest.Result.Success)
            {
                textureData.Error = true;
                DecalTextureAssets.Remove(textureData.FilePath);
                ClearWaitingAfterLoadError(asset);
                Logger.Log(LogLevel.Error, "Texture", "Failed to load from disk", textureName);
                yield break;
            }

            var texture = DownloadHandlerTexture.GetContent(uwr);

            asset.Texture = texture;
            asset.IsLoaded = true;
            ClearWaitingAfterLoadSuccess(asset);

            // we finished loading, but player quickly closed window
            if (asset.InstancesCount == 0)
            {
                DecalTextureAssets.Remove(textureData.FilePath);
                asset.Release();
                Logger.Log(LogLevel.Warning, "Texture", "Finished loading, but no instances", textureName);
            }
            else
            {
                Logger.Log(LogLevel.Info, "Texture", "Finished loading from disk", textureName);
            }
        }

        public void ClearWaitingAfterLoadSuccess(DecalTextureAsset asset)
        {
            foreach (var (waitingKey, waitingDecalAfterLoad) in asset.WaitingAfterLoad)
            {
                waitingDecalAfterLoad(waitingKey, asset.Texture);
            }
            asset.WaitingAfterLoad.Clear();
            asset.WaitingAfterLoad = null;
        }

        public void ClearWaitingAfterLoadError(DecalTextureAsset asset)
        {
            foreach (var (waitingKey, waitingDecalAfterLoad) in asset.WaitingAfterLoad)
            {
                AcquireDecalTextureError(waitingKey, waitingDecalAfterLoad);
            }
            asset.WaitingAfterLoad.Clear();
            asset.WaitingAfterLoad = null;
        }

        public IEnumerator LoadVideo(SystemObject key, string textureName, DecalTextureData textureData, Action<SystemObject, Texture> afterLoad)
        {
            if (!File.Exists(textureData.FilePath))
            {
                textureData.Error = true;
                AcquireDecalTextureError(key, afterLoad);
                Logger.Log(LogLevel.Error, "Texture", "Failed to load from disk", textureName);
                yield break;
            }

            var asset = new DecalTextureVideo()
            {
                IsLoaded = false,
                InstancesCount = 1,
                WaitingAfterLoad = new() { { key, afterLoad } },
                Texture = null,
                VideoPlayer = null,
            };
            DecalTextureAssets.Add(textureData.FilePath, asset);

            var loadTicks = 0;
            var hitError = false;

            bool hitErrorOrTimeout()
            {
                return hitError || loadTicks >= MaxVideoLoadTicks;
            }

            var videoPlayer = Runner.gameObject.AddComponent<VideoPlayer>();
            videoPlayer.errorReceived += (_, message) =>
            {
                Logger.Log(LogLevel.Error, "Texture", "Video error", message);
                hitError = true;
            };
            videoPlayer.audioOutputMode = GetVideoAudioOutputMode(PlayVideoAudio.Value);
            videoPlayer.playOnAwake = false;
            videoPlayer.url = textureData.FilePath;
            videoPlayer.renderMode = VideoRenderMode.RenderTexture;
            videoPlayer.isLooping = true;
            videoPlayer.Prepare();

            while (!videoPlayer.isPrepared && !hitErrorOrTimeout())
            {
                yield return null;
                loadTicks++;
            }

            if (hitErrorOrTimeout())
            {
                textureData.Error = true;
                DecalTextureAssets.Remove(textureData.FilePath);
                ClearWaitingAfterLoadError(asset);
                videoPlayer.Stop();
                GameObject.Destroy(videoPlayer);
                yield break;
            }

            var renderTexture = new RenderTexture((int)videoPlayer.width, (int)videoPlayer.height, 0);
            renderTexture.wrapMode = TextureWrapMode.Repeat;
            videoPlayer.targetTexture = renderTexture;
            videoPlayer.Play();

            asset.Texture = renderTexture;
            asset.VideoPlayer = videoPlayer;
            asset.IsLoaded = true;
            ClearWaitingAfterLoadSuccess(asset);

            // we finished loading, but player quickly closed window
            if (asset.InstancesCount == 0)
            {
                DecalTextureAssets.Remove(textureData.FilePath);
                asset.Release();
                Logger.Log(LogLevel.Warning, "Texture", "Finished loading, but no instances", textureName);
            }
            else
            {
                Logger.Log(LogLevel.Info, "Texture", "Finished loading from disk", textureName);
            }
        }

        public void ChangeAudioOnAllVideos(bool isEnabled)
        {
            var mode = GetVideoAudioOutputMode(isEnabled);
            foreach (var asset in DecalTextureAssets.Values)
            {
                if (asset.IsLoaded && asset is DecalTextureVideo video)
                {
                    video.VideoPlayer.Stop();
                    video.VideoPlayer.audioOutputMode = mode;
                    video.VideoPlayer.Play();
                }
            }
        }

        // TODO potential optimization, weird behaviour tho: videoPlayer.EnableAudioTrack
        public VideoAudioOutputMode GetVideoAudioOutputMode(bool isEnabled)
        {
            return isEnabled ? VideoAudioOutputMode.Direct : VideoAudioOutputMode.None;
        }

        public void AcquireDecalTextureError(SystemObject key, Action<SystemObject, Texture> afterLoad)
        {
            afterLoad(key, ErrorTexture);
        }

        public void ReleaseDecalTextureAsset(SystemObject key, string textureName)
        {
            Logger.Log(LogLevel.Info, "Texture", "Decrement", textureName);
            var textureData = GetTextureData(textureName);

            if (textureData.Error)
            {
                return;
            }

            if (DecalTextureAssets.TryGetValue(textureData.FilePath, out var asset))
            {
                asset.InstancesCount--;
                if (asset.IsLoaded)
                {
                    if (asset.InstancesCount <= 0)
                    {
                        DecalTextureAssets.Remove(textureData.FilePath);
                        asset.Release();
                        Logger.Log(LogLevel.Info, "Texture", "Release", textureName);
                    }
                }
                else
                {
                    asset.WaitingAfterLoad.Remove(key);
                    Logger.Log(LogLevel.Info, "Texture", "Release still loading", textureName);
                }
            }
            else
            {
                Logger.Log(LogLevel.Warning, "Texture", "Tried to unload, but its already unloaded", textureName);
            }
        }

        public TexturesDirectory GetTexturesDirectory(DecalTextureType texturesType)
        {
            return texturesType switch
            {
                DecalTextureType.Camo => CamosDirectory,
                DecalTextureType.Sticker => StickersDirectory,
                DecalTextureType.Mask => MasksDirectory,
                _ => throw new ArgumentException(),
            };
        }

        public void ChangeTexture(string itemId, int decalIndex, DecalInfo decalInfo, string textureName)
        {
            var oldTextureName = decalInfo.Texture;
            decalInfo.Texture = textureName;
            ApplyTexture(itemId, decalIndex, oldTextureName);
        }

        public void ApplyTexture(string itemId, int decalIndex, string oldTextureName)
        {
            ModifyDecalOnItems(itemId, decalIndex, (decal, decalInfo) =>
            {
                ReleaseDecalTextureAsset(decal, oldTextureName);
                AcquireDecalTextureAsset(decal, decalInfo.Texture, DecalChangeTexture, DecalChangeTexture);
            });
        }

        public void ChangeMask(string itemId, int decalIndex, DecalInfo decalInfo, string maskName)
        {
            var oldMaskName = decalInfo.Mask;
            decalInfo.Mask = maskName;
            ApplyMask(itemId, decalIndex, oldMaskName);
        }

        public void ApplyMask(string itemId, int decalIndex, string oldMaskName)
        {
            ModifyDecalOnItems(itemId, decalIndex, (decal, decalInfo) =>
            {
                ReleaseDecalTextureAsset(decal, oldMaskName);
                AcquireDecalTextureAsset(decal, decalInfo.Mask, DecalChangeMask, DecalChangeMask);
            });
        }

        public void ApplyColor(string itemId, int decalIndex)
        {
            ModifyDecalOnItems(itemId, decalIndex, static (decal, decalInfo) =>
            {
                decal.ChangeColor(decalInfo.ColorHSVA);
            });
        }

        public void ApplyMaxAngle(string itemId, int decalIndex)
        {
            ModifyDecalOnItems(itemId, decalIndex, static (decal, decalInfo) =>
            {
                decal.ChangeMaxAngle(decalInfo.MaxAngle);
            });
        }

        public void ApplyStencilType(string itemId, int decalIndex)
        {
            ModifyDecalOnItems(itemId, decalIndex, static (decal, decalInfo) =>
            {
                decal.ChangeStencilType(decalInfo.StencilType);
            });
        }

        public void ApplyProjectionMode(string itemId, int decalIndex)
        {
            ModifyDecalOnItems(itemId, decalIndex, static (decal, decalInfo) =>
            {
                decal.ChangeProjectionMode(decalInfo.ProjectionMode);
            });
        }

        public void ApplyTextureUV(string itemId, int decalIndex)
        {
            ModifyDecalOnItems(itemId, decalIndex, static (decal, decalInfo) =>
            {
                decal.ChangeTextureUV(decalInfo.TextureUV);
            });
        }

        public void ApplyTextureAngle(string itemId, int decalIndex)
        {
            ModifyDecalOnItems(itemId, decalIndex, static (decal, decalInfo) =>
            {
                decal.ChangeTextureAngle(decalInfo.TextureAngle);
            });
        }

        public void ApplyMaskUV(string itemId, int decalIndex)
        {
            ModifyDecalOnItems(itemId, decalIndex, static (decal, decalInfo) =>
            {
                decal.ChangeMaskUV(decalInfo.MaskUV);
            });
        }

        public void ApplyMaskAngle(string itemId, int decalIndex)
        {
            ModifyDecalOnItems(itemId, decalIndex, static (decal, decalInfo) =>
            {
                decal.ChangeMaskAngle(decalInfo.MaskAngle);
            });
        }

		public void ApplyBone(string itemId, int decalIndex)
        {
            ModifyDecalOnItems(itemId, decalIndex, static (decalsHost, decal, decalInfo) =>
            {
				var bone = decalsHost.GetDecalRoot(decalInfo.Bone);
                decal.ChangeRoot(bone);
            });
        }

        public void ApplyLocalPosition(string itemId, int decalIndex)
        {
            ModifyDecalOnItems(itemId, decalIndex, static (decal, decalInfo) =>
            {
                decal.DecalTransform.localPosition = decalInfo.LocalPosition;
            });
        }

        public void ApplyLocalEulerAngles(string itemId, int decalIndex)
        {
            ModifyDecalOnItems(itemId, decalIndex, static (decal, decalInfo) =>
            {
                decal.DecalTransform.localEulerAngles = decalInfo.LocalEulerAngles;
            });
        }

        public void ApplyLocalScale(string itemId, int decalIndex)
        {
            ModifyDecalOnItems(itemId, decalIndex, static (decal, decalInfo) =>
            {
                decal.ChangeLocalScale(decalInfo.LocalScale);
            });
        }

        public int Duplicate(string itemId, int decalIndex)
        {
            var itemsWithDecals = ItemsWithDecals[itemId];
            var decalInfo = itemsWithDecals.DecalsInfo[decalIndex];
            var decalInfoDuplicate = decalInfo.GetCopy();
            var newDecalIndex = decalIndex + 1;
            SpawnNewDecalOnItems(itemId, newDecalIndex, decalInfoDuplicate);
            return newDecalIndex;
        }

        public void Delete(string itemId, int decalIndex)
        {
            var itemsWithDecals = ItemsWithDecals[itemId];
            var decalInfo = itemsWithDecals.DecalsInfo[decalIndex];
            itemsWithDecals.DecalsInfo.RemoveAt(decalIndex);
            foreach (var itemWithDecals in itemsWithDecals.Items.Values)
            {
                var decal = itemWithDecals.Decals[decalIndex];
                itemWithDecals.Decals.RemoveAt(decalIndex);
                DestroyDecal(decal, decalInfo);
            }
        }

        public void SwitchMirrorMode(string itemId, int decalIndex, DecalInfo decalInfo)
        {
            decalInfo.MirrorMode = (DecalMirrorMode)(((int)decalInfo.MirrorMode + 1) % (int)DecalMirrorMode.MODES_COUNT);
        }

        public void SwitchStencilType(string itemId, int decalIndex, DecalInfo decalInfo)
        {
            decalInfo.StencilType = (byte)((decalInfo.StencilType + 1) % 3);
            ApplyStencilType(itemId, decalIndex);
        }

        public void SwitchOriginMode(string itemId, int decalIndex, DecalInfo decalInfo)
        {
            decalInfo.OriginMode = (DecalOriginMode)(((int)decalInfo.OriginMode + 1) % (int)DecalOriginMode.MODES_COUNT);
        }

        public void SwitchProjectionMode(string itemId, int decalIndex, DecalInfo decalInfo)
        {
            decalInfo.ProjectionMode = (DecalProjectionMode)(((int)decalInfo.ProjectionMode + 1) % (int)DecalProjectionMode.MODES_COUNT);
            ApplyProjectionMode(itemId, decalIndex);
        }

        public void SwitchIsVisible(string itemId, int decalIndex, DecalInfo decalInfo)
        {
            decalInfo.IsVisible = !decalInfo.IsVisible;
        }

        public void ApplyPaintInfo(string itemId, int decalIndex, DecalInfo decalInfo, DecalInfo fromDecalInfo)
        {
            // why exactly those? ask @Bandoot, he knows better,
            // as I remember, he got tired of copy-pasting textures between multiple attachments

            // match flip
            decalInfo.LocalScale = Vector3.Scale(decalInfo.LocalScale.Abs(), fromDecalInfo.LocalScale.Sign());
            ApplyLocalScale(itemId, decalIndex);

            ChangeTexture(itemId, decalIndex, decalInfo, fromDecalInfo.Texture);

            decalInfo.ColorHSVA = fromDecalInfo.ColorHSVA;
            ApplyColor(itemId, decalIndex);

            decalInfo.MaxAngle = fromDecalInfo.MaxAngle;
            ApplyMaxAngle(itemId, decalIndex);

            decalInfo.MirrorMode = fromDecalInfo.MirrorMode;

            decalInfo.StencilType = fromDecalInfo.StencilType;
            ApplyStencilType(itemId, decalIndex);
        }

        public void ApplyEraserInfo(string itemId, int decalIndex, DecalInfo decalInfo, DecalInfo fromDecalInfo)
        {
            // why exactly those? ask @Bandoot, he knows better,
            // as I remember, he got tired of copy-pasting mag eraser between presets

            decalInfo.Name = fromDecalInfo.Name;

            ChangeMask(itemId, decalIndex, decalInfo, fromDecalInfo.Mask);

            decalInfo.MaskUV = fromDecalInfo.MaskUV;
            ApplyMaskUV(itemId, decalIndex);

            decalInfo.MaskAngle = fromDecalInfo.MaskAngle;
            ApplyMaskAngle(itemId, decalIndex);

            decalInfo.LocalPosition = fromDecalInfo.LocalPosition;
            decalInfo.LocalEulerAngles = fromDecalInfo.LocalEulerAngles;
            decalInfo.LocalScale = fromDecalInfo.LocalScale;

            ApplyLocalPosition(itemId, decalIndex);
            ApplyLocalEulerAngles(itemId, decalIndex);
            ApplyLocalScale(itemId, decalIndex);

            decalInfo.MaxAngle = fromDecalInfo.MaxAngle;
            ApplyMaxAngle(itemId, decalIndex);

            decalInfo.MirrorMode = fromDecalInfo.MirrorMode;

            decalInfo.StencilType = fromDecalInfo.StencilType;
            ApplyStencilType(itemId, decalIndex);
        }

        public void Move(string itemId, int decalIndexOld, int decalIndexNew)
        {
            var itemsWithDecals = ItemsWithDecals[itemId];
            var decalsInfo = itemsWithDecals.DecalsInfo;

            decalIndexNew = (decalsInfo.Count + decalIndexNew) % decalsInfo.Count;

            // you would think that this can be done with cheap swap operation,
            // but swap doesnt work correctly when we move first element up or last element down

            var decalInfo = decalsInfo[decalIndexOld];
            decalsInfo.RemoveAt(decalIndexOld);
            decalsInfo.Insert(decalIndexNew, decalInfo);
            foreach (var itemWithDecals in itemsWithDecals.Items.Values)
            {
                var decals = itemWithDecals.Decals;
                var decal = decals[decalIndexOld];
                decals.RemoveAt(decalIndexOld);
                decals.Insert(decalIndexNew, decal);
            }
        }

        private const float defaultDecalDepth = 0.04f;
        private const float defaultDecalSize = 0.2f;

        public readonly record struct StartDecalTransform
        (
            Vector3 LocalPosition,
            Vector3 LocalEulerAngles,
            Vector3 LocalScale
        );

        public static StartDecalTransform GetStartDecalTransform(ItemType itemType, Transform weaponPreviewRotator, Vector3 previewPivot)
        {
            if (itemType == ItemType.Weapon)
            {
                return GetStartDecalTransform_Weapon(weaponPreviewRotator, previewPivot);
            }
            if (itemType == ItemType.Knife)
            {
                return GetStartDecalTransform_Knife(weaponPreviewRotator);
            }
            if (itemType == ItemType.Headwear)
            {
                return GetStartDecalTransform_Headwear(weaponPreviewRotator, previewPivot);
            }
            if (itemType == ItemType.FaceCover)
            {
                return GetStartDecalTransform_Headwear(weaponPreviewRotator, previewPivot);
            }
            if (itemType == ItemType.Magazine)
            {
                return GetStartDecalTransform_Magazine(weaponPreviewRotator, previewPivot);
            }
            if (itemType == ItemType.Headphones)
            {
                return GetStartDecalTransform_Headphones(weaponPreviewRotator, previewPivot);
            }

            return GetStartDecalTransform_Other(weaponPreviewRotator, previewPivot);
        }

        public static StartDecalTransform GetStartDecalTransform_Weapon(Transform weaponPreviewRotator, Vector3 previewPivot)
        {
            var weaponLocalScale = new Vector3(defaultDecalSize, defaultDecalDepth, defaultDecalSize);
            var rotatorY = weaponPreviewRotator.localEulerAngles.y;
            if (Math.Abs(rotatorY - 90) < 10)
            {
                // back
                return new(new(0, -previewPivot.z, 0), new(0, 0, 0), weaponLocalScale);
            }
            if (Math.Abs(rotatorY - 270) < 10)
            {
                // front
                return new(new(0, -previewPivot.z, 0), new(0, 0, 180), weaponLocalScale);
            }
            if (Math.Cos(rotatorY * Mathf.Deg2Rad) > 0)
            {
                // left
                return new(new(-defaultDecalDepth, -previewPivot.z, 0), new(0, 0, 90), weaponLocalScale);
            }
            else
            {
                // right
                return new(new(defaultDecalDepth, -previewPivot.z, 0), new(0, 0, 270), weaponLocalScale);
            }
        }

        public static StartDecalTransform GetStartDecalTransform_Knife(Transform weaponPreviewRotator)
        {
            // knives are weirdly angled, so back and front are not accurate and confusing, so provide only left and right

            var weaponLocalScale = new Vector3(defaultDecalSize, defaultDecalDepth, defaultDecalSize);
            var rotatorY = weaponPreviewRotator.localEulerAngles.y;
            if (Math.Cos(rotatorY * Mathf.Deg2Rad) > 0)
            {
                // left
                return new(new(-defaultDecalDepth, 0, 0), new(0, 0, 90), weaponLocalScale);
            }
            else
            {
                // right
                return new(new(defaultDecalDepth, 0, 0), new(0, 0, 270), weaponLocalScale);
            }
        }

        public static StartDecalTransform GetStartDecalTransform_Headwear(Transform weaponPreviewRotator, Vector3 previewPivot)
        {
            const float helmetDecalDepth = 0.1f;
            var helmetLocalScale = new Vector3(defaultDecalSize, helmetDecalDepth, defaultDecalSize);
            var rotatorY = weaponPreviewRotator.localEulerAngles.y;
            if (Math.Abs(rotatorY - 90) < 10)
            {
                // back
                return new(new(0, previewPivot.y, -0.12f), new(270, 0, 0), helmetLocalScale);
            }
            if (Math.Abs(rotatorY - 270) < 10)
            {
                // front
                return new(new(0, previewPivot.y, 0.18f), new(270, 180, 0), helmetLocalScale);
            }
            if (Math.Cos(rotatorY * Mathf.Deg2Rad) > 0)
            {
                // left
                return new(new(-0.135f, previewPivot.y, previewPivot.z), new(270, 90, 0), helmetLocalScale);
            }
            else
            {
                // right
                return new(new(0.135f, previewPivot.y, previewPivot.z), new(270, 270, 0), helmetLocalScale);
            }
        }

        public static StartDecalTransform GetStartDecalTransform_Magazine(Transform weaponPreviewRotator, Vector3 previewPivot)
        {
            const float magazineStickerSize = 0.08f;
            var magazineLocalScale = new Vector3(magazineStickerSize, defaultDecalDepth, magazineStickerSize);
            var rotatorY = weaponPreviewRotator.localEulerAngles.y;
            if (Math.Cos(rotatorY * Mathf.Deg2Rad) > 0)
            {
                // left
                return new(new(-defaultDecalDepth, previewPivot.y, previewPivot.z), new(270, 90, 0), magazineLocalScale);
            }
            else
            {
                // right
                return new(new(defaultDecalDepth, previewPivot.y, previewPivot.z), new(270, 270, 0), magazineLocalScale);
            }
        }

        public static StartDecalTransform GetStartDecalTransform_Headphones(Transform weaponPreviewRotator, Vector3 previewPivot)
        {
            const float headphonesStickerSize = 0.08f;
            const float headphonesX = 0.131f;
            const float headphonesY = 0.036f;
            const float headphonesZ = 0.018f;

            var headphonesLocalScale = new Vector3(headphonesStickerSize, defaultDecalDepth, headphonesStickerSize);
            var rotatorY = weaponPreviewRotator.localEulerAngles.y;
            if (Math.Cos(rotatorY * Mathf.Deg2Rad) > 0)
            {
                // left
                return new(new(-headphonesX, headphonesY, headphonesZ), new(270, 90, 0), headphonesLocalScale);
            }
            else
            {
                // right
                return new(new(headphonesX, headphonesY, headphonesZ), new(270, 270, 0), headphonesLocalScale);
            }
        }

        public static StartDecalTransform GetStartDecalTransform_Other(Transform weaponPreviewRotator, Vector3 previewPivot)
        {
            // TODO get bounds to place decal on correct item face and not inside object?
            var weaponLocalScale = new Vector3(defaultDecalSize, defaultDecalDepth, defaultDecalSize);
            return new(previewPivot, Vector3.zero, weaponLocalScale);
        }

        public DecalInfo GetNewEraserDecalInfo(ItemType itemType, Transform weaponPreviewRotator, Vector3 previewPivot, byte stencilType)
        {
            var time = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds();
            var startTransform = GetStartDecalTransform(itemType, weaponPreviewRotator, previewPivot);
            var decalInfo = new DecalInfo()
            {
                SchemaVersion = DecalInfo.CurrentSchemaVersion,
                SaveTime = time,
                Name = "",
                Texture = DefaultCamoName,
                TextureUV = new Vector4(0, 0, 1, 1),
                TextureAngle = 0,
                ColorHSVA = new Vector4(0, 0, 1, 1),
                Mask = DefaultMaskName,
                MaskUV = new Vector4(0, 0, 1, 1),
                MaskAngle = 0,
                Bone = "",
                LocalPosition = startTransform.LocalPosition,
                LocalEulerAngles = startTransform.LocalEulerAngles,
                LocalScale = startTransform.LocalScale,
                MaxAngle = 0.4f,
                IsVisible = true,
                MirrorMode = DecalMirrorMode.Disabled,
                PaintMode = DecalPaintMode.Erase,
                StencilType = stencilType,
				IncludedPathsOption = default,
                OriginMode = DecalOriginMode.Face,
				ProjectionMode = DecalProjectionMode.One,
            };

            return decalInfo;
        }

        public int AddNewEraserDecal(string itemId, int instanceID, DecalInfo decalInfo, IDecalsHost decalsHost, Camera weaponPreviewCamera)
        {
            if (ItemsWithDecals.ContainsKey(itemId))
            {
                SpawnNewDecalOnItems(itemId, 0, decalInfo);
            }
            else
            {
                CreateNewItemsWithDecals(itemId, instanceID, decalsHost, weaponPreviewCamera, decalInfo);
            }

            return 0;
        }

        public DecalInfo GetNewStickerDecalInfo(ItemType itemType, Transform weaponPreviewRotator, Vector3 previewPivot, byte stencilType)
        {
            var time = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds();
            var startTransform = GetStartDecalTransform(itemType, weaponPreviewRotator, previewPivot);
            var decalInfo = new DecalInfo()
            {
                SchemaVersion = DecalInfo.CurrentSchemaVersion,
                SaveTime = time,
                Name = "",
                Texture = DefaultStickerName,
                TextureUV = new Vector4(0, 0, 1, 1),
                TextureAngle = 0,
                ColorHSVA = new Vector4(0, 0, 1, 1),
                Mask = DefaultMaskName,
                MaskUV = new Vector4(0, 0, 1, 1),
                MaskAngle = 0,
                Bone = "",
                LocalPosition = startTransform.LocalPosition,
                LocalEulerAngles = startTransform.LocalEulerAngles,
                LocalScale = startTransform.LocalScale,
                MaxAngle = -0.1f,
                IsVisible = true,
                MirrorMode = DecalMirrorMode.Disabled,
                PaintMode = DecalPaintMode.Paint,
                StencilType = stencilType,
				IncludedPathsOption = default,
                OriginMode = DecalOriginMode.Face,
				ProjectionMode = DecalProjectionMode.One,
            };

            return decalInfo;
        }

        public DecalInfo GetNewCamoDecalInfo(Transform decalRoot, byte stencilType)
        {
            var time = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds();
            var (itemCenter, itemSize) = GetItemBounds(decalRoot);
            var decalInfo = new DecalInfo()
            {
                SchemaVersion = DecalInfo.CurrentSchemaVersion,
                SaveTime = time,
                Name = "",
                Texture = DefaultCamoName,
                TextureUV = new Vector4(0, 0, 1, 1),
                TextureAngle = 0,
                ColorHSVA = new Vector4(0, 0, 1, 1),
                Mask = DefaultMaskName,
                MaskUV = new Vector4(0, 0, 1, 1),
                MaskAngle = 0,
                Bone = "",
                LocalPosition = itemCenter,
                LocalEulerAngles = new(0, 0, 90),
                LocalScale = new Vector3(itemSize.y, itemSize.x, itemSize.z), // same as itemSize, just rotated 90 degrees
                MaxAngle = -0.1f,
                IsVisible = true,
                MirrorMode = DecalMirrorMode.Disabled,
                PaintMode = DecalPaintMode.Paint,
                StencilType = stencilType,
				IncludedPathsOption = default,
                OriginMode = DecalOriginMode.Center,
				ProjectionMode = DecalProjectionMode.Six,
            };

            return decalInfo;
        }

        public int AddNewPaintDecal(string itemId, int instanceID, DecalInfo decalInfo, IDecalsHost decalsHost, Camera weaponPreviewCamera)
        {
            if (ItemsWithDecals.TryGetValue(itemId, out var itemsWithDecals))
            {
                var decalIndex = itemsWithDecals.DecalsInfo.Count;
                SpawnNewDecalOnItems(itemId, decalIndex, decalInfo);
                return decalIndex;
            }
            else
            {
                CreateNewItemsWithDecals(itemId, instanceID, decalsHost, weaponPreviewCamera, decalInfo);
                return 0;
            }
        }

        public void SpawnNewDecalOnItems(string itemId, int decalIndex, DecalInfo decalInfo)
        {
            var itemsWithDecals = ItemsWithDecals[itemId];
            itemsWithDecals.DecalsInfo.Insert(decalIndex, decalInfo);
            foreach (var itemWithDecals in itemsWithDecals.Items.Values)
            {
                var decal = CreateDecal(decalInfo, itemWithDecals.DecalsHost);
                itemWithDecals.Decals.Insert(decalIndex, decal);
            }
        }

        public void CreateNewItemsWithDecals(string itemId, int instanceID, IDecalsHost decalsHost, Camera weaponPreviewCamera, DecalInfo decalInfo)
        {
            var decal = CreateDecal(decalInfo, decalsHost);
            var decals = new List<Decal>() { decal };
            var decalsInfo = new List<DecalInfo>() { decalInfo };
            var itemsWithDecals = new ItemsWithDecals()
            {
                Items = new Dictionary<int, ItemWithDecals>()
                {
                    {
                        instanceID,
                        new ItemWithDecals()
                        {
                            DecalsHost = decalsHost,
                            Decals = decals,
                        }
                    }
                },
                DecalsInfo = decalsInfo
            };

            ItemsWithDecals.Add(itemId, itemsWithDecals);
            InstanceIdToItemId.Add(instanceID, itemId);
        }

        // mirror around YZ plane
        public void MirrorLeftRight(string itemId, int decalIndex, DecalInfo decalInfo)
        {
            var localRotation = decalInfo.LocalEulerAngles.ToQuaternion();
            MirrorLeftRight(ref decalInfo.LocalPosition, ref localRotation, ref decalInfo.LocalScale);
            decalInfo.LocalEulerAngles = localRotation.eulerAngles;

            ApplyLocalPosition(itemId, decalIndex);
            ApplyLocalEulerAngles(itemId, decalIndex);
            ApplyLocalScale(itemId, decalIndex);
        }

        public static void MirrorLeftRight(ref Vector3 localPosition, ref Quaternion localRotation, ref Vector3 localScale, bool flipHorizontally = true)
        {
            localPosition.ScaleX(-1);
            localRotation.x *= -1;
            localRotation.w *= -1;
            if (flipHorizontally)
            {
    			localScale.ScaleX(-1);
            }
        }

        public void FlipHorizontally(string itemId, int decalIndex, DecalInfo decalInfo)
        {
			FlipHorizontally(decalInfo);
            ApplyLocalScale(itemId, decalIndex);
        }

        public void FlipHorizontally(DecalInfo decalInfo)
        {
			decalInfo.LocalScale.ScaleX(-1);
        }

        public void FlipVertically(string itemId, int decalIndex, DecalInfo decalInfo)
        {
			decalInfo.LocalScale.ScaleZ(-1);
            ApplyLocalScale(itemId, decalIndex);
        }

        public void FlipDirection(string itemId, int decalIndex, DecalInfo decalInfo)
        {
            var offset = Vector3.up * (decalInfo.LocalScale.y * 2 * -1);
            var rotation = decalInfo.LocalEulerAngles.ToQuaternion();
            var offsetRotated = rotation * offset;

            decalInfo.LocalPosition += offsetRotated;
            decalInfo.LocalEulerAngles.z += -180;

            ApplyLocalPosition(itemId, decalIndex);
            ApplyLocalEulerAngles(itemId, decalIndex);
        }

        public void RoundLocalEulerAnglesToDegree(string itemId, int decalIndex, DecalInfo decalInfo)
        {
            decalInfo.LocalEulerAngles.x = MathF.Round(decalInfo.LocalEulerAngles.x);
            decalInfo.LocalEulerAngles.y = MathF.Round(decalInfo.LocalEulerAngles.y);
            decalInfo.LocalEulerAngles.z = MathF.Round(decalInfo.LocalEulerAngles.z);
            ApplyLocalEulerAngles(itemId, decalIndex);
        }

        public void RotateZ(string itemId, int decalIndex, DecalInfo decalInfo, float angle)
        {
            decalInfo.LocalEulerAngles.z += angle;
            ApplyLocalEulerAngles(itemId, decalIndex);
        }

        public void FixScale(string itemId, int decalIndex, DecalInfo decalInfo)
        {
            // we keep decal width the same and change height to match texture aspect ratio
            var textureData = GetTextureData(decalInfo.Texture);
            var uvAspectRatio = decalInfo.TextureUV.z / decalInfo.TextureUV.w;
            var textureAspectRatio = textureData.OriginalSize.AspectRatio();
            var trueTextureAspectRatio = textureAspectRatio * uvAspectRatio;
            var signZ = Math.Sign(decalInfo.LocalScale.z);
            decalInfo.LocalScale.z = signZ * Math.Abs(decalInfo.LocalScale.x) / trueTextureAspectRatio;
            ApplyLocalScale(itemId, decalIndex);
        }

        public void ResetTextureUVOffset(string itemId, int decalIndex, DecalInfo decalInfo)
        {
            decalInfo.TextureUV.x = 0;
            decalInfo.TextureUV.y = 0;
            ApplyTextureUV(itemId, decalIndex);
        }

        public void ResetTextureAngle(string itemId, int decalIndex, DecalInfo decalInfo)
        {
            decalInfo.TextureAngle = 0;
            ApplyTextureAngle(itemId, decalIndex);
        }

        public void ResetTextureUVScale(string itemId, int decalIndex, DecalInfo decalInfo)
        {
            decalInfo.TextureUV.z = 1;
            decalInfo.TextureUV.w = 1;
            ApplyTextureUV(itemId, decalIndex);
        }

        public void FixTextureUV(string itemId, int decalIndex, DecalInfo decalInfo)
        {
            FixTextureUV(decalInfo);
            ApplyTextureUV(itemId, decalIndex);
        }

        public void FixTextureUV(DecalInfo decalInfo)
        {
            // we keep uv height and modify width to match it
            var textureData = GetTextureData(decalInfo.Texture);
            var textureAspectRatio = textureData.OriginalSize.AspectRatio();
            var decalAspectRatio = Math.Abs(decalInfo.LocalScale.x) / Math.Abs(decalInfo.LocalScale.z);
            var k = decalAspectRatio / textureAspectRatio;
            decalInfo.TextureUV.z = decalInfo.TextureUV.w * k;
        }

        public void ResetMaskUVOffset(string itemId, int decalIndex, DecalInfo decalInfo)
        {
            decalInfo.MaskUV.x = 0;
            decalInfo.MaskUV.y = 0;
            ApplyMaskUV(itemId, decalIndex);
        }

        public void ResetMaskAngle(string itemId, int decalIndex, DecalInfo decalInfo)
        {
            decalInfo.MaskAngle = 0;
            ApplyMaskAngle(itemId, decalIndex);
        }

        public void ResetMaskUVScale(string itemId, int decalIndex, DecalInfo decalInfo)
        {
            decalInfo.MaskUV.z = 1;
            decalInfo.MaskUV.w = 1;
            ApplyMaskUV(itemId, decalIndex);
        }

        public static void ToggleIncludedPath(string itemId, int decalIndex, DecalInfo decalInfo, string path, List<WeaponDecalsHost.RendererPath> paths)
        {
            if (decalInfo.IncludedPathsOption.Some(out var includedPaths))
            {
                includedPaths.Toggle(path);
            }
            else
            {
                var newIncludedPaths = new HashSet<string>(paths.Count);
                foreach (var rootPath in paths)
                {
                    newIncludedPaths.Add(rootPath.FullPath);
                }
                newIncludedPaths.Remove(path);
                decalInfo.IncludedPathsOption = new(newIncludedPaths);
            }
        }

        public static void ClearIncludedPaths(string itemId, int decalIndex, DecalInfo decalInfo)
        {
            if (decalInfo.IncludedPathsOption.Some(out var includedPaths))
            {
                includedPaths.Clear();
            }
            else
            {
                decalInfo.IncludedPathsOption = new(new());
            }
        }

        public static void AddAllIncludedPaths(string itemId, int decalIndex, DecalInfo decalInfo)
        {
            // another option is to add all known paths, not sure which is better,
            // I think this one is good for presets, and people who just
            // keep everything enabled are fine with new items being painted

            if (decalInfo.IncludedPathsOption.Some(out var includedPaths))
            {
                includedPaths.Clear();
                decalInfo.IncludedPathsOption = default;
            }
        }

        // notice that we modify decal on all items
        public void ModifyDecalOnItems(string itemId, int decalIndex, Action<Decal, DecalInfo> changeDecal)
        {
            var itemsWithDecals = ItemsWithDecals[itemId];
            var decalInfo = itemsWithDecals.DecalsInfo[decalIndex];
            foreach (var itemWithDecals in itemsWithDecals.Items.Values)
            {
                var decal = itemWithDecals.Decals[decalIndex];
                changeDecal(decal, decalInfo);
            }
        }

        // notice that we modify decal on all items
        public void ModifyDecalOnItems(string itemId, int decalIndex, Action<IDecalsHost, Decal, DecalInfo> changeDecal)
        {
            var itemsWithDecals = ItemsWithDecals[itemId];
            var decalInfo = itemsWithDecals.DecalsInfo[decalIndex];
            foreach (var itemWithDecals in itemsWithDecals.Items.Values)
            {
                var decal = itemWithDecals.Decals[decalIndex];
                changeDecal(itemWithDecals.DecalsHost, decal, decalInfo);
            }
        }

        public void ToggleFavouriteTexture(string textureName)
        {
            FavouriteTextures.Toggle(textureName);
        }

        public bool IsFavouriteTexture(string textureName)
        {
            return FavouriteTextures.Contains(textureName);
        }

        public Option<ItemType> HasDecals(Item item)
        {
            if (!GetItemType(item).Some(out var itemType))
            {
                return default;
            }

            var itemId = GetOriginalItemId(item.Id);
            if (!ItemsWithDecals.ContainsKey(itemId))
            {
                return default;
            }

            return new(itemType);
        }

        public void OnCreatedItemGameObject(Item item, ItemType itemType, GameObject itemGameObject)
        {
            if (itemGameObject.TryGetComponent<AssetPoolObject>(out var assetPoolObject))
            {
                if (itemType == ItemType.Weapon && assetPoolObject is WeaponPrefab weaponPrefab)
                {
                    OnDecalsHostCreated_Weapon(item.Id, itemType, weaponPrefab);
                }
                else
                {
                    OnDecalsHostCreated_Item(item.Id, itemType, assetPoolObject);
                }
            }
        }

        public void OnDecalsHostCreated_Weapon(string itemId, ItemType itemType, WeaponPrefab weaponPrefab)
        {
            itemId = GetOriginalItemId(itemId);
            var instanceID = weaponPrefab.gameObject.GetInstanceID();

            if (WeaponsWaitingForRandomCamo.Remove(itemId))
            {
                GenerateAndRecordRandomCamoForWeapon(itemId, weaponPrefab);
            }

            if (!ItemsWithDecals.TryGetValue(itemId, out var itemsWithDecals))
            {
                // true only if fika client,
                // only non fika client and fika host can decide if camo will be spawned,
                // in some cases client can spawn weapon earlier than
                // host sends info about its camo, so save weapon for future
                if (IsFikaSupportEnabled && IsFikaServer.Some(out var isFikaServer) && !isFikaServer)
                {
                    WeaponsWaitingForRemoteCamo.TryAdd(itemId, weaponPrefab);
                    Logger.Log(LogLevel.Info, "Item", "Created, cache for possible future camo", itemId, instanceID);
                    return;
                }
                else
                {
                    Logger.Log(LogLevel.Info, "Item", "Created, no decals", itemId, instanceID);
                    return;
                }
            }

            if (itemsWithDecals.Items.ContainsKey(instanceID))
            {
                Logger.Log(LogLevel.Info, "Item", "Potential error. Created, tried to init multiple times (ignore if happened on weapon reload)", itemId, instanceID);
                return;
            }

            if (weaponPrefab.TryGetComponent<DressItem>(out _))
            {
                // I doubt there are skinned mesh weapons, even if there are, lets not support them
                return;
            }

            if (BotWeapons.Contains(itemId) && !DoesMainPlayerHoldInHands(itemId, instanceID))
            {
                var decalsHost = new SimpleDecalsHost(itemType, weaponPrefab);
                OnDecalsHostCreated(itemId, instanceID, decalsHost, itemsWithDecals);
            }
            else
            {
                var decalsHost = new WeaponDecalsHost(itemType, weaponPrefab, CollectionsCache);
                OnDecalsHostCreated(itemId, instanceID, decalsHost, itemsWithDecals);
            }
        }

        public bool DoesMainPlayerHoldInHands(string itemId, int instanceID)
        {
            if (!Singleton<GameWorld>.Instantiated) return false;

            var mainPlayer = Singleton<GameWorld>.Instance.MainPlayer;

            // first check active slot, its the first thing to get updated

            if (!mainPlayer) return false;
            if (mainPlayer.ActiveSlot is null) return false;
            if (mainPlayer.ActiveSlot.ContainedItem is null) return false;
            if (mainPlayer.ActiveSlot.ContainedItem.Id != itemId) return false;

            // check if hands controller is null, this would mean player switched to weapon in question
            // from other weapon/usable item and hands controller hasnt been created yet

            if (!mainPlayer.HandsController) return true;
            if (!mainPlayer.HandsController.ControllerGameObject) return true;

            // the same weapon can be displayed in hands and also opened
            // in inventory preview screen or overall screen, make sure that
            // we go with expensive WeaponDecalsHost only for weapon in hands

            return mainPlayer.HandsController.ControllerGameObject.GetInstanceID() == instanceID;
        }

        public void ClearBotWeapons()
        {
            BotWeapons.Clear();
        }

        public void OnSetupMod(Firearms firearms, Slot slot, GameObject modObject)
        {
            var weaponPrefab = firearms.WeaponPrefab;
            var weapon = weaponPrefab._weaponData;
            var itemId = GetOriginalItemId(weapon.Id);

            if (!ItemsWithDecals.TryGetValue(itemId, out var itemsWithDecals))
            {
                return;
            }

            var instanceID = weaponPrefab.gameObject.GetInstanceID();
            if (!itemsWithDecals.Items.TryGetValue(instanceID, out var itemWithDecals))
            {
                return;
            }

            if (itemWithDecals.DecalsHost is not WeaponDecalsHost weaponDecalsHost)
            {
                return;
            }

            if (!weaponDecalsHost.Slots.TryGetValue(slot, out var slotData))
            {
                return;
            }

            var allWeaponContainers = weaponPrefab.ContainerCollectionView.ContainerBones;
            if (!allWeaponContainers.TryGetValue(slot, out var slotView))
            {
                return;
            }

            var modObjectTransform = modObject.transform;
            var slots = weaponDecalsHost.Slots;

            using (var cache = CollectionsCache)
            {
                var (meshRenderers, slotTransforms, _) = cache;

                var hasBeltLinks = WeaponDecalsHost.SlotHasBeltLinks(slotView);
                if (slot.ContainedItem is CompoundItem compoundItem)
                {
                    CollectSlots(allWeaponContainers, compoundItem, slotData, slotView.Bone, slotData.Path, slots, slotTransforms, ref hasBeltLinks);
                }

                modObject.GetComponentsInChildren<MeshRenderer>(true, meshRenderers);
                foreach (var renderer in meshRenderers)
                {
                    TryAddRenderer(
                        renderer,
                        weaponDecalsHost.Renderers,
                        slotTransforms,
                        slotData,
                        slotView.Bone,
                        modObjectTransform,
                        hasBeltLinks
                    );
                }
            }
        }

        public static void TryAddRenderer(
            MeshRenderer renderer,
            Dictionary<Renderer, WeaponDecalsHost.RendererData> result,
            Dictionary<Transform, string> slotTransforms,
            in WeaponDecalsHost.SlotData slotData,
            Transform slotBone,
            Transform modObjectTransform,
            bool hasBeltLinks)
        {
            if (!renderer)
            {
                return;
            }
            if (result.ContainsKey(renderer))
            {
                return;
            }

            // saves a lot of time on MGs with a lot of belt link renderers
            if (hasBeltLinks && ItemDecalsHost.HasBeltLinkName(renderer))
            {
                return;
            }
            if (!renderer.TryGetComponent<MeshFilter>(out var meshFilter))
            {
                return;
            }
            var mesh = meshFilter.sharedMesh;
            if (!mesh)
            {
                return;
            }

            var parentTransform = renderer.transform;
            while (parentTransform)
            {
                var parentTransformName = parentTransform.name;

                if (parentTransformName.StartsWith("patron"))
                {
                    // dont paint bullets
                    return;
                }
                if (parentTransformName.StartsWith("belt_link"))
                {
                    // dont paint belt links
                    return;
                }
                if (slotTransforms.TryGetValue(parentTransform, out var slotPath))
                {
                    var rendererToSlot = WeaponDecalsHost.GetChildToParentMatrix(renderer.transform, slotBone);
                    var rendererToRoot = slotData.SlotToRoot * rendererToSlot;
                    result.Add(renderer, new(rendererToRoot, mesh.bounds, mesh.subMeshCount, slotPath));
                    return;
                }
                if (parentTransform == modObjectTransform)
                {
                    var rendererToSlot = WeaponDecalsHost.GetChildToParentMatrix(renderer.transform, slotBone);
                    var rendererToRoot = slotData.SlotToRoot * rendererToSlot;
                    result.Add(renderer, new(rendererToRoot, mesh.bounds, mesh.subMeshCount, slotData.Path));
                    return;
                }
                parentTransform = parentTransform.parent;
            }
        }

        public static void CollectSlots(
            Il2CppSystem.Collections.Generic.Dictionary<IContainer, ContainerCollectionView.SlotView> allWeaponContainers,
            CompoundItem compoundItem,
            in WeaponDecalsHost.SlotData rootSlotData,
            Transform rootSlotTransform,
            string path,
            Dictionary<Slot, WeaponDecalsHost.SlotData> slots,
            Dictionary<Transform, string> slotTransforms,
            ref bool hasBeltLinks)
        {
            foreach (var slot in compoundItem.Slots)
            {
                if (!allWeaponContainers.TryGetValue(slot, out var slotView))
                {
                    continue;
                }
                if (!slotView.Bone)
                {
                    continue;
                }

                var pathNew = WeaponDecalsHost.Concat(path, slot.ID);
                var slotToRootSlot = WeaponDecalsHost.GetChildToParentMatrix(slotView.Bone, rootSlotTransform); // TODO not sure if its correct
                var slotToRoot = rootSlotData.SlotToRoot * slotToRootSlot;
                slots.Add(slot, new(slotToRoot, pathNew));
                slotTransforms.Add(slotView.Bone, pathNew);

                if (slotView.Item == null || !slotView.ItemView)
                {
                    continue;
                }

                if (WeaponDecalsHost.SlotHasBeltLinks(slotView))
                {
                    hasBeltLinks = true;
                }

                if (slotView.Item is CompoundItem childCompoundItem)
                {
                    CollectSlots(allWeaponContainers, childCompoundItem, rootSlotData, rootSlotTransform, pathNew, slots, slotTransforms, ref hasBeltLinks);
                }
            }
        }

        public Option<WeaponDecalsHost> OnRemoveMod_Prefix(Firearms firearms, Slot slot)
        {
            var weaponPrefab = firearms.WeaponPrefab;
            var weapon = weaponPrefab._weaponData;
            var itemId = GetOriginalItemId(weapon.Id);

            if (!ItemsWithDecals.TryGetValue(itemId, out var itemsWithDecals))
            {
                return default;
            }

            var instanceID = weaponPrefab.gameObject.GetInstanceID();
            if (!itemsWithDecals.Items.TryGetValue(instanceID, out var itemWithDecals))
            {
                return default;
            }

            if (itemWithDecals.DecalsHost is not WeaponDecalsHost weaponDecalsHost)
            {
                return default;
            }

            if (!weaponDecalsHost.Slots.ContainsKey(slot))
            {
                return default;
            }

			var viewForSlot = firearms.ContainerCollectionView.GetViewForSlot(slot);
			var index = viewForSlot.Bone.childCount - 1;
			var modObject = viewForSlot.Bone.GetChild(index);

            // cleaning soon to be dead renderers
            using (var cache = CollectionsCache)
            {
                var meshRenderers = cache.MeshRenderersCache;
                modObject.GetComponentsInChildren<MeshRenderer>(includeInactive: true, meshRenderers);
                foreach (var renderer in meshRenderers)
                {
                    if (renderer)
                    {
                        weaponDecalsHost.Renderers.Remove(renderer);
                    }
                }
            }

            return new(weaponDecalsHost);
        }

        // we have to split OnRemoveMod into prefix and postfix because
        // only in prefix we still have modObject, in postfix its already destroyed,
        // only in postfix we can clean dead slots, because in prefix they are still present on weapon
        public void OnRemoveMod_Postfix(Firearms firearms, Slot slot, WeaponDecalsHost weaponDecalsHost)
        {
            var weaponPrefab = firearms.WeaponPrefab;
            var allWeaponContainers = weaponPrefab.ContainerCollectionView.ContainerBones;

            // cleaning dead slots
            using (var cache = CollectionsCache)
            {
                var removedSlots = cache.RemovedSlotsCache;
                foreach (var cachedSlot in weaponDecalsHost.Slots.Keys)
                {
                    if (!allWeaponContainers.ContainsKey(cachedSlot))
                    {
                        removedSlots.Add(cachedSlot);
                    }
                }
                foreach (var removedSlot in removedSlots)
                {
                    weaponDecalsHost.Slots.Remove(removedSlot);
                }
            }
        }

        public void OnDecalsHostCreated_Item(string itemId, ItemType itemType, AssetPoolObject assetPoolObject)
        {
            itemId = GetOriginalItemId(itemId);
            var instanceID = assetPoolObject.gameObject.GetInstanceID();

            if (!ItemsWithDecals.TryGetValue(itemId, out var itemsWithDecals))
            {
                Logger.Log(LogLevel.Info, "Item", "Created, no decals", itemId, instanceID);
                return;
            }

            if (itemsWithDecals.Items.ContainsKey(instanceID))
            {
                Logger.Log(LogLevel.Info, "Item", "Potential error. Created, tried to init multiple times (ignore if happened on weapon reload)", itemId, instanceID);
                return;
            }

            if (assetPoolObject.TryGetComponent<DressItem>(out var dressItem))
            {
                // we support some skinned mesh items, but they have to be dressed on PlayerBody
                // to spawn decals properly, at this moment there is only static loot model,
                // so keep record of this item for future when it gets put on character
                // or gets destroyed (in case it was on floor as loose loot all this time)

                DressesWaitingToBeSkinned.Add(instanceID, itemId);
                Logger.Log(LogLevel.Info, "Dress", "Record for future", itemId, instanceID);

                // until then show decals on loot model, its used by item icon, item preview and loose loot

                if (LootDecalsHost.TryCreate(dressItem, out var lootDecalsHost))
                {
                    OnDecalsHostCreated(itemId, instanceID, lootDecalsHost, itemsWithDecals);
                }
                return;
            }

            if (itemType == ItemType.Magazine)
            {
                var decalsHost = new ItemDecalsHost(itemType, assetPoolObject);
                OnDecalsHostCreated(itemId, instanceID, decalsHost, itemsWithDecals);
            }
            else
            {
                var decalsHost = new SimpleDecalsHost(itemType, assetPoolObject);
                OnDecalsHostCreated(itemId, instanceID, decalsHost, itemsWithDecals);
            }
        }

        public void OnDecalsHostCreated(string itemId, int instanceID, IDecalsHost decalsHost, ItemsWithDecals itemsWithDecals)
        {
            var decalsInfo = itemsWithDecals.DecalsInfo;
            var decals = new List<Decal>(decalsInfo.Count);
            foreach (var decalInfo in decalsInfo)
            {
                var decal = CreateDecal(decalInfo, decalsHost);
                decals.Add(decal);
            }

            var itemWithDecals = new ItemWithDecals()
            {
                DecalsHost = decalsHost,
                Decals = decals,
            };

            itemsWithDecals.Items.Add(instanceID, itemWithDecals);
            InstanceIdToItemId.Add(instanceID, itemId);

            Logger.Log(LogLevel.Info, "Item", "Created, with decals", itemId, instanceID);
        }

		public Decal CreateDecal(DecalInfo decalInfo, IDecalsHost decalsHost)
		{
            var decal = new GameObject("Decal").AddComponent<Decal>();
            var decalRoot = decalsHost.GetDecalRoot(decalInfo.Bone);
			decal.Init(decalInfo, decalRoot, DecalShader);
            AcquireDecalTextureAsset(decal, decalInfo.Texture, DecalChangeTexture, DecalChangeTexture);
            AcquireDecalTextureAsset(decal, decalInfo.Mask, DecalChangeMask, DecalChangeMask);
			return decal;
		}

        public void DecalChangeTexture(SystemObject key, Texture texture)
        {
            if (key is Decal decal)
            {
                decal.ChangeTexture(texture);
            }
        }

        public void DecalChangeMask(SystemObject key, Texture mask)
        {
            if (key is Decal decal)
            {
                decal.ChangeMask(mask);
            }
        }

		public static Transform GetDecalsRoot(ItemType itemType, AssetPoolObject assetPoolObject)
		{
            if (assetPoolObject is WeaponPrefab weaponPrefab)
            {
                var weaponRoot = GetWeaponRoot(weaponPrefab);
                if (itemType == ItemType.Weapon)
                {
                    return weaponRoot;
                }
                if (itemType == ItemType.Knife)
                {
                    var knifeRoot = weaponRoot.Find("bone_mele");
                    if (knifeRoot)
                    {
                        return knifeRoot;
                    }
                }
            }

            return assetPoolObject.transform;
		}

		public static Transform GetWeaponRoot(WeaponPrefab weaponPrefab)
		{
			return weaponPrefab.Hierarchy.GetTransform(ECharacterWeaponBones.weapon);
		}

        public void OnSkinCreated(string profileId, string skinId, LoddedSkin skin, Skeleton skeleton)
        {
    		// opposite to other items skinId is the same for all players,
    		// we could make separate system for such type of items,
    		// but its simpler to just prepend it by player id

    		var itemId = profileId + skinId;
            if (!ItemsWithDecals.TryGetValue(itemId, out var itemsWithDecals))
			{
				return;
			}

            var instanceID = skin.gameObject.GetInstanceID();
            if (itemsWithDecals.Items.ContainsKey(instanceID))
            {
    			Logger.Log(LogLevel.Error, "Skin", "Already created", itemId, instanceID);
                return;
            }

			var decalsHost = new SkinnedDecalsHost(skeleton);
			OnDecalsHostCreated(itemId, instanceID, decalsHost, itemsWithDecals);
        }

        public void OnSkinDestroyed(LoddedSkin skin)
        {
            var instanceID = skin.gameObject.GetInstanceID();
			OnItemDestroyed(instanceID);
        }

        public void OnEquippedInSlot(PlayerBody playerBody, GameObject gameObject)
        {
            var instanceID = gameObject.GetInstanceID();

            if (!DressesWaitingToBeSkinned.TryGetValue(instanceID, out var itemId))
            {
                return;
            }

            // loot model gets hidden, so its decals have to go too
            OnItemDestroyed(instanceID);

            if (ItemsWithDecals.TryGetValue(itemId, out var itemsWithDecals))
            {
				var decalsHost = new SkinnedDecalsHost(playerBody.SkeletonRootJoint);
				OnDecalsHostCreated(itemId, instanceID, decalsHost, itemsWithDecals);
                Logger.Log(LogLevel.Info, "Dress", "Equipped", itemId, instanceID);
            }
        }

        public void OnItemDestroyed(AssetPoolObject assetPoolObject)
        {
            var instanceID = assetPoolObject.gameObject.GetInstanceID();
            OnItemDestroyed(instanceID);
        }

        public void OnItemDestroyed(int instanceID)
        {
            // skinned meshes that didn't had the chance to be dressed are still listed in DressesWaitingToBeSkinned
            DressesWaitingToBeSkinned.Remove(instanceID);

            if (!InstanceIdToItemId.Remove(instanceID, out var itemId))
            {
                return;
            }

            itemId = GetOriginalItemId(itemId);
            if (!ItemsWithDecals.TryGetValue(itemId, out var itemsWithDecals))
            {
                return;
            }

            if (!itemsWithDecals.Items.Remove(instanceID, out var itemWithDecals))
            {
                return;
            }

            Logger.Log(LogLevel.Info, "Item", "Destroyed", itemId, instanceID);

            var decals = itemWithDecals.Decals;
            var decalsInfo = itemsWithDecals.DecalsInfo;
            for (var i = 0; i < itemWithDecals.Decals.Count; i++)
            {
                // Host game object is not necessary destroyed,
                // it can be returned back to pool and then used later
                // with different id, so we have to destroy decals manually

                var decal = decals[i];
                var decalInfo = decalsInfo[i];
                DestroyDecal(decal, decalInfo);
            }
            decals.Clear();

            if (itemWithDecals.DecalsHost is LootDecalsHost lootDecalsHost && lootDecalsHost.Root)
            {
                GameObject.Destroy(lootDecalsHost.Root);
            }
        }

        public void DestroyDecal(Decal decal, DecalInfo decalInfo)
        {
            ReleaseDecalTextureAsset(decal, decalInfo.Texture);
            ReleaseDecalTextureAsset(decal, decalInfo.Mask);

            if (decal)
            {
                GameObject.Destroy(decal.gameObject);
            }
        }

        // TODO I forget to clean clone dict in OnItemDestroy...
        public void OnCloneItem(string originalId, string cloneId)
        {
            // when user tries weapon in hideout shooting range,
            // all his gear gets copied to new items to preserve
            // original durability/ammo count/etc,
            // so we have to clone decals ourselves
            if (ItemsWithDecals.ContainsKey(originalId))
            {
                if (originalId == cloneId)
                {
                    // yes, it does happen a lot, no idea why
                    Logger.Log(LogLevel.Warning, "Clone", "Same Id", originalId);
                    return;
                }
                if (Clones.TryAdd(cloneId, originalId))
                {
                    Logger.Log(LogLevel.Info, "Clone", "Added", originalId, cloneId);
                }
                else
                {
                    Logger.Log(LogLevel.Warning, "Clone", "Already added", originalId, cloneId);
                }
            }
        }

        public string GetOriginalItemId(string itemId)
        {
            if (Clones.TryGetValue(itemId, out var originalId))
            {
                return originalId;
            }

            return itemId;
        }

        public void WaitForWeaponPreview()
        {
			IsCamoEditorWaitingForWeaponPreview = true;
        }

        public bool IsWaitingForWeaponPreview()
        {
            return IsCamoEditorWaitingForWeaponPreview;
        }

        public void OnWeaponPreviewOpened(Item item, AssetPoolObject assetPoolObject, Transform rotator, PreviewPivot previewPivot, Camera weaponPreviewCamera)
        {
            var itemId = GetOriginalItemId(item.Id);
			Logger.Log(LogLevel.Info, "WeaponPreview", "Opened", itemId);
			if (IsCamoEditorWaitingForWeaponPreview)
			{
				SetupCamoEditor(item, assetPoolObject, rotator, previewPivot, weaponPreviewCamera);
			}
        }

        public void SetupCamoEditor(Item item, AssetPoolObject assetPoolObject, Transform rotator, PreviewPivot previewPivot, Camera editorCamera)
        {
            IsCamoEditorWaitingForWeaponPreview = false;

            if (GetItemType(item).Some(out var itemType) && !assetPoolObject.TryGetComponent<DressItem>(out _))
            {
                var runtimeGizmos = editorCamera.gameObject.AddComponent<RuntimeGizmos>();
                var itemId = GetOriginalItemId(item.Id);
                var instanceID = assetPoolObject.gameObject.GetInstanceID();
                var stencilType = GetItemStencilType(itemType);

                var camoEditor = new CamoEditor()
                {
                    Plugin = this,
                    CamoEditorResources = CamoEditorResources,
                    Camera = editorCamera,
                    RuntimeGizmos = runtimeGizmos,
                    ItemId = itemId,
                    InstanceID = instanceID,
                    ItemType = itemType,
                    AssetPoolObject = assetPoolObject,
                    WeaponPreviewRotator = rotator,
                    PreviewPivot = previewPivot.pivotPosition,
                    StencilType = stencilType,
                };

                // WeaponDecalsHost and ItemDecalsHost are pretty expensive to build,
                // so reuse decal hosts instead of creating new ones when possible

                if (ItemsWithDecals.TryGetValue(itemId, out var itemsWithDecals) &&
                    itemsWithDecals.Items.TryGetValue(instanceID, out var itemWithDecals) &&
                    itemWithDecals.DecalsHost is SimpleDecalsHost simpleDecalsHost)
                {
                    camoEditor.DecalsHost = simpleDecalsHost;
                }
                else
                {
                    if (itemType == ItemType.Weapon && assetPoolObject is WeaponPrefab weaponPrefab)
                    {
                        camoEditor.DecalsHost = new WeaponDecalsHost(itemType, weaponPrefab, CollectionsCache);
                    }
                    else if (itemType == ItemType.Magazine)
                    {
                        camoEditor.DecalsHost = new ItemDecalsHost(itemType, assetPoolObject);
                    }
                    else
                    {
                        camoEditor.DecalsHost = new SimpleDecalsHost(itemType, assetPoolObject);
                    }
                }

                if (camoEditor.DecalsHost is WeaponDecalsHost weaponDecalsHost)
                {
                    camoEditor.RendererPaths = new(WeaponDecalsHost.GetRendererPaths(weaponDecalsHost));
                }

                CamoEditor = new(camoEditor);

    			Logger.Log(LogLevel.Info, "CamoEditor", "Setup", itemId, itemType);
            }
            else
            {
                // unsupported item type or skeletal mesh
                CamoEditorError = new(new CamoEditorError()
                {
                    Plugin = this,
                    CamoEditorResources = CamoEditorResources,
                    ErrorMessage = "You can put stickers on this item on Overall screen, or change material to apply camo",
                });

    			Logger.Log(LogLevel.Info, "CamoEditorError", "Setup");
            }
        }

        public static byte GetItemStencilType(ItemType itemType)
        {
            return itemType switch
            {
                ItemType.Weapon => 2,
                ItemType.Knife => 2,
                ItemType.Headwear => 1,
                ItemType.FaceCover => 1,
                ItemType.Container => 0,
                ItemType.Armor => 1,
                ItemType.Vest => 1,
                ItemType.Backpack => 1,
                ItemType.ArmBand => 1,
                ItemType.Magazine => 2,
                ItemType.Headphones => 1,
                ItemType.PackNStrapCustomBelt => 1,
                _ => throw new ArgumentException($"Unknown item type: {itemType}"),
            };
        }

        // its annoying to drag sliders
        // or tune decal placement
        // while gun is rotating on every mouse
        // movement, so disable rotation
		public bool CanWeaponPreviewRotate()
        {
            if (CamoEditor.Some(out var camoEditor))
            {
                if (GUIUtility.hotControl != 0)
                {
                    return false;
                }
                if (camoEditor.TransformHandle &&
                    camoEditor.TransformHandle.IsDragging)
                {
                    return false;
                }
            }
            if (CamoEditorError.Some(out var camoEditorError))
            {
                if (GUIUtility.hotControl != 0)
                {
                    return false;
                }
            }

            return true;
        }

        public bool CanScroll()
        {
            if (CamoEditor.Some(out var camoEditor))
            {
                if (WeaponCamoAndStickers.CamoEditor.WindowRectContainsMouse(camoEditor.WindowRect))
                {
                    return false;
                }
            }
            if (CamoEditorError.Some(out var camoEditorError))
            {
                if (WeaponCamoAndStickers.CamoEditor.WindowRectContainsMouse(camoEditorError.WindowRect))
                {
                    return false;
                }
            }

            return true;
        }

        // game hides cursor and resets it to the center,
        // when player drags in weapon modding screen, which
        // fucks up dragging transform handles and sliders,
        // so keep cursor visible
        public bool CanHideCursor()
        {
            return !CamoEditor.HasValue && !CamoEditorError.HasValue;
        }

        public void SwitchToPreset(string itemId, int instanceID, IDecalsHost decalsHost, Camera weaponPreviewCamera, string presetName)
        {
            if (DecalPresets.TryGetValue(presetName, out var presetDecalsInfo))
            {
                SwitchToPreset(itemId, instanceID, decalsHost, weaponPreviewCamera, presetDecalsInfo);
            }
        }

        public void SwitchToPreset(string itemId, int instanceID, IDecalsHost decalsHost, Camera weaponPreviewCamera, List<DecalInfo> presetDecalsInfo)
        {
            if (presetDecalsInfo.Count == 0)
            {
                return;
            }
            if (ItemsWithDecals.ContainsKey(itemId))
            {
                var itemsWithDecals = ItemsWithDecals[itemId];

                // technically we dont need to destroy existing decals,
                // we can simply add ones from preset to the end of the list,
                // but its easier to check presets when they are applied
                // cleanly and look exactly how preset author intended

                var decalsInfo = itemsWithDecals.DecalsInfo;
                foreach (var itemWithDecals in itemsWithDecals.Items.Values)
                {
                    var decals = itemWithDecals.Decals;
                    for (var i = 0; i < decals.Count; i++)
                    {
                        var decal = decals[i];
                        var decalInfo = decalsInfo[i];
                        DestroyDecal(decal, decalInfo);
                    }
                    decals.Clear();
                }

                decalsInfo.Clear();
                CopyDecalsInfo(presetDecalsInfo, decalsInfo);

                foreach (var itemWithDecals in itemsWithDecals.Items.Values)
                {
                    var decals = itemWithDecals.Decals;
                    foreach (var decalInfo in decalsInfo)
                    {
                        var decal = CreateDecal(decalInfo, itemWithDecals.DecalsHost);
                        decals.Add(decal);
                    }
                }
            }
            else
            {
                var decalsInfo = CopyDecalsInfo(presetDecalsInfo);
                var decals = new List<Decal>(decalsInfo.Count);
                foreach (var decalInfo in decalsInfo)
                {
                    var decal = CreateDecal(decalInfo, decalsHost);
                    decals.Add(decal);
                }

                var itemsWithDecals = new ItemsWithDecals()
                {
                    Items = new Dictionary<int, ItemWithDecals>()
                    {
                        {
                            instanceID,
                            new ItemWithDecals()
                            {
                                DecalsHost = decalsHost,
                                Decals = decals,
                            }
                        }
                    },
                    DecalsInfo = decalsInfo
                };

                ItemsWithDecals.Add(itemId, itemsWithDecals);
                InstanceIdToItemId.Add(instanceID, itemId);
            }
        }

        public void SaveDecalsIntoPreset(string itemId, string presetName)
        {
            if (!SafeIO.IsValidFileName(presetName))
            {
                return;
            }
            if (!GetDecalsInfo(itemId).Some(out var decalsInfo))
            {
                return;
            }
            if (DecalPresets.TryGetValue(presetName, out var oldPresetDecalsInfo))
            {
                oldPresetDecalsInfo.Clear();
                CopyDecalsInfo(decalsInfo, oldPresetDecalsInfo);
                WritePresetToFile(presetName, oldPresetDecalsInfo);
            }
            else if (decalsInfo.Count > 0)
            {
                var newPresetDecalsInfo = CopyDecalsInfo(decalsInfo);
                DecalPresets.Add(presetName, newPresetDecalsInfo);
                WritePresetToFile(presetName, newPresetDecalsInfo);
            }
        }

        public void CopyDecalsInfo(List<DecalInfo> source, List<DecalInfo> destination)
        {
            foreach (var decalInfo in source)
            {
                destination.Add(decalInfo.GetCopy());
            }
        }

        public List<DecalInfo> CopyDecalsInfo(List<DecalInfo> source)
        {
            var destination = new List<DecalInfo>(source.Count);
            CopyDecalsInfo(source, destination);
            return destination;
        }

        public void WritePresetToFile(string presetName, List<DecalInfo> preset)
        {
            var filePath = GetPresetFilePath(presetName);
            SafeJson.WriteFileAsync(filePath, preset);
        }

        public void DeletePreset(string presetName)
        {
            if (DecalPresets.Remove(presetName))
            {
                var filePath = GetPresetFilePath(presetName);
                SafeIO.DeleteFile(filePath);
            }
        }

        public string GetPresetFilePath(string presetName)
        {
            var fileName = $"{presetName}.json";
            var filePath = Path.Combine(PresetsDir, fileName);
            return filePath;
        }

        public void CloseCamoEditor()
        {
            IsCamoEditorWaitingForWeaponPreview = false;

			// CloseCamoEditor method can be called
			// even when editor is not intialized, this happens in cases:
			// 1) user can quickly tap Modify and hit Escape,
			// which means weapon preview won't be fully loaded,
			// 2) WeaponModdingScreen.Close is called even if user
			// entered customization window on trader guns

			if (CamoEditorError.Some(out var camoEditorError))
            {
                CamoEditorError = default;
                return;
            }

            if (!CamoEditor.Some(out var camoEditor))
            {
                Logger.Log(LogLevel.Info, "CamoEditor", "Potential warning. Tried to close uninitialized decal editor");
                return;
            }

            camoEditor.ForceOnEndedDraggingHandle();

            SaveOrDeleteItemDecals(camoEditor.ItemId, camoEditor.InstanceID);

            SaveClosedTexturesDirectoriesToDisk();
            SaveFavouriteTexturesToDisk();

            camoEditor.Destroy();
            CamoEditor = default;

            ItemIcons.Refresh(new() { camoEditor.ItemId });
        }

        public void SaveOrDeleteItemDecals(string itemId, int instanceID)
        {
            if (GetDecalsInfo(itemId).Some(out var decalsInfo))
            {
                if (decalsInfo.Count == 0)
                {
                    ItemsWithDecals.Remove(itemId);
                    InstanceIdToItemId.Remove(instanceID);
                    RemoveDecalsFile(itemId);
                    Logger.Log(LogLevel.Info, "CamoEditor", "Remove decals", itemId);
                }
                else
                {
                    var time = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds();
                    foreach (var decalInfo in decalsInfo)
                    {
                        decalInfo.SaveTime = time;
                    }

                    WriteDecalsToFile(itemId, decalsInfo);
                    Logger.Log(LogLevel.Info, "CamoEditor", "Rewrite decals", itemId);
                }
            }
        }

        public void WriteDecalsToFile(string itemId, List<DecalInfo> decalsInfo)
        {
            var filePath = GetItemFilePath(itemId);
            SafeJson.WriteFileAsync(filePath, decalsInfo);
        }

        public void RemoveDecalsFile(string itemId)
        {
            var filePath = GetItemFilePath(itemId);
            SafeIO.DeleteFile(filePath);
        }

        public string GetItemFilePath(string itemId)
        {
            var fileName = $"{itemId}.json";
            var filePath = Path.Combine(ItemsDir, fileName);
            return filePath;
        }

        public Dictionary<string, List<DecalInfo>> SnapshotLocalDecals()
        {
            var snapshot = new Dictionary<string, List<DecalInfo>>();
    		if (!TarkovApplication.Exist(out var tarkovApplication))
            {
                return snapshot;
            }

            // copies all painted items inside player equipment (on hands/sling/holster, inside backpack, rig, etc)
            var profile = tarkovApplication.Session.Profile;
            var equipmentItems = profile.Inventory.GetPlayerItems(EPlayerItems.Equipment);

            foreach (var item in equipmentItems)
            {
                if (CanItemHaveDecals(item) && ItemsWithDecals.TryGetValue(item.Id, out var itemsWithDecals))
                {
                    snapshot[item.Id] = CopyDecalsInfo(itemsWithDecals.DecalsInfo);
                }
            }

            // copies all painted clothes
            var profileId = profile.Id;
            foreach (var skinId in profile.Customization.Values)
            {
                var itemId = profileId + skinId;
                if (ItemsWithDecals.TryGetValue(itemId, out var itemsWithDecals))
                {
                    snapshot[itemId] = CopyDecalsInfo(itemsWithDecals.DecalsInfo);
                }
            }

            return snapshot;
        }

        public void IngestRemoteDecals(string profileId, Dictionary<string, List<DecalInfo>> remoteDecals)
        {
            foreach (var (itemId, decalsInfo) in remoteDecals)
            {
                IngestRemoteDecals(profileId, itemId, decalsInfo);
            }
        }

        public void IngestRemoteDecals(string profileId, string itemId, List<DecalInfo> remoteDecalsInfo)
        {
            if (remoteDecalsInfo.Count == 0)
            {
                Logger.Log(LogLevel.Warning, "RemoteDecals", "Has no decals, but was replicated", itemId);
                return;
            }

            // TODO not sure if copying remoteDecalsInfo is necessary
            if (ItemsWithDecals.ContainsKey(itemId))
            {
                // pick newer version
                var itemsWithDecals = ItemsWithDecals[itemId];
                var decalsInfo = itemsWithDecals.DecalsInfo;
                if (decalsInfo[0].SaveTime >= remoteDecalsInfo[0].SaveTime)
                {
                    Logger.Log(LogLevel.Info, "RemoteDecals", "Mine is newer", itemId);
                    return;
                }

                decalsInfo.Clear();
                CopyDecalsInfo(remoteDecalsInfo, decalsInfo);
                WriteDecalsToFile(itemId, decalsInfo);
                Logger.Log(LogLevel.Info, "RemoteDecals", "His is newer", itemId, itemsWithDecals.Items.Count);
            }
            else
            {
                var decalsInfo = CopyDecalsInfo(remoteDecalsInfo);
                var itemsWithDecals = new ItemsWithDecals()
                {
                    Items = new(),
                    DecalsInfo = decalsInfo,
                };

                ItemsWithDecals.Add(itemId, itemsWithDecals);
                WriteDecalsToFile(itemId, decalsInfo);
                Logger.Log(LogLevel.Info, "RemoteDecals", "New", itemId);
            }

            if (string.IsNullOrWhiteSpace(profileId))
            {
                BotWeapons.Add(itemId);
            }

            if (WeaponsWaitingForRemoteCamo.Remove(itemId, out var weaponPrefab))
            {
                Logger.Log(LogLevel.Info, "RemoteDecals", "Was waiting for remote", itemId);
                OnDecalsHostCreated_Weapon(itemId, ItemType.Weapon, weaponPrefab);
            }
        }

        public float GetCamoSpawnChanceFromBotRole(WildSpawnType botRole)
        {
            switch (botRole)
            {
                case WildSpawnType.marksman:
                case WildSpawnType.assault:
                case WildSpawnType.assaultGroup:
                    return ScavsWeaponCamoSpawnChance.Value;
                case WildSpawnType.bossKnight:
                case WildSpawnType.followerBigPipe:
                case WildSpawnType.followerBirdEye:
                    return GoonsWeaponCamoSpawnChance.Value;
                case WildSpawnType.pmcBEAR:
                case WildSpawnType.pmcUSEC:
                    return PMCWeaponCamoSpawnChance.Value;
            }

			if (WildSpawnTypeExtension.IsBossOrFollower(botRole))
			{
                return OtherBossesWeaponCamoSpawnChance.Value;
			}

            return 0;
        }

        public void QueueWeaponForRandomCamoGeneration(string itemId, float spawnChance)
        {
            if (ItemsWithDecals.ContainsKey(itemId))
            {
                Logger.Log(LogLevel.Warning, "RandomCamo", "Tried to queue weapon for camo generation, but weapon already has one", itemId);
                return;
            }

            // to generate adequate camo we need to know
            // dimensions of a weapon, the only reasonable
            // way to do it is WeaponPreview.GetBounds,
            // which requires spawned GameObject, so
            // we have to wait until weapon is constructed

            void queueWeaponForCamoGeneraion(string itemId)
            {
    			if (IsLucky(spawnChance / 100f))
    			{
                    WeaponsWaitingForRandomCamo.Add(itemId);
                    Logger.Log(LogLevel.Info, "RandomCamo", "Queue item", itemId);
    			}
            }

            if (IsFikaSupportEnabled)
            {
                if (IsFikaServer.Some(out var isFikaServer) && isFikaServer)
                {
                    queueWeaponForCamoGeneraion(itemId);
                }
            }
            else
            {
                queueWeaponForCamoGeneraion(itemId);
            }
        }

        public void GenerateAndRecordRandomCamoForWeapon(string itemId, WeaponPrefab weaponPrefab)
        {
            if (ItemsWithDecals.ContainsKey(itemId))
            {
                Logger.Log(LogLevel.Warning, "RandomCamo", "Tried to generate camo for item that already has one", itemId);
                return;
            }

            // this method gets called only on non fika clients or fika host, so we can omit checks
            if (!GenerateRandomCamoForWeapon(weaponPrefab, AllowVideosForRandomBotCamos.Value).Some(out var decalsInfo))
            {
                Logger.Log(LogLevel.Warning, "RandomCamo", "Generated empty camo", itemId);
                return;
            }
            var itemsWithDecals = new ItemsWithDecals()
            {
                Items = new(),
                DecalsInfo = decalsInfo,
            };

            if (IsFikaSupportEnabled)
            {
                Logger.Log(LogLevel.Info, "RandomCamo", "Generated camo, fika host", itemId);
                OnBotWeaponCamoGenerated?.Invoke(new() {{ itemId, decalsInfo }});
                if (!IsFikaHeadless)
                {
                    BotWeapons.Add(itemId);
                    ItemsWithDecals.Add(itemId, itemsWithDecals);
                    WriteDecalsToFile(itemId, decalsInfo);
                }
            }
            else
            {
                Logger.Log(LogLevel.Info, "RandomCamo", "Generated camo, no fika", itemId);
                BotWeapons.Add(itemId);
                ItemsWithDecals.Add(itemId, itemsWithDecals);
                WriteDecalsToFile(itemId, decalsInfo);
            }
        }

        public Option<List<DecalInfo>> GenerateRandomCamoForWeapon(WeaponPrefab weaponPrefab, bool allowVideos)
        {
            if (!GetRandomCamo(allowVideos).Some(out var camo))
            {
                return default;
            }
            if (!GetRandomMask(allowVideos).Some(out var mask))
            {
                return default;
            }

            var weaponRoot = GetWeaponRoot(weaponPrefab);
            var decalInfo = GetNewCamoDecalInfo(weaponRoot, 2);

            decalInfo.ColorHSVA.w = RandomFloat(0.7f, 1f);
            decalInfo.TextureUV.x = RandomFloat(-0.5f, 0.5f);
            decalInfo.TextureUV.y = RandomFloat(-0.5f, 0.5f);
            decalInfo.TextureAngle = RandomFloat(-30, 30);
            decalInfo.Texture = camo;
            decalInfo.Mask = mask;
            FixTextureUV(decalInfo);

            // TODO generate a couple of stickers

            return new([decalInfo]);
        }

        private static readonly System.Random random = new();

        public float RandomFloat(float min, float max)
        {
            var t = (float)random.NextDouble();
            return Mathf.LerpUnclamped(min, max, t);
        }

        public bool IsLucky(float chance)
        {
            var t = random.NextDouble();
            return t <= chance;
        }

        public (Vector3 center, Vector3 scale) GetItemBounds(Transform itemRoot)
        {
            var originalPosition = itemRoot.position;
            var originalRotation = itemRoot.rotation;

            itemRoot.position = Vector3.zero;
            itemRoot.rotation = Quaternion.identity;

            var itemBounds = WeaponPreview.GetBounds(itemRoot.gameObject);
            var itemScale = itemRoot.lossyScale.x; // scale is uniform, right?
            var center = itemBounds.center / itemScale;
            var size = itemBounds.size / itemScale;

            itemRoot.position = originalPosition;
            itemRoot.rotation = originalRotation;

            return (center, size);
        }

        public Option<string> GetRandomCamo(bool allowVideos) => GetRandomTexture(Camos, allowVideos);
        public Option<string> GetRandomSticker(bool allowVideos) => GetRandomTexture(Stickers, allowVideos);
        public Option<string> GetRandomMask(bool allowVideos) => GetRandomTexture(Masks, allowVideos);
        public Option<string> GetRandomTexture(string[] array, bool allowVideos)
        {
            // never give builtin pure white texture
            if (array.Length == 1)
            {
                return default;
            }

            const int retries = 3;
            for (var i = 0; i < retries; i++)
            {
                var randomIndex = random.Next(array.Length - 1);
                var randomTextureName = array[randomIndex];
                var textureData = GetTextureData(randomTextureName);
                if (!allowVideos && textureData.Format == DecalTextureFormat.Video)
                {
                    continue;
                }

                return new(randomTextureName);
            }

            return default;
        }

        public bool CanItemHaveDecals(Item item)
        {
            return GetItemType(item).HasValue;
        }

        public Option<ItemType> GetItemType(Item item)
        {
            return item switch
            {
                Weapon => new(ItemType.Weapon),
                Knife => new(ItemType.Knife),
                Headwear => new(ItemType.Headwear),
                FaceCover => new(ItemType.FaceCover),
                SimpleContainer => new(ItemType.Container),
                MobContainer => new(ItemType.Container),
                Armor => new(ItemType.Armor),
                Vest => new(ItemType.Vest),
                Backpack => new(ItemType.Backpack),
                ArmBand => new(ItemType.ArmBand),
                Magazine => new(ItemType.Magazine),
                Headphones => new(ItemType.Headphones),
                _ => CheckForCustomItem(item),
            };
        }

        public Option<ItemType> CheckForCustomItem(Item item)
        {
            if (IsPackNStrapSupportEnabled &&
                item is SearchableItem &&
                item.GetType().FullName == "PackNStrap.Core.Items.CustomBeltItemClass")
            {
                return new(ItemType.PackNStrapCustomBelt);
            }

            return default;
        }

        // Weapons can have painted mags
        public bool CanItemHaveChildItemsWithDecals(Item item)
        {
            return item is Weapon;
        }

		// Shift is needed only on some items and looks broken on others, but why?
        public bool DoesLootItemRequiresDecalShift(Item item)
        {
            return item is Magazine;
        }

        public void OnLootItemSetShift(LootItem lootItem, Vector3 shift)
        {
			// most items have zero shift, this is why only now
			// I have noticed that loot items even have shift

            if (shift == Vector3.zero)
            {
                return;
            }
            if (!DoesLootItemRequiresDecalShift(lootItem.Item))
            {
                return;
            }

            var itemId = GetOriginalItemId(lootItem.ItemId);
            if (!ItemsWithDecals.TryGetValue(itemId, out var itemsWithDecals))
            {
                return;
            }

            var instanceID = lootItem.gameObject.GetInstanceID();
            if (!itemsWithDecals.Items.TryGetValue(instanceID, out var itemWithDecals))
            {
                return;
            }

            // this gets decal transform out of sync with local position in decal info,
            // but its only for loot items, so there wont be issues I hope

            foreach (var decal in itemWithDecals.Decals)
            {
                decal.DecalTransform.localPosition += shift;
            }
        }
    }
}
