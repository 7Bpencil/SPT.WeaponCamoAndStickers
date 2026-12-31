// Copyright (c) 2026 7Bpencil
// SPDX-License-Identifier: Apache-2.0

using EFT.AssetsManager;
using EFT.InventoryLogic;
using EFT.UI.DragAndDrop;
using Il2CppInterop.Runtime;
using SPTushonka.Reflection.Patching;
using HarmonyLib;
using System;
using System.Collections.Generic;
using System.Reflection;
using UnityEngine;

namespace SevenBoldPencil.WeaponCamoAndStickers
{
	public static class ItemIcons
	{
		// Icons are cached (on disk too) by item hash, so changed items need a different hash.
		// Any part of the item can be changed, so check them all: patching IconsHash.HashForItem
		// would be simpler, but in 5.0 it is inlined and never gets called
		public static int GetSaveTimeHash(Item item, Func<string, long> getSaveTime)
		{
			var saveTime = getSaveTime(item.Id);
			var result = saveTime == 0 ? 0 : GetSaveTimeInt(saveTime);
			if (item is CompoundItem compoundItem)
			{
				foreach (var slot in compoundItem.Slots)
				{
					var containedItem = slot.ContainedItem;
					if (containedItem != null)
					{
						result = unchecked(result + GetSaveTimeHash(containedItem, getSaveTime) * 31);
					}
				}
			}
			return result;
		}

		// all this to fit SaveTime inside int
		public static int GetSaveTimeInt(long saveTime)
		{
			var newStartPoint = new DateTime(2026, 1, 1, 0, 0, 0, DateTimeKind.Utc);
			var newStartPointOffset = new DateTimeOffset(newStartPoint).ToUnixTimeMilliseconds();
			return (int)((saveTime - newStartPointOffset) / 1000);
		}

		// visible cells keep the old icon until somebody asks them to refresh
		public static void Refresh(HashSet<string> changedItems)
		{
			foreach (var itemViewObject in UnityEngine.Object.FindObjectsByType(Il2CppType.Of<ItemView>(), FindObjectsInactive.Include))
			{
				var itemView = itemViewObject.TryCast<ItemView>();
				if (itemView != null && itemView.Item != null && ContainsAny(itemView.Item, changedItems))
				{
					itemView.RefreshIcon();
				}
			}
		}

		private static bool ContainsAny(Item item, HashSet<string> itemIds)
		{
			if (itemIds.Contains(item.Id))
			{
				return true;
			}
			if (item is CompoundItem compoundItem)
			{
				foreach (var slot in compoundItem.Slots)
				{
					var containedItem = slot.ContainedItem;
					if (containedItem != null && ContainsAny(containedItem, itemIds))
					{
						return true;
					}
				}
			}
			return false;
		}
	}

	public class Patch_IconsHash_GetItemHash : ModulePatch
	{
        protected override MethodBase GetTargetMethod()
        {
            return AccessTools.Method(typeof(IconsHash), nameof(IconsHash.GetItemHash));
        }

        [PatchPostfix]
        public static void Postfix(Item item, ref int __result)
		{
			if (item != null && Plugin.Instance.HasAnyItemsWithDecals())
			{
				__result ^= ItemIcons.GetSaveTimeHash(item, Plugin.Instance.GetDecalsSaveTime);
			}
		}
	}

	// one of the next two methods is always called right before IconCamera.Render,
	// which doesnt know what model it renders, so remember it here
	public class Patch_ItemIconCreator_PoseModelByPivot : ModulePatch
	{
        protected override MethodBase GetTargetMethod()
        {
            return AccessTools.Method(typeof(ItemIconCreator), nameof(ItemIconCreator.PoseModelByPivot));
        }

        [PatchPrefix]
        public static void Prefix(GameObject model)
		{
			Patch_IconCamera_Render.Model = model;
		}
	}

	public class Patch_ItemIconCreator_PoseModelByBounds : ModulePatch
	{
        protected override MethodBase GetTargetMethod()
        {
            return AccessTools.Method(typeof(ItemIconCreator), nameof(ItemIconCreator.PoseModelByBounds));
        }

        [PatchPrefix]
        public static void Prefix(GameObject model)
		{
			Patch_IconCamera_Render.Model = model;
		}
	}

	// by default icon camera is forward rendering with orthographic projection,
	// but decals can only work in deferred rendering, so we have to switch camera renderingPath,
	// but deferred rendering doesnt work with orthographic projection for Unity reasons,
	// so we have to also switch to perspective, and change camera position/fov to keep object size the same
	public class Patch_IconCamera_Render : ModulePatch
	{
		public static GameObject Model;

        protected override MethodBase GetTargetMethod()
        {
            return AccessTools.Method(typeof(IconCamera), nameof(IconCamera.Render));
        }

        [PatchPrefix]
        public static bool Prefix(IconCamera __instance, ref IntVec2 size, ref Texture2D __result)
		{
			var model = Model;
			Model = null;

			if (!model || !Plugin.Instance.HasAnyItemsWithDecals())
			{
				return true;
			}

			if (!Plugin.Instance.HasModelDecals(model))
			{
				return true;
			}

			__result = Render(__instance, model, size);
			return false;
		}

		public static Texture2D Render(IconCamera iconCamera, GameObject model, IntVec2 size)
		{
			var camera = iconCamera.CameraObject;
			var cameraTransform = camera.transform;
			var modelTransform = model.transform;
			var width = size.X * 2;
			var height = size.Y * 2;

			foreach (var light in iconCamera._cameraLights)
			{
				light.enabled = true;
			}

			var originalParent = modelTransform.parent;
			var originalModelPosition = modelTransform.localPosition;
			var originalModelRotation = modelTransform.localRotation;
			var originalModelScale = modelTransform.localScale;
			var originalPosition = cameraTransform.position;
			var originalOrthographic = camera.orthographic;
			var originalRenderingPath = camera.renderingPath;
			var originalFov = camera.fieldOfView;
			var originalNearClip = camera.nearClipPlane;
			var originalFarClip = camera.farClipPlane;
			var originalActive = RenderTexture.active;
			var originalDepthTextureMode = camera.depthTextureMode;

			// depth is 24, because original 16 has no stencil
			var textureDouble = RenderTexture.GetTemporary(width, height, 24, RenderTextureFormat.ARGB32, RenderTextureReadWrite.Default, 8);
			var texture = RenderTexture.GetTemporary(size.X, size.Y);

			try
			{
				camera.gameObject.SetActive(true);
				iconCamera._iconShadow.SetTexDimension(width, height);
				modelTransform.SetParent(null, worldPositionStays: true); // they keep model as child of camera

				var targetDistance = 200f; // by default distance is around 1, make it 200 to maintain "orthographic" look
				var targetRadius = 10f; // very conservative
				var currentDistance = (modelTransform.position - originalPosition).magnitude;

				camera.fieldOfView = 2 * Mathf.Atan2(camera.orthographicSize, targetDistance) * Mathf.Rad2Deg;
				camera.orthographic = false;
				camera.renderingPath = RenderingPath.DeferredShading;
				camera.depthTextureMode = originalDepthTextureMode | DepthTextureMode.Depth; // box decals read it
				cameraTransform.position = originalPosition - cameraTransform.forward * (targetDistance - currentDistance);
				camera.farClipPlane = targetDistance + targetRadius;
				camera.nearClipPlane = targetDistance - targetRadius;
				camera.targetTexture = textureDouble;
				camera.Render();

				RenderTexture.active = texture;
				GL.Clear(true, true, Color.clear);
				Graphics.Blit(textureDouble, texture);
				return iconCamera.CopyRenderTextureToTexture(texture, size.X, size.Y);
			}
			finally
			{
				camera.targetTexture = null;
				camera.orthographic = originalOrthographic;
				camera.renderingPath = originalRenderingPath;
				camera.depthTextureMode = originalDepthTextureMode;
				camera.fieldOfView = originalFov;
				camera.nearClipPlane = originalNearClip;
				camera.farClipPlane = originalFarClip;
				cameraTransform.position = originalPosition;
				modelTransform.SetParent(originalParent, worldPositionStays: false);
				modelTransform.localPosition = originalModelPosition;
				modelTransform.localRotation = originalModelRotation;
				modelTransform.localScale = originalModelScale;
				RenderTexture.active = originalActive;
				RenderTexture.ReleaseTemporary(textureDouble);
				RenderTexture.ReleaseTemporary(texture);
				camera.gameObject.SetActive(false);
			}
		}
	}
}
