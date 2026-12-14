// Copyright (c) 2026 7Bpencil
// SPDX-License-Identifier: Apache-2.0

Shader "WeaponCamoAndStickers/Decal" {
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
        _Decal_BlendSharpness ("Triplanar blend sharpness", Range(1, 16)) = 4
    }
    SubShader {
        CGINCLUDE
        #include "UnityCG.cginc"

        struct fout
        {
            float4 sv_target : SV_Target;
        };

        float4 _Decal_Color;
        float4 _Decal_MainTexUV;
        float4 _Decal_MaskTexUV;
        float4 _Decal_Temperature;
        float _Decal_MaxAngle;
        float _Decal_BlendSharpness;
        float _ThermalVisionOn;

        sampler2D _Decal_MainTex;
        sampler2D _Decal_MaskTex;

        float3 _Decal_BoxSize;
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

        float2 MainUV(float2 p, float2 scaleMul, float aspect)
        {
            return transformUV(p, _Decal_MainTexRotation, _Decal_MainTexUV.xy, _Decal_MainTexUV.zw * scaleMul, aspect);
        }

        float2 MaskUV(float2 p, float2 scaleMul, float aspect)
        {
            return transformUV(p, _Decal_MaskTexRotation, _Decal_MaskTexUV.xy, _Decal_MaskTexUV.zw * scaleMul, aspect);
        }

        float4 SampleDecal(float2 p, float2 scaleMul, float aspect)
        {
            return tex2D(_Decal_MainTex, MainUV(p, scaleMul, aspect)) * tex2D(_Decal_MaskTex, MaskUV(p, scaleMul, aspect)) * _Decal_Color;
        }

        float SampleMaskAlpha(float2 p, float2 scaleMul, float aspect)
        {
            return tex2D(_Decal_MaskTex, MaskUV(p, scaleMul, aspect)).a;
        }

        fout ToOutput(float4 visibleColor)
        {
            fout o;

            if (_ThermalVisionOn > 0)
            {
                o.sv_target.xyz = clamp(visibleColor.xyz * _Decal_Temperature.z, _Decal_Temperature.x, _Decal_Temperature.y) + _Decal_Temperature.w;
            }
            else
            {
                o.sv_target.xyz = visibleColor.xyz;
            }

            o.sv_target.w = visibleColor.w;

            return o;
        }

        fout ToEraseOutput()
        {
            fout o;
            o.sv_target = 0;
            return o;
        }

        fout ShadeDecalTriplanar(float3 decalPos, float3 normalDS)
        {
            float3 w = pow(abs(normalDS), _Decal_BlendSharpness);
            w /= max(w.x + w.y + w.z, 1e-5);

            float3 s = 2 * step(0, normalDS) - 1;

            float2 uvX = float2(decalPos.y * s.x, decalPos.z);
            float2 uvY = float2(decalPos.x, decalPos.z);
            float2 uvZ = float2(decalPos.x * s.z, decalPos.y);

            float2 scaleY = float2(1, 1);
            float2 scaleX = float2(_Decal_BoxSize.y / _Decal_BoxSize.x, 1);
            float2 scaleZ = float2(1, _Decal_BoxSize.y / _Decal_BoxSize.z);

            float aspectY = _Decal_BoxSize.x / _Decal_BoxSize.z;
            float aspectX = _Decal_BoxSize.y / _Decal_BoxSize.z;
            float aspectZ = _Decal_BoxSize.x / _Decal_BoxSize.y;
#if _DECAL_ERASE
            float maskAlpha = w.x * SampleMaskAlpha(uvX, scaleX, aspectX)
                            + w.y * SampleMaskAlpha(uvY, scaleY, aspectY)
                            + w.z * SampleMaskAlpha(uvZ, scaleZ, aspectZ);

            clip(maskAlpha - _Decal_MaxAngle);

            return ToEraseOutput();
#else
            float4 visibleColor = w.x * SampleDecal(uvX, scaleX, aspectX)
                                + w.y * SampleDecal(uvY, scaleY, aspectY)
                                + w.z * SampleDecal(uvZ, scaleZ, aspectZ);

            return ToOutput(visibleColor);
#endif
        }

        fout ShadeDecal(float3 decalPos, float facing)
        {
#if _DECAL_SIDES_BOTH
            facing = abs(facing);
#endif
#if _DECAL_ERASE
            clip(facing - -0.1);
#else
            clip(facing - _Decal_MaxAngle);
#endif
            float2 uvY = decalPos.xz;
            float aspect = _Decal_BoxSize.x / _Decal_BoxSize.z;
#if _DECAL_ERASE
            float maskAlpha = SampleMaskAlpha(uvY, float2(1, 1), aspect);

            clip(maskAlpha - _Decal_MaxAngle);

            return ToEraseOutput();
#else
            return ToOutput(SampleDecal(uvY, float2(1, 1), aspect));
#endif
        }
        ENDCG

        Pass {
            Name "Box"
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

            Stencil {
                Ref [_Decal_StencilType]
                ReadMask 3
                WriteMask 3
                Comp Equal
                Pass [_Decal_StencilPassOperation]
            }

            CGPROGRAM
            #pragma vertex vert_box
            #pragma fragment frag_box
            #pragma multi_compile_local _ _DECAL_ERASE
            #pragma multi_compile_local _DECAL_SIDES_ONE _DECAL_SIDES_BOTH _DECAL_SIDES_TRIPLANAR

            struct appdata_box
            {
                float4 vertex : POSITION;
            };

            struct v2f_box
            {
                float4 position : SV_POSITION;
                float4 screenPosition : TEXCOORD0;
                float3 worldPositionVS : TEXCOORD1;
            };

            sampler2D _CameraDepthTexture;
            sampler2D _Decal_NormalsCopy;

            v2f_box vert_box(appdata_box v)
            {
                v2f_box o;

                float4 worldPosition = mul(unity_ObjectToWorld, v.vertex);
                o.position = mul(unity_MatrixVP, worldPosition);
                o.screenPosition = ComputeScreenPos(o.position);
                o.worldPositionVS = mul(unity_MatrixV, worldPosition).xyz * float3(-1, -1, 1);

                return o;
            }

            fout frag_box(v2f_box i)
            {
                float2 screenUV = i.screenPosition.xy / i.screenPosition.ww;
                float3 viewRay = i.worldPositionVS * (_ProjectionParams.z / i.worldPositionVS.z);
                float3 viewPosition = viewRay * Linear01Depth(tex2D(_CameraDepthTexture, screenUV));
                float3 worldPosition = mul(unity_CameraToWorld, float4(viewPosition, 1));
                float3 localPosition = mul(unity_WorldToObject, float4(worldPosition, 1));

                clip(0.5 - abs(localPosition));

                float3 normal = tex2D(_Decal_NormalsCopy, screenUV).xyz * 2 - 1;

                float3 axisY = normalize(unity_WorldToObject[1].xyz);
#if _DECAL_SIDES_TRIPLANAR
                float3 axisX = normalize(unity_WorldToObject[0].xyz);
                float3 axisZ = normalize(unity_WorldToObject[2].xyz);

                float3 normalDS = float3(dot(normal, axisX), dot(normal, axisY), dot(normal, axisZ));

                return ShadeDecalTriplanar(localPosition, normalDS);
#else
                return ShadeDecal(localPosition, dot(normal, axisY));
#endif
            }
            ENDCG
        }

        Pass {
            Name "Mesh"
            Tags { "LIGHTMODE" = "DEFERRED" }
            Blend SrcAlpha OneMinusSrcAlpha

            ZWrite Off
            Offset -1, -1

            Stencil {
                Ref [_Decal_StencilType]
                ReadMask 3
                WriteMask 3
                Comp Equal
                Pass [_Decal_StencilPassOperation]
            }

            CGPROGRAM
            #pragma vertex vert_mesh
            #pragma fragment frag_mesh
            #pragma multi_compile_local _ _DECAL_ERASE
            #pragma multi_compile_local _DECAL_SIDES_ONE _DECAL_SIDES_BOTH _DECAL_SIDES_TRIPLANAR

            struct appdata_mesh
            {
                float4 vertex : POSITION;
                float3 normal : NORMAL;
            };

            struct v2f_mesh
            {
                float4 position : SV_POSITION;
                float3 decalPos : TEXCOORD0;
                float3 normalWS : TEXCOORD1;
            };

            float4x4 _Decal_FromObject;

            v2f_mesh vert_mesh(appdata_mesh v)
            {
                v2f_mesh o;

                float3 worldPos = mul(unity_ObjectToWorld, v.vertex).xyz;
                o.position = mul(unity_MatrixVP, float4(worldPos, 1));
                o.decalPos = mul(_Decal_FromObject, float4(v.vertex.xyz, 1)).xyz;
                o.normalWS = UnityObjectToWorldNormal(v.normal);

                return o;
            }

            fout frag_mesh(v2f_mesh i)
            {
                clip(0.5 - abs(i.decalPos));

                float3 normal = normalize(i.normalWS);

                float3 axisY = UnityObjectToWorldNormal(_Decal_FromObject[1].xyz);
#if _DECAL_SIDES_TRIPLANAR
                float3 axisX = UnityObjectToWorldNormal(_Decal_FromObject[0].xyz);
                float3 axisZ = UnityObjectToWorldNormal(_Decal_FromObject[2].xyz);

                float3 normalDS = float3(dot(normal, axisX), dot(normal, axisY), dot(normal, axisZ));

                return ShadeDecalTriplanar(i.decalPos, normalDS);
#else
                return ShadeDecal(i.decalPos, dot(normal, axisY));
#endif
            }
            ENDCG
        }
    }
}
