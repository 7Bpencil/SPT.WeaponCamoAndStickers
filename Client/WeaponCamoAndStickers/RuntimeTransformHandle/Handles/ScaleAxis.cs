// Copyright (c) 2020 Peter @sHTiF Stefcek
// Copyright (c) 2026 7Bpencil
// SPDX-License-Identifier: MIT

using UnityEngine;

namespace RuntimeHandle
{
	public interface IScaleAxisHandle
	{
		public void OnStartInteraction();
		public void SetScale(float scale);
	}

    public class ScaleAxis : HandleBase
    {
        private const float SIZE = 2;

		private Transform _transformHandle;
		private IScaleAxisHandle _handle;
        private Vector3 _axis;
		private Transform _arm;
		private Transform _tip;
        private float _startOffsetLength;

		public Vector3 Axis => _axis;

        public ScaleAxis Initialize(
			Transform transformHandle,
			Transform scaleHandle,
			IScaleAxisHandle handle,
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

            transform.SetParent(scaleHandle, false);

            {
                var o = new GameObject("Arm");
                o.transform.SetParent(transform, false);
                o.transform.localRotation = Quaternion.FromToRotation(Vector3.up, axis);
                o.AddComponent<MeshRenderer>().material = _material;
                o.AddComponent<MeshFilter>().sharedMesh = armMesh;
                o.AddComponent<MeshCollider>();
				_arm = o.transform;
            }

            {
                var o = new GameObject("Tip");
                o.transform.SetParent(transform, false);
                o.transform.localRotation = Quaternion.FromToRotation(Vector3.up, axis);
                o.transform.localPosition = axis * SIZE;
                o.AddComponent<MeshRenderer>().material = _material;
                o.AddComponent<MeshFilter>().sharedMesh = tipMesh;
                o.AddComponent<MeshCollider>();
				_tip = o.transform;
            }

            return this;
        }

        public void SetHandleVisualScale(float scale)
        {
            _arm.localScale = new Vector3(1, scale, 1);
            _tip.localPosition = _axis * (SIZE * scale);
        }

		public override bool CanInteract(Vector3 hitPoint)
		{
			return true;
		}

        public override void Interact(Ray cameraRay)
        {
            var (position, hitPoint, _) = GetAxisHitPoint(cameraRay, _transformHandle, _axis);
            var offset = hitPoint - position;
			var offsetLength = offset.magnitude;
            var scale = offsetLength / _startOffsetLength;

			_handle.SetScale(scale);

			SetHandleVisualScale(scale);
        }

        public override void StartInteraction(Ray cameraRay)
        {
            var (position, hitPoint, _) = GetAxisHitPoint(cameraRay, _transformHandle, _axis);
            var offset = hitPoint - position;

            _startOffsetLength = offset.magnitude;
			_handle.OnStartInteraction();

			SetHandleVisualScale(1);
        }

        public override void EndInteraction()
		{
			SetHandleVisualScale(1);
		}
    }
}
