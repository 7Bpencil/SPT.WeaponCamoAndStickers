// Copyright (c) 2020 Peter @sHTiF Stefcek
// Copyright (c) 2026 7Bpencil
// SPDX-License-Identifier: MIT

using RuntimeHandle;
using UnityEngine;

namespace SevenBoldPencil.WeaponCamoAndStickers
{
	public record RotationAxisHandle_Transform(Transform target, Vector3 perp) : IRotationAxisHandle
	{
		private Quaternion _startLocalRotation;

		public Vector3 GetPosition()
		{
			return target.position;
		}

		public Quaternion GetRotation()
		{
            return target.rotation;
		}

		public void OnStartInteraction()
		{
			_startLocalRotation = target.localRotation;
		}

		public void SetAngle(float angle)
		{
			target.localRotation = _startLocalRotation * Quaternion.AngleAxis(angle, perp);
		}
	}

    public record RotationHandle(Plugin plugin, string itemId, int decalIndex, DecalInfo decalInfo, Decal decal, CamoEditorResources resources) : ITransformHandle
    {
        public void Init(Transform transformHandle, Camera transformHandleCamera, Transform root)
        {
			var rotationHandleX = new RotationAxisHandle_Transform(decal.DecalTransform, Vector3.right);
			var rotationHandleY = new RotationAxisHandle_Transform(decal.DecalTransform, Vector3.up);
			var rotationHandleZ = new RotationAxisHandle_Transform(decal.DecalTransform, Vector3.forward);

            var axisX = new GameObject("RotationAxis.X (YZ)").AddComponent<RotationAxis>().Initialize(transformHandle, transformHandleCamera, root, rotationHandleX, Vector3.right, Color.red, resources.AdvancedHandleShader, resources.RotationAxis);
            var axisY = new GameObject("RotationAxis.Y (XZ)").AddComponent<RotationAxis>().Initialize(transformHandle, transformHandleCamera, root, rotationHandleY, Vector3.up, Color.green, resources.AdvancedHandleShader, resources.RotationAxis);
            var axisZ = new GameObject("RotationAxis.Z (XY)").AddComponent<RotationAxis>().Initialize(transformHandle, transformHandleCamera, root, rotationHandleZ, Vector3.forward, Color.blue, resources.AdvancedHandleShader, resources.RotationAxis);
        }

        public void Reset(Transform transformHandle)
		{
			transformHandle.parent = decal.DecalRoot;
            transformHandle.localPosition = decal.DecalTransform.localPosition;
            transformHandle.localRotation = decal.DecalTransform.localRotation;
		}

		public void OnInteractionEnd()
		{
            decalInfo.LocalEulerAngles = decal.DecalTransform.localEulerAngles;
            plugin.ApplyLocalEulerAngles(itemId, decalIndex);
		}
    }
}
