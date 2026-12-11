// Copyright (c) 2020 Peter @sHTiF Stefcek
// Copyright (c) 2026 7Bpencil
// SPDX-License-Identifier: MIT

using RuntimeHandle;
using UnityEngine;

namespace SevenBoldPencil.WeaponCamoAndStickers
{
	public record ScaleAxisHandle_Transform(DecalInfo decalInfo, Decal decal, Vector3 scaleMask) : IScaleAxisHandle
	{
        private Vector3 _startLocalScale;

		public void OnStartInteraction()
		{
            _startLocalScale = decal.DecalTransform.localScale;
		}

		public void SetScale(float scale)
		{
			var newLocalScale = ScaleHandle.CalculateScale(_startLocalScale, scaleMask, scale);
			decalInfo.LocalScale = newLocalScale;
			decal.ChangeLocalScale(newLocalScale);
		}
	}

    public record ScaleHandle(Plugin plugin, string itemId, int decalIndex, DecalInfo decalInfo, Decal decal, CamoEditorResources resources) : ITransformHandle
    {
        public void Init(Transform transformHandle, Camera transformHandleCamera, Transform root)
        {
			var scaleHandleX = new ScaleAxisHandle_Transform(decalInfo, decal, Vector3.right);
			var scaleHandleY = new ScaleAxisHandle_Transform(decalInfo, decal, Vector3.up);
			var scaleHandleZ = new ScaleAxisHandle_Transform(decalInfo, decal, Vector3.forward);
			var scaleHandleXZ = new ScaleAxisHandle_Transform(decalInfo, decal, Vector3.right + Vector3.forward);

            var axisX = new GameObject("ScaleAxis.X").AddComponent<ScaleAxis>().Initialize(transformHandle, root, scaleHandleX, Vector3.right, Color.red, resources.HandleShader, resources.ScaleAxisTip, resources.Arm);
            var axisY = new GameObject("ScaleAxis.Y").AddComponent<ScaleAxis>().Initialize(transformHandle, root, scaleHandleY, Vector3.up, Color.green, resources.HandleShader, resources.ScaleAxisTip, resources.Arm);
            var axisZ = new GameObject("ScaleAxis.Z").AddComponent<ScaleAxis>().Initialize(transformHandle, root, scaleHandleZ, Vector3.forward, Color.blue, resources.HandleShader, resources.ScaleAxisTip, resources.Arm);
            var planeXZ = new GameObject("ScalePlane.XZ").AddComponent<ScalePlane>().Initialize(transformHandle, root, scaleHandleXZ, axisX, axisZ, Vector3.up, Color.green, resources.HandleShader, resources.Plane);
        }

        public void Reset(Transform transformHandle)
        {
			transformHandle.parent = decal.DecalRoot;
            transformHandle.localPosition = decal.DecalTransform.localPosition;
            transformHandle.localRotation = decal.DecalTransform.localRotation;
        }

		public static Vector3 CalculateScale(Vector3 startScale, Vector3 mask, float scale)
		{
			return Vector3.Scale(startScale, Vector3.one + mask * (scale - 1));
		}

		public void OnInteractionEnd()
		{
            decalInfo.LocalScale = decal.DecalTransform.localScale;
            plugin.ApplyLocalScale(itemId, decalIndex);
		}
    }
}
