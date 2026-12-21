// Copyright (c) 2026 7Bpencil
// SPDX-License-Identifier: Apache-2.0

using SevenBoldPencil.Common;
using UnityEngine;
using UnityEngine.Rendering;

namespace SevenBoldPencil.WeaponCamoAndStickers
{
	public class Decal : MonoBehaviour
	{
		public static readonly int _StencilType = Shader.PropertyToID("_Decal_StencilType");
		public static readonly int _StencilPassOperation = Shader.PropertyToID("_Decal_StencilPassOperation");
		public static readonly int _MainTex = Shader.PropertyToID("_Decal_MainTex");
		public static readonly int _MainTexUV = Shader.PropertyToID("_Decal_MainTexUV");
		public static readonly int _MaskTex = Shader.PropertyToID("_Decal_MaskTex");
		public static readonly int _MaskTexUV = Shader.PropertyToID("_Decal_MaskTexUV");
		public static readonly int _Color = Shader.PropertyToID("_Decal_Color");
		public static readonly int _Temperature = Shader.PropertyToID("_Decal_Temperature");
    	public static readonly int _MaxAngle = Shader.PropertyToID("_Decal_MaxAngle");
		public static readonly int _BoxSize = Shader.PropertyToID("_Decal_BoxSize");
    	public static readonly int _MainTexRotation = Shader.PropertyToID("_Decal_MainTexRotation");
    	public static readonly int _MaskTexRotation = Shader.PropertyToID("_Decal_MaskTexRotation");

		public Material DecalMaterial;
		public LocalKeyword DecalMaterialKeywordErase;
		public LocalKeyword DecalMaterialKeywordOne;
		public LocalKeyword DecalMaterialKeywordTwo;
		public LocalKeyword DecalMaterialKeywordSix;
		public Transform DecalTransform;
		public Transform DecalRoot;

		public void Init(DecalInfo info, Transform root, Shader shader)
		{
			DecalMaterial = new Material(shader);
			DecalMaterialKeywordErase = new LocalKeyword(shader, "_DECAL_ERASE");
			DecalMaterialKeywordOne = new LocalKeyword(shader, "_DECAL_SIDES_ONE");
			DecalMaterialKeywordTwo = new LocalKeyword(shader, "_DECAL_SIDES_BOTH");
			DecalMaterialKeywordSix = new LocalKeyword(shader, "_DECAL_SIDES_TRIPLANAR");
			DecalTransform = transform;
			DecalRoot = root;

            DecalTransform.parent = DecalRoot;
			DecalTransform.localPosition = info.LocalPosition;
			DecalTransform.localEulerAngles = info.LocalEulerAngles;
			ChangeLocalScale(info.LocalScale);

			ChangeTextureUV(info.TextureUV);
			ChangeTextureAngle(info.TextureAngle);
			ChangeMaskUV(info.MaskUV);
			ChangeMaskAngle(info.MaskAngle);
			ChangeColor(info.ColorHSVA);
			ChangeMaxAngle(info.MaxAngle);
			ChangePaintMode(info.PaintMode);
			ChangeStencilType(info.StencilType);
			ChangeProjectionMode(info.ProjectionMode);

			DecalMaterial.SetColor(_Temperature, new Color(0.1f, 1, 1, 0));
		}

		public void ChangeRoot(Transform root)
		{
			DecalRoot = root;
            DecalTransform.parent = DecalRoot;
		}

		public void ChangeLocalScale(Vector3 localScale)
		{
			var boxSize = new Vector3
			(
				Mathf.Abs(localScale.x),
				Mathf.Abs(localScale.y),
				Mathf.Abs(localScale.z)
			);
			DecalTransform.localScale = localScale;
			DecalMaterial.SetVector(_BoxSize, boxSize);
		}

        public void ChangeTexture(Texture diffuse)
        {
            DecalMaterial.SetTexture(_MainTex, diffuse);
        }

		public void ChangeTextureUV(Vector4 uv)
		{
			DecalMaterial.SetVector(_MainTexUV, uv);
		}

		public void ChangeTextureAngle(float angle)
		{
			var rotationVector = UVTools.GetRotationVector(angle);
            DecalMaterial.SetVector(_MainTexRotation, rotationVector);
		}

        public void ChangeMask(Texture mask)
        {
            DecalMaterial.SetTexture(_MaskTex, mask);
        }

		public void ChangeMaskAngle(float angle)
		{
			var rotationVector = UVTools.GetRotationVector(angle);
            DecalMaterial.SetVector(_MaskTexRotation, rotationVector);
		}

		public void ChangeMaskUV(Vector4 uv)
		{
			DecalMaterial.SetVector(_MaskTexUV, uv);
		}

        public void ChangeColor(Vector4 colorHSVA)
        {
			DecalMaterial.SetColor(_Color, colorHSVA.HSVAtoRGBA());
        }

        public void ChangeMaxAngle(float maxAngle)
        {
            DecalMaterial.SetFloat(_MaxAngle, maxAngle);
        }

		public void ChangePaintMode(DecalPaintMode paintMode)
		{
			if (paintMode == DecalPaintMode.Paint)
			{
	            DecalMaterial.SetFloat(_StencilPassOperation, (int)StencilOp.Keep);
				DecalMaterial.DisableKeyword(DecalMaterialKeywordErase);
			}
			if (paintMode == DecalPaintMode.Erase)
			{
				// decals are rendered only on fragments with stencil == 2,
				// erase downs that number to 1 (same as hands),
				// preventing other decals from rendering

	            DecalMaterial.SetFloat(_StencilPassOperation, (int)StencilOp.DecrementWrap);
				DecalMaterial.EnableKeyword(DecalMaterialKeywordErase);
			}
		}

		public void ChangeStencilType(byte stencilType)
		{
            DecalMaterial.SetFloat(_StencilType, stencilType);
		}

		public void OnDestroy()
		{
			if (DecalMaterial)
			{
				GameObject.Destroy(DecalMaterial);
			}
		}

		public void ChangeProjectionMode(DecalProjectionMode projectionMode)
		{
			switch (projectionMode)
			{
				case DecalProjectionMode.One:
				{
					DecalMaterial.SetKeyword(DecalMaterialKeywordOne, true);
					DecalMaterial.SetKeyword(DecalMaterialKeywordTwo, false);
					DecalMaterial.SetKeyword(DecalMaterialKeywordSix, false);
					break;
				}
				case DecalProjectionMode.Two:
				{
					DecalMaterial.SetKeyword(DecalMaterialKeywordOne, false);
					DecalMaterial.SetKeyword(DecalMaterialKeywordTwo, true);
					DecalMaterial.SetKeyword(DecalMaterialKeywordSix, false);
					break;
				}
				case DecalProjectionMode.Six:
				{
					DecalMaterial.SetKeyword(DecalMaterialKeywordOne, false);
					DecalMaterial.SetKeyword(DecalMaterialKeywordTwo, false);
					DecalMaterial.SetKeyword(DecalMaterialKeywordSix, true);
					break;
				}
			}
		}
	}
}
