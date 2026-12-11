// Copyright (c) 2026 7Bpencil
// SPDX-License-Identifier: Apache-2.0

using RuntimeHandle;
using UnityEngine;

namespace SevenBoldPencil.WeaponCamoAndStickers
{
	public record RotationAxisHandle_TextureAngle(DecalInfo decalInfo, Decal decal, Vector3 perp) : IRotationAxisHandle
	{
		private float _startAngle;

		public Quaternion GetRotation()
		{
			var rotationOffset = UVTools.GetHandleLocalRotation(decalInfo.LocalScale, decalInfo.TextureAngle);
            return decal.DecalTransform.rotation * rotationOffset;
		}

		public void OnStartInteraction()
		{
			_startAngle = decalInfo.TextureAngle;
		}

		public void SetAngle(float angle)
		{
			decalInfo.TextureAngle = _startAngle + angle;
			decal.ChangeTextureAngle(decalInfo.TextureAngle);
		}
	}

    public record TextureAngleHandle(Plugin plugin, string itemId, int decalIndex, DecalInfo decalInfo, Decal decal, CamoEditorResources resources) : ITransformHandle
    {
        public void Init(Transform transformHandle, Camera transformHandleCamera, Transform root)
        {
            var rotationHandleY = new RotationAxisHandle_TextureAngle(decalInfo, decal, Vector3.up);
            var axisY = new GameObject("TextureAngleAxis.Y (XZ)").AddComponent<RotationAxis>().Initialize(transformHandle, transformHandleCamera, root, rotationHandleY, Vector3.up, Color.green, resources.AdvancedHandleShader, resources.RotationAxis);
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
            plugin.ApplyTextureAngle(itemId, decalIndex);
		}
    }
}
