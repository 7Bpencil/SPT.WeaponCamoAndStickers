// Copyright (c) 2026 7Bpencil
// SPDX-License-Identifier: Apache-2.0

using Comfort.Common;
using Diz.Skinning;
using Diz.Jobs;
using EFT;
using EFT.AssetsManager;
using EFT.Interactive;
using EFT.InventoryLogic;
using EFT.CameraControl;
using EFT.Visual;
using EFT.UI;
using EFT.UI.WeaponModding;
using SevenBoldPencil.Common;
using System;
using System.IO;
using System.Reflection;
using System.Threading;
using System.Threading.Tasks;
using System.Collections.Generic;
using SPTushonka.Reflection.Patching;
using HarmonyLib;
using UnityEngine;
using SPTushonka.Reflection.Il2Cpp;

namespace SevenBoldPencil.WeaponCamoAndStickers
{
	// this method tries to initialize gui for all slots in weapon,
	// pretend that there are no slots when applying paint to not obscure view
	public class Patch_ItemObserveScreen_CreateModSlotViews<T> : ModulePatch
	{
        protected override MethodBase GetTargetMethod()
        {
            return AccessTools.DeclaredMethod(typeof(T), "CreateModSlotViews");
        }

        [PatchPrefix]
        public static bool Prefix()
		{
			return !Plugin.Instance.IsWaitingForWeaponPreview();
		}
	}

	public class Patch_WeaponPreview_CG_SetupItemPreview_method_1 : ModulePatch
	{
        protected override MethodBase GetTargetMethod()
        {
            return AccessTools.Method(typeof(WeaponPreview.__c__DisplayClass23_0), nameof(WeaponPreview.__c__DisplayClass23_0.Method_Internal_Void_Token_IEasyBundle_0));
        }

        [PatchPostfix]
        public static void Postfix(WeaponPreview.__c__DisplayClass23_0 __instance)
        {
			// this called when WeaponPreview is opened and fully initialized,
			// WeaponPreview is used both by weapon modding screen and item overview
   			var weaponPreview = __instance.__4__this;
			var item = weaponPreview._currentItem;
			if (item == null)
			{
				return;
			}
			if (!Plugin.Instance.CanItemHaveDecals(item))
			{
				return;
			}
			if (TryGetAssetPoolObject(weaponPreview, out var assetPoolObject, out var previewPivot))
			{
				Plugin.Instance.OnWeaponPreviewOpened(item, assetPoolObject, weaponPreview.Rotator, previewPivot, weaponPreview.WeaponPreviewCamera);
			}
		}

		public static bool TryGetAssetPoolObject(WeaponPreview weaponPreview, out AssetPoolObject assetPoolObject, out PreviewPivot previewPivot)
		{
			// it takes time to load gameObjects so if you ask too early they will be null
			var itemGO = weaponPreview._originalObject;

			if (itemGO &&
				itemGO.TryGetComponent<AssetPoolObject>(out assetPoolObject) &&
				itemGO.TryGetComponent<PreviewPivot>(out previewPivot))
			{
				return true;
			}

			assetPoolObject = default;
			previewPivot = default;
			return false;
		}
	}

	public class Patch_WeaponPreview_Rotate : ModulePatch
	{
        protected override MethodBase GetTargetMethod()
        {
            return AccessTools.Method(typeof(WeaponPreview), nameof(WeaponPreview.Rotate));
        }

        [PatchPrefix]
        public static bool Prefix(WeaponPreview __instance)
		{
			var item = __instance._currentItem;
			if (item != null)
			{
				return Plugin.Instance.CanWeaponPreviewRotate();
			}

			return true;
		}
	}

	public class Patch_ScrollTrigger_OnScroll : ModulePatch
	{
        protected override MethodBase GetTargetMethod()
        {
            return AccessTools.Method(typeof(ScrollTrigger), nameof(ScrollTrigger.OnScroll));
        }

        [PatchPrefix]
        public static bool Prefix()
		{
			return Plugin.Instance.CanScroll();
		}
	}

	// adds APPLY PAINT button to interaction menu
	public class Patch_ItemUiContext_GetItemContextInteractions : ModulePatch
	{
	    protected override MethodBase GetTargetMethod()
	    {
	        return AccessTools.Method(typeof(ItemUiContext), nameof(ItemUiContext.GetItemContextInteractions));
	    }

	    [PatchPostfix]
	    private static void Postfix(ContextInteractions<EItemInfoButton> __result, ItemUiContext __instance, DragItemContext itemContext)
	    {
			if (itemContext.ViewType != EItemViewType.Inventory)
			{
				return;
			}
			if (InRaid())
			{
				return;
			}

			var interactions = __result._dynamicInteractions;
			var item = itemContext.Item;

			var key = "APPLY PAINT";
			var icon = EFTHardSettings.Instance.StaticIcons.WishlistSprites[EWishlistGroup.Other];
	        interactions[key] = new Custom_DynamicContextInteraction(item.Id, key, () => OpenApplyPaintWindow(__result), icon)
			{
				NonInteractiveTooltip = Plugin.Instance.CanItemHaveDecals(item)
					? default
					: new(new FailedResult("Only following items can be painted: Weapons, Magazines, Knives, Helmets, Facemasks, Containers, Vests, Backpacks, Armbands, Headphones, Battle Belts")),
			};
	    }

	    public static bool InRaid()
	    {
	        var instance = Singleton<AbstractGame>.Instance;
	        return instance != null && instance.InRaid;
	    }

		public static void OpenApplyPaintWindow(ContextInteractions<EItemInfoButton> result)
		{
			if (result is InventoryItemContextInteractions gclass)
			{
				Plugin.Instance.WaitForWeaponPreview();
				gclass.ButtonItemOverlook();
			}
		}
	}

	public class Custom_DynamicContextInteraction : DynamicContextInteraction
	{
		public Option<FailedResult> NonInteractiveTooltip;
		public Custom_DynamicContextInteraction(string id, string key, Action callback, Sprite icon) : base(id, key, callback, icon, default(Il2CppSystem.Enum), "") {}
	}

	// here custom buttons are actually constructed
	public class Patch_InteractionButtonsContainer_CreateDynamicContextButton : ModulePatch
	{
	    protected override MethodBase GetTargetMethod()
	    {
	        return AccessTools.Method(typeof(InteractionButtonsContainer), nameof(InteractionButtonsContainer.CreateDynamicContextButton));
	    }

	    [PatchPrefix]
	    private static bool Prefix(InteractionButtonsContainer __instance, DynamicContextInteraction interaction)
	    {
	        if (interaction is Custom_DynamicContextInteraction customInteraction)
	        {
				AddButton(__instance, __instance._buttonTemplate, __instance._buttonsContainer, customInteraction);
	            return false;
	        }
	        return true;
	    }

		private static void AddButton(InteractionButtonsContainer instance, SimpleContextMenuButton buttonTemplate, RectTransform buttonsContainer, Custom_DynamicContextInteraction interaction)
		{
	        var button = instance.CreateContextButton
			(
	            interaction.Key,
	            interaction.Key,
	            buttonTemplate,
	            buttonsContainer,
	            interaction.Icon,
	            () => { if (!interaction.NonInteractiveTooltip.HasValue) { interaction.Execute(); } },
	            () => { }
	        );
	        button.SetButtonInteraction(interaction.NonInteractiveTooltip.HasValue ? interaction.NonInteractiveTooltip.Value : SuccessfulResult.New);
	        instance.BindButton(button);
		}
	}

	public class Patch_ItemObserveScreen_Close<T> : ModulePatch
	{
        protected override MethodBase GetTargetMethod()
        {
            return AccessTools.DeclaredMethod(typeof(T), "Close");
        }

        [PatchPrefix]
        public static void Prefix()
		{
			Plugin.Instance.CloseCamoEditor();
		}
	}

	public class Patch_ObjectsFactory_CreateItemAsync : ModulePatch
	{
        protected override MethodBase GetTargetMethod()
        {
            return AccessTools.Method(typeof(ObjectsFactory), nameof(ObjectsFactory.CreateItemAsync));
        }

        [PatchPostfix]
        public static void Postfix(ref Il2CppSystem.Threading.Tasks.Task<GameObject> __result, Item item)
		{
			if (Plugin.Instance.HasDecals(item).Some(out var itemType))
			{
				__result = WrapTask(__result, item, itemType).ToIl2Cpp();
			}
		}

	    private static async Task<GameObject> WrapTask(Il2CppSystem.Threading.Tasks.Task<GameObject> task, Item item, ItemType itemType)
	    {
	        var itemGameObject = await task;
			if (itemGameObject)
			{
				Plugin.Instance.OnCreatedItemGameObject(item, itemType, itemGameObject);
			}
			return itemGameObject;
	    }
	}

	public class Patch_WeaponPrefab_InitHotObjects : ModulePatch
	{
        protected override MethodBase GetTargetMethod()
        {
            return AccessTools.Method(typeof(WeaponPrefab), nameof(WeaponPrefab.InitHotObjects));
        }

        [PatchPostfix]
        public static void Postfix(WeaponPrefab __instance)
		{
			// this is the old way of tracking when weapon spawns (when decals were only for weapons),
			// but for some reason new way doesn't work for bots, so reintroduce it back,
			// OnItemPrefabCreated safely catches multiple inits anyway

			var item = __instance._weaponData;
			if (item != null)
			{
				Plugin.Instance.OnDecalsHostCreated_Weapon(item.Id, ItemType.Weapon, __instance);
			}
		}
	}

	public class Patch_Firearms_SetupMod : ModulePatch
	{
        protected override MethodBase GetTargetMethod()
        {
            return AccessTools.Method(typeof(Firearms), nameof(Firearms.SetupMod));
        }

        [PatchPostfix]
        private static void Postfix(Firearms __instance, Slot slot, GameObject modObject)
		{
			Plugin.Instance.OnSetupMod(__instance, slot, modObject);
		}
	}

	public class Patch_Firearms_RemoveMod : ModulePatch
	{
        protected override MethodBase GetTargetMethod()
        {
            return AccessTools.Method(typeof(Firearms), nameof(Firearms.RemoveMod));
        }

        [PatchPrefix]
        private static void Prefix(out Option<WeaponDecalsHost> __state, Firearms __instance, Slot slot)
		{
			__state = Plugin.Instance.OnRemoveMod_Prefix(__instance, slot);
		}

        [PatchPostfix]
        private static void Postfix(Option<WeaponDecalsHost> __state, Firearms __instance, Slot slot)
		{
			if (__state.Some(out var state))
			{
				Plugin.Instance.OnRemoveMod_Postfix(__instance, slot, state);
			}
		}
	}

	public class Patch_PlayerBody_SlotView_CreateAndParent : ModulePatch
	{
        protected override MethodBase GetTargetMethod()
        {
            return AccessTools.Method(typeof(PlayerBody.SlotView), nameof(PlayerBody.SlotView.CreateAndParent));
        }

        // The game parents a slot's model after awaiting its bundles and pool; when the raid ended meanwhile the model is
        // null and the original throws. Without a patch that exception stays in the slot's loading task, through ours it
        // is logged as an error
        [PatchPrefix]
        public static bool Prefix(GameObject model)
		{
			return model != null;
		}

        [PatchPostfix]
        public static void Postfix(PlayerBody playerBody, GameObject model)
		{
			if (playerBody != null && model != null)
			{
				Plugin.Instance.OnEquippedInSlot(playerBody, model);
			}
		}
	}

	public class Patch_AssetPoolObject_ReturnToPool : ModulePatch
	{
        protected override MethodBase GetTargetMethod()
        {
            return AccessTools.Method(typeof(AssetPoolObject), nameof(AssetPoolObject.ReturnToPool));
        }

        [PatchPrefix]
        public static void Prefix(AssetPoolObject __instance)
		{
			Plugin.Instance.OnItemDestroyed(__instance);
		}
	}

	public class Patch_AssetPoolObject_OnDestroy : ModulePatch
	{
        protected override MethodBase GetTargetMethod()
        {
            return AccessTools.Method(typeof(AssetPoolObject), nameof(AssetPoolObject.OnDestroy));
        }

        [PatchPrefix]
        public static void Prefix(AssetPoolObject __instance)
		{
			Plugin.Instance.OnItemDestroyed(__instance);
		}
	}

	// this is the method that inits skin and has access to skin id and body part
	public class Patch_PlayerBody_SetSkin_CreateItem : ModulePatch
	{
        protected override MethodBase GetTargetMethod()
        {
            return AccessTools.Method(typeof(PlayerBody), nameof(PlayerBody.SetSkin));
        }

        [PatchPostfix]
        public static void Postfix(PlayerBody __instance, Il2CppSystem.Collections.Generic.KeyValuePair<EBodyModelPart, ResourceKey> part, Skeleton skeleton)
		{
			string profileId = default;

			// for some reason parent can be null at this moment,
			// usually this happens in Overall screen,
			// I guess it gets parented to PlayerModelView later
			var parent = __instance.transform.parent;
			if (parent)
			{
				// We dont support changed materials on bots at this moment.
				// AI has AccountId = "0",
				// you would think that better way is to check player.IsAI,
				// but it set to false even on AI at this stage in initialization.
				if (parent.TryGetComponent<Player>(out var player) && player.AccountId != "0")
				{
					// we are in raid or walking in hideout
					profileId = player.ProfileId;
				}
			}
			else
			{
				// profile is null in character creation screen
	    		if (TarkovApplication.Exist(out var tarkovApplication) &&
					tarkovApplication.Session != null &&
					tarkovApplication.Session.Profile != null)
	            {
					// we are in hideout ui screens
		            profileId = tarkovApplication.Session.Profile.Id;
	            }
			}

			if (profileId != default)
			{
				var skinId = __instance.BodyCustomization[part.Key];
				var skin = __instance.BodySkins[part.Key];
				Plugin.Instance.OnSkinCreated(profileId, skinId, skin, skeleton);
			}
		}
	}

	// this is used right before lodded skin is destroyed
	public class Patch_LoddedSkin_Unskin : ModulePatch
	{
        protected override MethodBase GetTargetMethod()
        {
            return AccessTools.Method(typeof(LoddedSkin), nameof(LoddedSkin.Unskin));
        }

        [PatchPrefix]
        public static void Prefix(LoddedSkin __instance)
		{
			Plugin.Instance.OnSkinDestroyed(__instance);
		}
	}

	// this method is used everywhere to clone items:
	// - hideout shooting range
	// - raid loading screen
	// - raid exit screen
	// - profile overview screen
	public class Patch_ItemExtensions_CloneItemInternal : ModulePatch
	{
        protected override MethodBase GetTargetMethod()
        {
			Type[] parameters = null;
			Type[] generics = [typeof(Item)];
            return AccessTools.Method(typeof(ItemExtensions), nameof(ItemExtensions.CloneItemInternal), parameters, generics);
        }

        [PatchPostfix]
        public static void Postfix(Item __result, Item originalItem, IDatabaseIdGenerator idGenerator = null, bool skipInvisibleContent = false, bool resetSpawnedInSession = false)
		{
			if (Plugin.Instance.CanItemHaveDecals(originalItem))
			{
				Plugin.Instance.OnCloneItem(originalItem.Id, __result.Id);
			}
		}
	}

	// this method is used everywhere to set cursor visible or invisible
	public class Patch_ClientApplicationInitOperation_CursorVisibilityChangedHandler : ModulePatch
	{
        protected override MethodBase GetTargetMethod()
        {
            return AccessTools.Method(typeof(ClientApplicationInitOperation), nameof(ClientApplicationInitOperation.CursorVisibilityChangedHandler));
        }

        [PatchPrefix]
        public static bool Prefix(ClientApplicationInitOperation __instance, bool isCursorVisible)
		{
			if (!isCursorVisible)
			{
				return Plugin.Instance.CanHideCursor();
			}

			return true;
		}
	}

	public class Patch_PlayerBody_SetSkin : ModulePatch
	{
		public static readonly int _StencilType = Shader.PropertyToID("_StencilType");

        protected override MethodBase GetTargetMethod()
        {
            return AccessTools.Method(typeof(PlayerBody), nameof(PlayerBody.SetSkin));
        }

        [PatchPostfix]
        public static void Postfix(PlayerBody __instance, Il2CppSystem.Collections.Generic.KeyValuePair<EBodyModelPart, ResourceKey> part, Skeleton skeleton)
		{
			var skin = __instance.BodySkins[part.Key];
			foreach (var lod in skin._lods)
			{
				var skinnedMeshRenderer = lod.SkinnedMeshRenderer;
                foreach (var material in skinnedMeshRenderer.sharedMaterials)
                {
					var shaderName = material.shader.name;
					if (shaderName == "p0/Reflective/Bumped Specular SMap" ||
						shaderName == "p0/Reflective/Bumped Specular SMap_Decal")
					{
						// weapons and mods have _StencilType = 2,
						// equipment (including helmets) have _StencilType = 1,
						// cases have _StencilType = 0,
						// map environment decals and bullet holes target _StencilType = 0,
						// which means to keep head clean from helmet decals, we should set it stencil to 0,
						// which means to keep hands and body clean from weapon decals, we should set it stencil to 1
						// would be nice to set all body parts to 0, but then environment decals will be projected
						// on legs and hands which is noticable

						if (part.Key == EBodyModelPart.Head)
						{
							material.SetFloat(_StencilType, 0);
						}
						else
						{
							material.SetFloat(_StencilType, 1);
						}
					}
                }
			}
		}
	}

	// I am pretty certain all bot spawning functions eventually lead to this method
	public class Patch_BotCreatorClient_CreateBot : ModulePatch
	{
        protected override MethodBase GetTargetMethod()
        {
            return AccessTools.Method(typeof(BotCreatorClient), nameof(BotCreatorClient.CreateBot));
        }

        [PatchPrefix]
        public static void Prefix(Profile profile)
		{
			var spawnChance = Plugin.Instance.GetCamoSpawnChanceFromBotRole(profile.Info.Settings.Role);
			if (spawnChance <= 0)
			{
				return;
			}

			// GetPlayerItems is pretty expensive, so should be avoided when possible
            var equipmentItems = profile.Inventory.GetPlayerItems(EPlayerItems.Equipment);
            foreach (var item in equipmentItems)
            {
				// only weapons get randomized camos
                if (item is Weapon)
                {
					Plugin.Instance.QueueWeaponForRandomCamoGeneration(item.Id, spawnChance);
				}
            }
		}
	}

	public class Patch_LootItem_SetShift : ModulePatch
	{
        protected override MethodBase GetTargetMethod()
        {
            return AccessTools.Method(typeof(LootItem), nameof(LootItem.SetShift));
        }

        [PatchPostfix]
        public static void Postfix(LootItem __instance, Vector3 shift)
		{
			Plugin.Instance.OnLootItemSetShift(__instance, shift);
		}
	}

	public class Patch_BaseLocalGame_GameEnd : ModulePatch
	{
        protected override MethodBase GetTargetMethod()
        {
            return AccessTools.Method(typeof(BaseLocalGame<EftGamePlayerOwner>), nameof(BaseLocalGame<EftGamePlayerOwner>.GameEnd));
        }

        [PatchPrefix]
		private static void Prefix()
		{
			Plugin.Instance.ClearBotWeapons();
		}
	}
}
