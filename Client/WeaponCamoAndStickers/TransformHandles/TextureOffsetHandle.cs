// Copyright (c) 2026 7Bpencil
// SPDX-License-Identifier: Apache-2.0

using RuntimeHandle;
using SevenBoldPencil.Common;
using UnityEngine;

namespace SevenBoldPencil.WeaponCamoAndStickers
{
	public record PositionAxisHandle_TextureOffset(Vector3 axis1, Vector3 axis2, Vector4 uvAxis1, Vector4 uvAxis2, DecalInfo decalInfo, Decal decal) : IPositionAxisHandle
	{
		private Vector3 _startLocalPosition;
		private Vector4 _startUV;

		public void OnStartInteraction()
		{
			_startLocalPosition = UVTools.GetHandleLocalPosition(decalInfo.TextureUV);
			_startUV = decalInfo.TextureUV;
		}

		public void SetPosition(Vector3 position)
		{
			var newLocalPosition = decal.DecalTransform.InverseTransformPoint(position);
			var delta = newLocalPosition - _startLocalPosition;
			var uvOffset1 = delta.Sum(axis1);
			var uvOffset2 = delta.Sum(axis2);

			var newUV = Vector4.Scale(_startUV, uvAxis1 + uvAxis2) - (uvAxis1 * uvOffset1 + uvAxis2 * uvOffset2);
			var otherUV = Vector4.Scale(_startUV, UVTools.InverseMask(uvAxis1 + uvAxis2));

			decalInfo.TextureUV = otherUV + newUV;
			decal.ChangeTextureUV(decalInfo.TextureUV);
		}
	}

    public record TextureOffsetHandle(Plugin plugin, string itemId, int decalIndex, DecalInfo decalInfo, Decal decal, CamoEditorResources resources) : ITransformHandle
    {
        public void Init(Transform transformHandle, Camera transformHandleCamera, Transform root)
        {
            var positionHandleX = new PositionAxisHandle_TextureOffset(Vector3.right, Vector3.forward, new Vector4(1, 0, 0, 0), new Vector4(0, 1, 0, 0), decalInfo, decal);
            var positionHandleZ = new PositionAxisHandle_TextureOffset(Vector3.forward, Vector3.right, new Vector4(0, 1, 0, 0), new Vector4(1, 0, 0, 0), decalInfo, decal);

            var axisX = new GameObject("TextureOffsetAxis.X").AddComponent<PositionAxis>().Initialize(transformHandle, root, positionHandleX, Vector3.right, Color.red, resources.HandleShader, resources.PositionAxisTip, resources.Arm);
            var axisZ = new GameObject("TextureOffsetAxis.Z").AddComponent<PositionAxis>().Initialize(transformHandle, root, positionHandleZ, Vector3.forward, Color.blue, resources.HandleShader, resources.PositionAxisTip, resources.Arm);
            var planeXZ = new GameObject("TextureOffsetPlane.XZ").AddComponent<PositionPlane>().Initialize(transformHandle, root, positionHandleX, Vector3.right, Vector3.forward, Vector3.up, Color.green, resources.HandleShader, resources.Plane);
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
