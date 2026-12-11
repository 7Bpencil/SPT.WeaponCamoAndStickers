// Copyright (c) 2026 7Bpencil
// SPDX-License-Identifier: Apache-2.0

using RuntimeHandle;
using UnityEngine;

namespace SevenBoldPencil.WeaponCamoAndStickers
{
	public record ScaleAxisHandle_TextureTiling(DecalInfo decalInfo, Decal decal, Vector2 uvScaleMask) : IScaleAxisHandle
	{
		private Vector4 _startUV;

		public void OnStartInteraction()
		{
			_startUV = decalInfo.TextureUV;
		}

		public void SetScale(float scale)
		{
			decalInfo.TextureUV = UVTools.ScaleUV(_startUV, uvScaleMask, scale);
			decal.ChangeTextureUV(decalInfo.TextureUV);
		}
	}

    public class TextureTilingHandle(Plugin plugin, string itemId, int decalIndex, DecalInfo decalInfo, Decal decal, CamoEditorResources resources) : ITransformHandle
    {
        public void Init(Transform transformHandle, Camera transformHandleCamera, Transform root)
        {
            var scaleHandleX = new ScaleAxisHandle_TextureTiling(decalInfo, decal, Vector2.right);
            var scaleHandleZ = new ScaleAxisHandle_TextureTiling(decalInfo, decal, Vector2.up);
			var scaleHandleXZ = new ScaleAxisHandle_TextureTiling(decalInfo, decal, Vector2.right + Vector2.up);

            var axisX = new GameObject("TextureTilingAxis.X").AddComponent<ScaleAxis>().Initialize(transformHandle, root, scaleHandleX, Vector3.right, Color.red, resources.HandleShader, resources.ScaleAxisTip, resources.Arm);
            var axisZ = new GameObject("TextureTilingAxis.Z").AddComponent<ScaleAxis>().Initialize(transformHandle, root, scaleHandleZ, Vector3.forward, Color.blue, resources.HandleShader, resources.ScaleAxisTip, resources.Arm);
            var planeXZ = new GameObject("TextureTilingPlane.XZ").AddComponent<ScalePlane>().Initialize(transformHandle, root, scaleHandleXZ, axisX, axisZ, Vector3.up, Color.green, resources.HandleShader, resources.Plane);
        }

        public void Reset(Transform transformHandle)
        {
			var rotationOffset = UVTools.GetHandleLocalRotation(decalInfo.LocalScale, decalInfo.TextureAngle);
			transformHandle.parent = decal.DecalRoot;
			transformHandle.position = UVTools.GetHandlePosition(decal, decalInfo.TextureUV);
            transformHandle.localRotation = decal.DecalTransform.localRotation * rotationOffset;
        }

		public void OnInteractionEnd()
		{
            plugin.ApplyTextureUV(itemId, decalIndex);
		}
    }
}
