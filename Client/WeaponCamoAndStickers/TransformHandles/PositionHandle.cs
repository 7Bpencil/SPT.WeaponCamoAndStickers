// Copyright (c) 2020 Peter @sHTiF Stefcek
// Copyright (c) 2026 7Bpencil
// SPDX-License-Identifier: MIT

using RuntimeHandle;
using UnityEngine;

namespace SevenBoldPencil.WeaponCamoAndStickers
{
	public record PositionAxisHandle_Tranform(Transform target) : IPositionAxisHandle
	{
		public void OnStartInteraction()
		{

		}

		public void SetPosition(Vector3 position)
		{
            target.position = position;
		}
	}

    public record PositionHandle(Plugin plugin, string itemId, int decalIndex, DecalInfo decalInfo, Decal decal, CamoEditorResources resources) : ITransformHandle
    {
        public void Init(Transform transformHandle, Camera transformHandleCamera, Transform root)
        {
			var axisHandle = new PositionAxisHandle_Tranform(decal.DecalTransform);

            var axisX = new GameObject("PositionAxis.X").AddComponent<PositionAxis>().Initialize(transformHandle, root, axisHandle, Vector3.right, Color.red, resources.HandleShader, resources.PositionAxisTip, resources.Arm);
            var axisY = new GameObject("PositionAxis.Y").AddComponent<PositionAxis>().Initialize(transformHandle, root, axisHandle, Vector3.up, Color.green, resources.HandleShader, resources.PositionAxisTip, resources.Arm);
            var axisZ = new GameObject("PositionAxis.Z").AddComponent<PositionAxis>().Initialize(transformHandle, root, axisHandle, Vector3.forward, Color.blue, resources.HandleShader, resources.PositionAxisTip, resources.Arm);

            var planeXY = new GameObject("PositionPlane.XY").AddComponent<PositionPlane>().Initialize(transformHandle, root, axisHandle, Vector3.right, Vector3.up, Vector3.forward, Color.blue, resources.HandleShader, resources.Plane);
            var planeYZ = new GameObject("PositionPlane.YZ").AddComponent<PositionPlane>().Initialize(transformHandle, root, axisHandle, Vector3.up, Vector3.forward, Vector3.right, Color.red, resources.HandleShader, resources.Plane);
            var planeXZ = new GameObject("PositionPlane.XZ").AddComponent<PositionPlane>().Initialize(transformHandle, root, axisHandle, Vector3.right, Vector3.forward, Vector3.up, Color.green, resources.HandleShader, resources.Plane);
        }

        public void Reset(Transform transformHandle)
		{
			transformHandle.parent = decal.DecalRoot;
            transformHandle.localPosition = decal.DecalTransform.localPosition;
            transformHandle.localRotation = decal.DecalTransform.localRotation;
		}

		public void OnInteractionEnd()
		{
            decalInfo.LocalPosition = decal.DecalTransform.localPosition;
            plugin.ApplyLocalPosition(itemId, decalIndex);
		}
    }
}
