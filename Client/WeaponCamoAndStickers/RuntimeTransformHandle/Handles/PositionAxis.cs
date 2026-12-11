// Copyright (c) 2020 Peter @sHTiF Stefcek
// Copyright (c) 2026 7Bpencil
// SPDX-License-Identifier: MIT

using UnityEngine;

namespace RuntimeHandle
{
	public interface IPositionAxisHandle
	{
		public void OnStartInteraction();
		public void SetPosition(Vector3 position);
	}

    public class PositionAxis : HandleBase
    {
		private Transform _transformHandle;
		private IPositionAxisHandle _handle;
        private Vector3 _axis;
        private float _offsetLength;

        public PositionAxis Initialize(
			Transform transformHandle,
			Transform positionHandle,
			IPositionAxisHandle handle,
			Vector3 axis,
			Color color,
			Shader handleShader,
			Mesh tipMesh,
			Mesh armMesh)
        {
			_transformHandle = transformHandle;
			_handle = handle;
            _axis = axis;

            Init(handleShader, color);

            transform.SetParent(positionHandle, false);

            {
                var o = new GameObject("Arm");
                o.transform.SetParent(transform, false);
                o.transform.localRotation = Quaternion.FromToRotation(Vector3.up, axis);
                o.AddComponent<MeshRenderer>().material = _material;
                o.AddComponent<MeshFilter>().sharedMesh = armMesh;
                o.AddComponent<MeshCollider>();
            }

            {
                var o = new GameObject("Tip");
                o.transform.SetParent(transform, false);
                o.transform.localRotation = Quaternion.FromToRotation(Vector3.up, _axis);
                o.transform.localPosition = axis * 2;
                o.AddComponent<MeshRenderer>().material = _material;
                o.AddComponent<MeshFilter>().sharedMesh = tipMesh;
                o.AddComponent<MeshCollider>();
            }

            return this;
        }

		public override bool CanInteract(Vector3 hitPoint)
		{
			return true;
		}

        public override void Interact(Ray cameraRay)
        {
			var (_, hitPoint, raxis) = GetAxisHitPoint(cameraRay, _transformHandle, _axis);
            var offset = raxis * _offsetLength;
            var newPosition = hitPoint - offset;

			_handle.SetPosition(newPosition);
            _transformHandle.position = newPosition;
        }

        public override void StartInteraction(Ray cameraRay)
        {
			var (position, hitPoint, _) = GetAxisHitPoint(cameraRay, _transformHandle, _axis);
            var offset = hitPoint - position;

            _offsetLength = offset.magnitude;
			_handle.OnStartInteraction();
        }

        public override void EndInteraction()
        {

        }
    }
}
