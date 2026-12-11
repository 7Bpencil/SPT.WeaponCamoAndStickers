// Copyright (c) 2026 7Bpencil
// SPDX-License-Identifier: Apache-2.0

using RuntimeHandle;
using UnityEngine;

namespace SevenBoldPencil.WeaponCamoAndStickers
{
	public record RotationAxisHandle_MaskAngle(DecalInfo decalInfo, Decal decal, Vector3 perp) : IRotationAxisHandle
	{
		private float _startAngle;

		public Quaternion GetRotation()
		{
			var rotationOffset = UVTools.GetHandleLocalRotation(decalInfo.LocalScale, decalInfo.MaskAngle);
            return decal.DecalTransform.rotation * rotationOffset;
		}

		public void OnStartInteraction()
		{
			_startAngle = decalInfo.MaskAngle;
		}

		public void SetAngle(float angle)
		{
			decalInfo.MaskAngle = _startAngle + angle;
			decal.ChangeMaskAngle(decalInfo.MaskAngle);
		}
	}

    public record MaskAngleHandle(Plugin plugin, string itemId, int decalIndex, DecalInfo decalInfo, Decal decal, CamoEditorResources resources) : ITransformHandle
    {
        public void Init(Transform transformHandle, Camera transformHandleCamera, Transform root)
        {
            var rotationHandleY = new RotationAxisHandle_MaskAngle(decalInfo, decal, Vector3.up);
            var axisY = new GameObject("MaskAngleAxis.Y (XZ)").AddComponent<RotationAxis>().Initialize(transformHandle, transformHandleCamera, root, rotationHandleY, Vector3.up, Color.green, resources.AdvancedHandleShader, resources.RotationAxis);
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
            plugin.ApplyMaskAngle(itemId, decalIndex);
		}
    }
}
