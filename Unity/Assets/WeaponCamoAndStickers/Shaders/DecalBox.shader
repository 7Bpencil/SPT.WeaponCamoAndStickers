// Copyright (c) 2026 7Bpencil
// SPDX-License-Identifier: Apache-2.0

Shader "WeaponCamoAndStickers/DecalBox" {
    Properties {
        [MaterialEnum(Static, 0, Characters, 1, Hands, 2)] _Decal_StencilType ("_StencilType", Float) = 2
        [MaterialEnum(Keep, 0, DecrementWrap, 7)] _Decal_StencilPassOperation ("Stencil Pass Operation", Float) = 0
        _Decal_MainTex ("Diffuse", 2D) = "white" {}
        _Decal_MainTexUV ("Diffuse UV", Vector) = (0, 0, 1, 1)
        _Decal_MaskTex ("Mask", 2D) = "white" {}
        _Decal_MaskTexUV ("Mask UV", Vector) = (0, 0, 1, 1)
        _Decal_Color ("Main color", Color) = (1, 1, 1, 1)
        _Decal_Temperature ("_Temperature(min, max, factor)", Vector) = (0.1, 0.13, 0.33, 0)
        _Decal_MaxAngle ("Max angle", Range(-0.1, 1.1)) = -0.1
    }
    SubShader {
        Pass {
            Name ""
            Tags { "LIGHTMODE" = "DEFERRED" }
            Blend SrcAlpha OneMinusSrcAlpha

            // this combination prevents decal disappearing
            // when camera gets inside decal cube and/or
            // really close to weapon mesh and/or
            // is viewed under really acute grazing angles

            Cull Off
            ZClip False
            ZTest Always
            ZWrite Off

            // _StencilType:
            // 1: equipment (clothes/helmet/armor/rig/backpack)
            // 2: hands/weapon (but we patch hands to be 1)
            // 0: everything else

            Stencil {
                Ref [_Decal_StencilType]
                ReadMask 3
                WriteMask 3
                Comp Equal
                Pass [_Decal_StencilPassOperation]
            }
            CGPROGRAM

            #include "UnityCG.cginc"
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_local _ DECAL_ERASE

            struct appdata
            {
                float4 vertex : POSITION;
            };

            struct v2f
            {
                float4 position : SV_POSITION;
                float4 screenPosition : TEXCOORD0;
                float3 worldPositionVS : TEXCOORD1;
                float3 objectAxisY : TEXCOORD2;
            };

            struct fout
            {
                float4 sv_target : SV_Target;
            };

            v2f vert(appdata v)
            {
                v2f o;

                float4 worldPosition = mul(unity_ObjectToWorld, v.vertex);
                o.position = mul(unity_MatrixVP, worldPosition);
                o.screenPosition = ComputeScreenPos(o.position);
                o.worldPositionVS = mul(unity_MatrixV, worldPosition).xyz * float3(-1, -1, 1);
                o.objectAxisY = unity_ObjectToWorld._m01_m11_m21;

                return o;
            }

            float4 _Decal_Color;
            float4 _Decal_MainTexUV;
            float4 _Decal_MaskTexUV;
            float4 _Decal_Temperature;
            float _Decal_MaxAngle;
            float _ThermalVisionOn;

            sampler2D _CameraDepthTexture;
            sampler2D _Decal_NormalsCopy;
            sampler2D _Decal_MainTex;
            sampler2D _Decal_MaskTex;

            float _Decal_AspectRatio;
            float2 _Decal_MainTexRotation;
            float2 _Decal_MaskTexRotation;

            float2 rotate(float2 vec, float2 rot)
            {
                return float2(
                    rot.x * vec.x - rot.y * vec.y,
                    rot.y * vec.x + rot.x * vec.y
                );
            }

            float2 transformUV(float2 uv, float2 rot, float2 offset, float2 scale, float aspect)
            {
                uv += offset;
                uv.x *= aspect;
                uv = rotate(uv, rot);
                uv.x /= aspect;
                uv *= scale;
                uv += 0.5;
                return uv;
            }

            fout frag(v2f i)
            {
                fout o;

                float2 screenUV = i.screenPosition.xy / i.screenPosition.ww;
                float3 viewRay = i.worldPositionVS * (_ProjectionParams.z / i.worldPositionVS.z);
                float3 viewPosition = viewRay * Linear01Depth(tex2D(_CameraDepthTexture, screenUV));
                float3 worldPosition = mul(unity_CameraToWorld, float4(viewPosition, 1));
                float3 localPosition = mul(unity_WorldToObject, float4(worldPosition, 1));

                clip(0.5 - abs(localPosition));

                float3 axisY = normalize(i.objectAxisY);
                float3 normal = tex2D(_Decal_NormalsCopy, screenUV) * 2 - 1;
                float facing = dot(normal, axisY);
#if DECAL_ERASE
                clip(facing - -0.1);

                float2 uvY = localPosition.xz;
                float2 maskUV = transformUV(uvY, _Decal_MaskTexRotation, _Decal_MaskTexUV.xy, _Decal_MaskTexUV.zw, _Decal_AspectRatio);
                float maskAlpha = tex2D(_Decal_MaskTex, maskUV).a;

                clip(maskAlpha - _Decal_MaxAngle);

                o.sv_target = 0;
#else
                clip(facing - _Decal_MaxAngle);

                float2 uvY = localPosition.xz;
                float2 mainUV = transformUV(uvY, _Decal_MainTexRotation, _Decal_MainTexUV.xy, _Decal_MainTexUV.zw, _Decal_AspectRatio);
                float2 maskUV = transformUV(uvY, _Decal_MaskTexRotation, _Decal_MaskTexUV.xy, _Decal_MaskTexUV.zw, _Decal_AspectRatio);

                float4 visibleColor = tex2D(_Decal_MainTex, mainUV) * tex2D(_Decal_MaskTex, maskUV) * _Decal_Color;

                if (_ThermalVisionOn > 0)
                {
                    o.sv_target.xyz = clamp(visibleColor.xyz * _Decal_Temperature.z, _Decal_Temperature.x, _Decal_Temperature.y) + _Decal_Temperature.w;
                }
                else
                {
                    o.sv_target.xyz = visibleColor.xyz;
                }

                o.sv_target.w = visibleColor.w;
#endif
                return o;
            }
            ENDCG
        }
    }
}
