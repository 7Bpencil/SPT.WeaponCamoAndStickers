// Copyright (c) 2026 7Bpencil
// SPDX-License-Identifier: Apache-2.0

using EFT.CameraControl;
using SevenBoldPencil.Common;
using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace SevenBoldPencil.WeaponCamoAndStickers
{
	public readonly struct ViewFrustum
	{
	    public readonly Matrix4x4 View;
	    public readonly float Near, Far, TanH, TanV, SecH, SecV;
		public readonly int CullingMask;

		public ViewFrustum(Camera camera)
		{
	        View = camera.worldToCameraMatrix;
	        Near = camera.nearClipPlane;
	        Far = camera.farClipPlane;
			CullingMask = camera.cullingMask;

	        var p = camera.projectionMatrix;

            TanH = Mathf.Abs(1f / p.m00);
            TanV = Mathf.Abs(1f / p.m11);
            SecH = Mathf.Sqrt(1f + TanH * TanH);
            SecV = Mathf.Sqrt(1f + TanV * TanV);
		}

		public static bool TestSphere(in ViewFrustum viewFrustum, Vector3 c, float r)
		{
	        var p = viewFrustum.View.MultiplyPoint3x4(c);
	        var z = -p.z;
	        if (z + r < viewFrustum.Near || z - r > viewFrustum.Far) return false;
            if (Mathf.Abs(p.x) > z * viewFrustum.TanH + r * viewFrustum.SecH) return false;
            if (Mathf.Abs(p.y) > z * viewFrustum.TanV + r * viewFrustum.SecV) return false;
			return true;
		}

		public static bool TestLayer(int cullingMask, int layer)
	    {
	        return (cullingMask & (1 << layer)) != 0;
	    }
	}

	public class DecalRenderer
	{
		public const int DecalBoxPass = 0;
		public const int DecalMeshPass = 1;

		public static readonly int _NormalsCopy = Shader.PropertyToID("_Decal_NormalsCopy");
		public static readonly int _FromObject = Shader.PropertyToID("_Decal_FromObject");

		private Mesh Cube;
		private Dictionary<string, ItemsWithDecals> ItemsWithDecals;
        private Dictionary<int, string> InstanceIdToItemId;
		private Dictionary<Camera, CommandBuffer> CommandBuffers;

		public DecalRenderer(
			Dictionary<string, ItemsWithDecals> itemsWithDecals,
	        Dictionary<int, string> instanceIdToItemId)
		{
			Cube = Resources.GetBuiltinResource<Mesh>("Cube.fbx");
			ItemsWithDecals = itemsWithDecals;
			InstanceIdToItemId = instanceIdToItemId;
			CommandBuffers = new();
			Camera.onPreCull += new Action<Camera>(OnPreCullCameraRender);
			Camera.onPreRender += new Action<Camera>(OnPreCameraRender);
		}

		public void OnPreCullCameraRender(Camera currentCamera)
		{
			if (!CommandBuffers.ContainsKey(currentCamera))
			{
				var commandBuffer = new CommandBuffer();
				commandBuffer.name = "[WeaponCamoAndStickers] Deferred Decals";
				currentCamera.AddCommandBuffer(CameraEvent.BeforeLighting, commandBuffer);
				CommandBuffers.Add(currentCamera, commandBuffer);
			}
		}

		public void OnPreCameraRender(Camera currentCamera)
		{
			if (CommandBuffers.TryGetValue(currentCamera, out var commandBuffer))
			{
				SetupBufferAndDrawDecals(currentCamera, commandBuffer);
			}
		}

		public void SetupBufferAndDrawDecals(Camera currentCamera, CommandBuffer buffer)
		{
			buffer.Clear();
			buffer.GetTemporaryRT(_NormalsCopy, -1, -1);
			buffer.Blit(BuiltinRenderTextureType.GBuffer2, _NormalsCopy);
			buffer.SetRenderTarget
			(
				BuiltinRenderTextureType.GBuffer0,
				BuiltinRenderTextureType.CameraTarget
			);
			DrawAllDecals(currentCamera, buffer);
			buffer.ReleaseTemporaryRT(_NormalsCopy);
		}

		private void DrawAllDecals(Camera currentCamera, CommandBuffer buffer)
		{
			// ItemsWithDecals is a global database, that can have thousands of items,
			// but often only a dozen are in the world at once.
			// InstanceIdToItemId lists only actually spawned instances,
			// so iterating over it is more optimal

			var viewFrustum = new ViewFrustum(currentCamera);
			foreach (var (instanceID, itemId) in InstanceIdToItemId)
			{
				if (ItemsWithDecals.TryGetValue(itemId, out var itemsWithDecals) &&
					itemsWithDecals.Items.TryGetValue(instanceID, out var itemWithDecals))
				{
					var decalsInfo = itemsWithDecals.DecalsInfo;
					DrawDecalsOnItem(itemWithDecals, decalsInfo, viewFrustum, buffer);
				}
			}
		}

		private void DrawDecalsOnItem(ItemWithDecals itemWithDecals, List<DecalInfo> decalsInfo, in ViewFrustum viewFrustum, CommandBuffer buffer)
		{
			var decalsHost = itemWithDecals.DecalsHost;
			var layer = decalsHost.GetGameObjectLayer();
			if (!ViewFrustum.TestLayer(viewFrustum.CullingMask, layer))
			{
				return;
			}

			var (bsCenter, bsRadius) = decalsHost.GetBoundingSphere();
			if (!ViewFrustum.TestSphere(viewFrustum, bsCenter, bsRadius))
			{
				return;
			}

			switch (decalsHost)
			{
				case WeaponDecalsHost weaponDecalsHost: DrawWeaponDecals(weaponDecalsHost, itemWithDecals, decalsInfo, buffer); break;
				case ItemDecalsHost itemDecalsHost: DrawItemDecals(itemDecalsHost, itemWithDecals, decalsInfo, buffer); break;
				case SimpleDecalsHost: DrawBoxDecals(itemWithDecals, decalsInfo, buffer); break;
				case SkinnedDecalsHost: DrawBoxDecals(itemWithDecals, decalsInfo, buffer); break;
				case LootDecalsHost: DrawBoxDecals(itemWithDecals, decalsInfo, buffer); break;
			}
		}

		private void DrawBoxDecals(ItemWithDecals itemWithDecals, List<DecalInfo> decalsInfo, CommandBuffer buffer)
		{
			var decals = itemWithDecals.Decals;
			for (var i = 0; i < decals.Count; i++)
			{
				var decalInfo = decalsInfo[i];
				var decal = decals[i];
				if (decalInfo.IsVisible && decal)
				{
					switch (decalInfo.MirrorMode)
					{
						case DecalMirrorMode.Disabled:
						{
							DrawBoxDecal(decal, decalInfo.OriginMode, buffer);
							break;
						}
						case DecalMirrorMode.Enabled:
						{
							DrawBoxDecal(decal, decalInfo.OriginMode, buffer);
							DrawBoxDecalMirrored(decal, decalInfo.OriginMode, true, buffer);
							break;
						}
						case DecalMirrorMode.EnabledNoFlip:
						{
							DrawBoxDecal(decal, decalInfo.OriginMode, buffer);
							DrawBoxDecalMirrored(decal, decalInfo.OriginMode, false, buffer);
							break;
						}
					}
				}
			}
		}

		private void DrawBoxDecal(Decal decal, DecalOriginMode originMode, CommandBuffer buffer)
		{
			DrawBoxDecal(decal.DecalTransform.localToWorldMatrix, decal.DecalMaterial, originMode, buffer);
		}

		private void DrawBoxDecalMirrored(Decal decal, DecalOriginMode originMode, bool flipHorizontally, CommandBuffer buffer)
		{
			var localPosition = decal.DecalTransform.localPosition;
			var localRotation = decal.DecalTransform.localRotation;
			var localScale = decal.DecalTransform.localScale;
			Plugin.MirrorLeftRight(ref localPosition, ref localRotation, ref localScale, flipHorizontally);

			var localMatrix = Matrix4x4.TRS(localPosition, localRotation, localScale);
			var localToWorldMatrix = decal.DecalRoot.localToWorldMatrix * localMatrix;

			DrawBoxDecal(localToWorldMatrix, decal.DecalMaterial, originMode, buffer);
		}

		private void DrawBoxDecal(in Matrix4x4 localToWorldMatrix, Material material, DecalOriginMode originMode, CommandBuffer buffer)
		{
			if (originMode == DecalOriginMode.Center)
			{
				buffer.DrawMesh(Cube, localToWorldMatrix, material, 0, DecalBoxPass);
			}
			if (originMode == DecalOriginMode.Face)
			{
				var offset = new Vector3(0, -0.5f, 0);
				var resultMatrix = localToWorldMatrix * Matrix4x4.Translate(offset);
				buffer.DrawMesh(Cube, resultMatrix, material, 0, DecalBoxPass);
			}
		}

		private static void DrawWeaponDecals(WeaponDecalsHost weaponDecalsHost, ItemWithDecals itemWithDecals, List<DecalInfo> decalsInfo, CommandBuffer buffer)
		{
			var decals = itemWithDecals.Decals;
			for (var i = 0; i < decals.Count; i++)
			{
				var decalInfo = decalsInfo[i];
				var decal = decals[i];
				if (decalInfo.IsVisible && decal)
				{
					switch (decalInfo.MirrorMode)
					{
						case DecalMirrorMode.Disabled:
						{
							DrawWeaponDecal(decal, decalInfo.OriginMode, decalInfo.IncludedPathsOption, buffer, weaponDecalsHost);
							break;
						}
						case DecalMirrorMode.Enabled:
						{
							DrawWeaponDecal(decal, decalInfo.OriginMode, decalInfo.IncludedPathsOption, buffer, weaponDecalsHost);
							DrawWeaponDecalMirrored(decal, decalInfo.OriginMode, true, decalInfo.IncludedPathsOption, buffer, weaponDecalsHost);
							break;
						}
						case DecalMirrorMode.EnabledNoFlip:
						{
							DrawWeaponDecal(decal, decalInfo.OriginMode, decalInfo.IncludedPathsOption, buffer, weaponDecalsHost);
							DrawWeaponDecalMirrored(decal, decalInfo.OriginMode, false, decalInfo.IncludedPathsOption, buffer, weaponDecalsHost);
							break;
						}
					}
				}
			}
		}

		private static void DrawWeaponDecal(Decal decal, DecalOriginMode originMode, Option<HashSet<string>> includedPathsOption, CommandBuffer buffer, WeaponDecalsHost weaponDecalsHost)
		{
			var localPosition = decal.DecalTransform.localPosition;
			var localRotation = decal.DecalTransform.localRotation;
			var localScale = decal.DecalTransform.localScale;
			DrawWeaponDecal(new(localPosition, localRotation, localScale), decal.DecalMaterial, originMode, includedPathsOption, buffer, weaponDecalsHost);
		}

		private static void DrawWeaponDecalMirrored(Decal decal, DecalOriginMode originMode, bool flipHorizontally, Option<HashSet<string>> includedPathsOption, CommandBuffer buffer, WeaponDecalsHost weaponDecalsHost)
		{
			var localPosition = decal.DecalTransform.localPosition;
			var localRotation = decal.DecalTransform.localRotation;
			var localScale = decal.DecalTransform.localScale;
			Plugin.MirrorLeftRight(ref localPosition, ref localRotation, ref localScale, flipHorizontally);
			DrawWeaponDecal(new(localPosition, localRotation, localScale), decal.DecalMaterial, originMode, includedPathsOption, buffer, weaponDecalsHost);
		}

		public readonly record struct TransformLocal
		(
			Vector3 Position,
			Quaternion Rotation,
			Vector3 Scale
		);

		private static void DrawWeaponDecal(in TransformLocal decalTransformLocal, Material decalMaterial, DecalOriginMode originMode, Option<HashSet<string>> includedPathsOption, CommandBuffer buffer, WeaponDecalsHost weaponDecalsHost)
		{
			var rootToDecal = GetRootToDecal(decalTransformLocal, originMode);
			var hasInclusionMask = includedPathsOption.Some(out var includedPaths);
			foreach (var (renderer, rendererData) in weaponDecalsHost.Renderers)
			{
				if (renderer && renderer.isVisible && (hasInclusionMask && includedPaths.Contains(rendererData.Path) || !hasInclusionMask))
				{
					var fromObject = rootToDecal * rendererData.RendererToRoot;
					if (DecalOverlapsMesh(fromObject, rendererData.MeshBounds))
					{
						buffer.SetGlobalMatrix(_FromObject, fromObject);
						for (var i = 0; i < rendererData.SubMeshesCount; i++)
						{
							buffer.DrawRenderer(renderer, decalMaterial, i, DecalMeshPass);
						}
					}
				}
			}
		}

		public static Matrix4x4 GetRootToDecal(in TransformLocal decalTransformLocal, DecalOriginMode originMode)
		{
			// TODO rootToDecal can be precomputed on closing the editor
			var newLocalPosition = Vector3.zero;
			if (originMode == DecalOriginMode.Center)
			{
				newLocalPosition = decalTransformLocal.Position;
			}
			if (originMode == DecalOriginMode.Face)
			{
				newLocalPosition = decalTransformLocal.Position + decalTransformLocal.Rotation * Vector3.Scale(decalTransformLocal.Scale, new(0, -0.5f, 0));
			}
			var decalToRoot = Matrix4x4.TRS(newLocalPosition, decalTransformLocal.Rotation, decalTransformLocal.Scale);
			var rootToDecal = decalToRoot.inverse;
			return rootToDecal;
		}

		public static bool DecalOverlapsMesh(in Matrix4x4 fromObject, in Bounds meshBounds)
		{
		    var c = fromObject.MultiplyPoint3x4(meshBounds.center);
		    var e = meshBounds.extents;

		    var ex = Mathf.Abs(fromObject.m00) * e.x + Mathf.Abs(fromObject.m01) * e.y + Mathf.Abs(fromObject.m02) * e.z;
		    var ey = Mathf.Abs(fromObject.m10) * e.x + Mathf.Abs(fromObject.m11) * e.y + Mathf.Abs(fromObject.m12) * e.z;
		    var ez = Mathf.Abs(fromObject.m20) * e.x + Mathf.Abs(fromObject.m21) * e.y + Mathf.Abs(fromObject.m22) * e.z;

		    return Mathf.Abs(c.x) <= 0.5f + ex &&
		           Mathf.Abs(c.y) <= 0.5f + ey &&
		           Mathf.Abs(c.z) <= 0.5f + ez;
		}

		public static void DrawItemDecals(ItemDecalsHost itemDecalsHost, ItemWithDecals itemWithDecals, List<DecalInfo> decalsInfo, CommandBuffer buffer)
		{
			var decals = itemWithDecals.Decals;
			for (var i = 0; i < decals.Count; i++)
			{
				var decalInfo = decalsInfo[i];
				var decal = decals[i];
				if (decalInfo.IsVisible && decal)
				{
					switch (decalInfo.MirrorMode)
					{
						case DecalMirrorMode.Disabled:
						{
							DrawItemDecal(decal, decalInfo.OriginMode, buffer, itemDecalsHost);
							break;
						}
						case DecalMirrorMode.Enabled:
						{
							DrawItemDecal(decal, decalInfo.OriginMode, buffer, itemDecalsHost);
							DrawItemDecalMirrored(decal, decalInfo.OriginMode, true, buffer, itemDecalsHost);
							break;
						}
						case DecalMirrorMode.EnabledNoFlip:
						{
							DrawItemDecal(decal, decalInfo.OriginMode, buffer, itemDecalsHost);
							DrawItemDecalMirrored(decal, decalInfo.OriginMode, false, buffer, itemDecalsHost);
							break;
						}
					}
				}
			}
		}

		private static void DrawItemDecal(Decal decal, DecalOriginMode originMode, CommandBuffer buffer, ItemDecalsHost itemDecalsHost)
		{
			var localPosition = decal.DecalTransform.localPosition;
			var localRotation = decal.DecalTransform.localRotation;
			var localScale = decal.DecalTransform.localScale;
			DrawItemDecal(new(localPosition, localRotation, localScale), decal.DecalMaterial, originMode, buffer, itemDecalsHost);
		}

		private static void DrawItemDecalMirrored(Decal decal, DecalOriginMode originMode, bool flipHorizontally, CommandBuffer buffer, ItemDecalsHost itemDecalsHost)
		{
			var localPosition = decal.DecalTransform.localPosition;
			var localRotation = decal.DecalTransform.localRotation;
			var localScale = decal.DecalTransform.localScale;
			Plugin.MirrorLeftRight(ref localPosition, ref localRotation, ref localScale, flipHorizontally);
			DrawItemDecal(new(localPosition, localRotation, localScale), decal.DecalMaterial, originMode, buffer, itemDecalsHost);
		}

		private static void DrawItemDecal(in TransformLocal decalTransformLocal, Material decalMaterial, DecalOriginMode originMode, CommandBuffer buffer, ItemDecalsHost itemDecalsHost)
		{
			var rootToDecal = GetRootToDecal(decalTransformLocal, originMode);
			foreach (var rendererData in itemDecalsHost.Renderers)
			{
				var renderer = rendererData.Renderer;
				if (renderer && renderer.isVisible)
				{
					var fromObject = rootToDecal * rendererData.RendererToRoot;
					if (DecalOverlapsMesh(fromObject, rendererData.MeshBounds))
					{
						buffer.SetGlobalMatrix(_FromObject, fromObject);
						for (var i = 0; i < rendererData.SubMeshesCount; i++)
						{
							buffer.DrawRenderer(renderer, decalMaterial, i, DecalMeshPass);
						}
					}
				}
			}
		}

	}
}
