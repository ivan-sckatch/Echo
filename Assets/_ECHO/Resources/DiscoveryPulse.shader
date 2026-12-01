Shader "ECHO/Discovery Pulse"
{
    Properties
    {
        [HDR] _Tint ("Tint", Color) = (1,1,1,1)
        [HideInInspector] _DepthTest ("Depth test", Float) = 4
        [HideInInspector] _Mode ("Mode", Float) = 0
        [HideInInspector] _WaveStart ("Room entry and cumulative distance", Vector) = (0,0,0,0)
        [HideInInspector] _Radius ("Pulse radius", Float) = 0
        [HideInInspector] _RoomMin ("Room minimum", Vector) = (0,0,0,0)
        [HideInInspector] _RoomMax ("Room maximum", Vector) = (0,0,0,0)
        [HideInInspector] _SurfaceHeights ("Floor and ceiling heights", Vector) = (0,0,0,0)
        [HideInInspector] _CeilingTiming ("Last wall arrival, return end and far corner", Vector) = (0,0,0,0)
        [HideInInspector] _OpeningCount ("Openings", Float) = 0
        [HideInInspector] _DetourCount ("Detours", Float) = 0
        [HideInInspector] _SignalAge ("Cable signal age", Float) = -1
        [HideInInspector] _RouteStart ("Route start and offset", Vector) = (0,0,0,0)
        [HideInInspector] _RouteDirection ("Route direction", Vector) = (0,0,0,0)
    }
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "Queue"="Transparent" "RenderType"="Transparent" }
        Pass
        {
            Blend SrcAlpha OneMinusSrcAlpha
            ZWrite Off
            ZTest [_DepthTest]
            Cull Off
            HLSLPROGRAM
            #pragma target 3.5
            #pragma vertex Vert
            #pragma fragment Frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            CBUFFER_START(UnityPerMaterial)
                float4 _Tint, _WaveStart, _RouteStart, _RouteDirection;
                float4 _RoomMin, _RoomMax, _SurfaceHeights, _CeilingTiming;
                float4 _Openings[16], _Detours[16];
                float _Radius, _Mode, _SignalAge, _OpeningCount, _DetourCount;
            CBUFFER_END

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float3 positionWS : TEXCOORD0;
                float2 grid : TEXCOORD1;
            };

            Varyings Vert(float3 positionOS : POSITION, float2 uv : TEXCOORD0)
            {
                Varyings output;
                output.positionWS = TransformObjectToWorld(positionOS);
                output.positionCS = TransformWorldToHClip(output.positionWS);
                output.grid = uv;
                return output;
            }

            float WallTopArrival(float floorDistance)
            {
                // Keep the wall fronts close enough to meet on the ceiling as one return.
                return _CeilingTiming.x - .1 * (_CeilingTiming.z - floorDistance);
            }

            float FloorDistance(float2 floorPosition)
            {
                return _WaveStart.w + distance(floorPosition, _WaveStart.xz);
            }

            float SurfaceDistance(float3 world, float surface)
            {
                float2 delta = world.xz - _WaveStart.xz;
                if (surface < .5) return FloorDistance(world.xz);
                if (surface < 4.5)
                {
                    float floorDistance = FloorDistance(world.xz);
                    float rise = saturate((world.y - _SurfaceHeights.x) / (_SurfaceHeights.y - _SurfaceHeights.x));
                    return lerp(floorDistance, WallTopArrival(floorDistance), rise);
                }

                // Continue along the same radial direction, folding the path over
                // the rim and back towards the point directly above the launch.
                float radialDistance = length(delta);
                if (radialDistance < .0001) return _CeilingTiming.y;
                float2 direction = delta / radialDistance;
                float2 wall = lerp(_WaveStart.xz - _RoomMin.xz, _RoomMax.xz - _WaveStart.xz, step(0, direction));
                float2 toWall = wall / max(abs(direction), .0001);
                float rim = min(toWall.x, toWall.y);
                float inward = 1 - saturate(radialDistance / max(rim, .0001));
                return lerp(WallTopArrival(FloorDistance(_WaveStart.xz + direction * rim)), _CeilingTiming.y, inward);
            }

            half4 Frag(Varyings input) : SV_Target
            {
                half4 tint = _Tint;
                float2 floorPosition = input.positionWS.xz;
                if (_Mode > 1.5)
                {
                    tint.a *= smoothstep(-.04, .13, _Radius - FloorDistance(floorPosition));
                    if (_SignalAge >= 0)
                    {
                        float along = _RouteStart.w + dot(floorPosition - _RouteStart.xz, _RouteDirection.xz);
                        float packet = 1 - smoothstep(.04, .9, abs(along - 12 * _SignalAge));
                        tint.rgb += packet * half3(.48, .85, .34);
                    }
                }
                else if (_Mode > .5)
                {
                    float across = input.grid.y < 2.5 ? input.positionWS.z : input.positionWS.x;
                    for (int i = 0; i < (int)_OpeningCount; i++)
                    {
                        float4 opening = _Openings[i];
                        if (abs(input.grid.y - opening.w) < .5 && input.positionWS.y < opening.z)
                            clip(abs(across - opening.x) - opening.y);
                    }
                    float arrival = SurfaceDistance(input.positionWS, input.grid.y);
                    float rim = 0;
                    for (int d = 0; d < (int)_DetourCount; d++)
                    {
                        float4 detour = _Detours[d];
                        if (abs(input.grid.y - detour.w) >= .5) continue;
                        float2 delta = abs(float2(across, input.positionWS.y) - detour.xy);
                        float2 corner = delta / detour.z;
                        float margin = length(corner * corner) - 1;
                        clip(margin);
                        // Lag near the boundary so the front curls around the empty patch.
                        float bend = 1 - smoothstep(0, 2.4, margin);
                        arrival += .72 * bend;
                        rim = max(rim, (1 - smoothstep(0, .38, margin)) * .65);
                    }
                    float trail = _Radius - arrival;
                    float edge = smoothstep(0, .26, input.grid.x) * (1 - smoothstep(.74, 1, input.grid.x));
                    tint.a *= edge * smoothstep(-.1, .28, trail) * (1 - smoothstep(.35, 2.15, trail));
                    tint.rgb *= 1 + rim;
                }
                return tint;
            }
            ENDHLSL
        }
    }
}
