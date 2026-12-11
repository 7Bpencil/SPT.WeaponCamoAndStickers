// Copyright (c) 2026 7Bpencil
// SPDX-License-Identifier: Apache-2.0

using RuntimeHandle;
using UnityEngine;

namespace SevenBoldPencil.WeaponCamoAndStickers
{
	public record ScaleAxisHandle_MaskTiling(DecalInfo decalInfo, Decal decal, Vector2 uvScaleMask) : IScaleAxisHandle
	{
		private Vector4 _startUV;

		public void OnStartInteraction()
		{
			_startUV = decalInfo.MaskUV;
		}

		public void SetScale(float scale)
		{
			decalInfo.MaskUV = UVTools.ScaleUV(_startUV, uvScaleMask, scale);
			decal.ChangeMaskUV(decalInfo.MaskUV);
		}
	}

    public record MaskTilingHandle(Plugin plugin, string itemId, int decalIndex, DecalInfo decalInfo, Decal decal, CamoEditorResources resources) : ITransformHandle
    {
        public void Init(Transform transformHandle, Camera transformHandleCamera, Transform root)
        {
            var scaleHandleX = new ScaleAxisHandle_MaskTiling(decalInfo, decal, Vector2.right);
            var scaleHandleZ = new ScaleAxisHandle_MaskTiling(decalInfo, decal, Vector2.up);
			var scaleHandleXZ = new ScaleAxisHandle_MaskTiling(decalInfo, decal, Vector2.right + Vector2.up);

            var axisX = new GameObject("MaskTilingAxis.X").AddComponent<ScaleAxis>().Initialize(transformHandle, root, scaleHandleX, Vector3.right, Color.red, resources.HandleShader, resources.ScaleAxisTip, resources.Arm);
            var axisZ = new GameObject("MaskTilingAxis.Z").AddComponent<ScaleAxis>().Initialize(transformHandle, root, scaleHandleZ, Vector3.forward, Color.blue, resources.HandleShader, resources.ScaleAxisTip, resources.Arm);
            var planeXZ = new GameObject("MaskTilingPlane.XZ").AddComponent<ScalePlane>().Initialize(transformHandle, root, scaleHandleXZ, axisX, axisZ, Vector3.up, Color.green, resources.HandleShader, resources.Plane);
        }

        public void Reset(Transform transformHandle)
        {
			var rotationOffset = UVTools.GetHandleLocalRotation(decalInfo.LocalScale, decalInfo.MaskAngle);
			transformHandle.parent = decal.DecalRoot;
			transformHandle.position = UVTools.GetHandlePosition(decal, decalInfo.MaskUV);
            transformHandle.localRotation = decal.DecalTransform.localRotation * rotationOffset;
        }

		public void OnInteractionEnd()
		{
            plugin.ApplyMaskUV(itemId, decalIndex);
		}
    }
}
