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
        [HideInInspector] _SurfaceSweep ("Continuous surfaces, treads, rise and fall depth", Vector) = (0,0,0,0)
        [HideInInspector] _CeilingEdges ("Walls that reach the ceiling", Vector) = (1,1,1,1)
        [HideInInspector] _FallEntryWall ("Wall where the wave enters a fall zone", Float) = 0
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
            #pragma multi_compile_local _ ECHO_FALL_SURFACE
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            CBUFFER_START(UnityPerMaterial)
                float4 _Tint, _WaveStart, _RouteStart, _RouteDirection;
                float4 _RoomMin, _RoomMax, _SurfaceHeights, _CeilingTiming, _SurfaceSweep, _CeilingEdges;
                float4 _Openings[16], _Detours[16];
                float _Radius, _Mode, _SignalAge, _OpeningCount, _DetourCount, _FallEntryWall;
            CBUFFER_END

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float3 positionWS : TEXCOORD0;
                float2 grid : TEXCOORD1;
                nointerpolation float detourContact : TEXCOORD2;
                float arrival : TEXCOORD3;
            };

            float DetourMargin(float2 wallPosition, float4 detour)
            {
                float2 offset = (wallPosition - detour.xy) / detour.z;
                return length(offset * offset) - 1;
            }

            float HexTouchesDetour(float2 center, float radius, float4 detour)
            {
                if (any(abs(center - detour.xy) > detour.z + radius)) return 0;

                // Test each side of the hexagon against the same mask used to cut the gap.
                for (int side = 0; side < 6; side++)
                {
                    float angle = side * PI / 3;
                    float2 a = center + radius * float2(cos(angle), sin(angle));
                    float2 b = center + radius * float2(cos(angle + PI / 3), sin(angle + PI / 3));
                    float2 edge = b - a;
                    // The fourth-power distance to the mask center is convex along an edge.
                    // Find its minimum by following the sign of its derivative.
                    float lo = 0, hi = 1;
                    [unroll]
                    for (int stepIndex = 0; stepIndex < 7; stepIndex++)
                    {
                        float t = (lo + hi) * .5;
                        float2 p = a + edge * t - detour.xy;
                        if (dot(p * p * p, edge) < 0) lo = t;
                        else hi = t;
                    }
                    if (DetourMargin(a + edge * ((lo + hi) * .5), detour) <= 0 ||
                        DetourMargin(a, detour) <= 0) return 1;
                }
                return 0;
            }

            Varyings Vert(float3 positionOS : POSITION, float2 uv : TEXCOORD0, float4 hex : TEXCOORD1, float2 scan : TEXCOORD2)
            {
                Varyings output;
                output.positionWS = TransformObjectToWorld(positionOS);
                output.positionCS = TransformWorldToHClip(output.positionWS);
                output.grid = uv;
                output.detourContact = 0;
                output.arrival = scan.x;
                #if !defined(ECHO_FALL_SURFACE)
                if (_Mode > .5 && _Mode < 1.5 && hex.w > 0)
                {
                    float3 center = TransformObjectToWorld(hex.xyz);
                    float2 wallCenter = float2(uv.y < 2.5 ? center.z : center.x, center.y);
                    for (int d = 0; d < (int)_DetourCount; d++)
                    {
                        float4 detour = _Detours[d];
                        if (abs(uv.y - detour.w) >= .5) continue;
                        if (HexTouchesDetour(wallCenter, hex.w, detour) == 0) continue;
                        output.detourContact = 1;
                        break;
                    }
                }
                #endif
                return output;
            }

            float WallTopArrival(float floorDistance)
            {
                // Keep the wall fronts close enough to meet on the ceiling as one return.
                return _CeilingTiming.x - .1 * (_CeilingTiming.z - floorDistance);
            }

            float Tread(float z)
            {
                float steps = _SurfaceSweep.y;
                float stepIndex = clamp(floor((z - _RoomMin.z) / (_RoomMax.z - _RoomMin.z) * steps), 0, steps - 1);
                return _SurfaceHeights.x + (stepIndex + 1) * _SurfaceSweep.z;
            }

            float FloorDistance(float2 floorPosition)
            {
                if (_SurfaceSweep.y > 1)
                {
                    float2 delta = abs(floorPosition - _WaveStart.xz);
                    return _WaveStart.w + length(float2(delta.x, delta.y + abs(Tread(floorPosition.y) - Tread(_WaveStart.z))));
                }
                return _WaveStart.w + distance(floorPosition, _WaveStart.xz);
            }

            #if defined(ECHO_FALL_SURFACE)
            float2 UnfoldFallSurface(float3 world, float surface)
            {
                bool alongX = _FallEntryWall > .5 && _FallEntryWall < 2.5;
                float across = alongX ? world.z : world.x;
                float axis = alongX ? world.x : world.z;
                float2 bounds = alongX ? float2(_RoomMin.x, _RoomMax.x) : float2(_RoomMin.z, _RoomMax.z);
                bool positive = _FallEntryWall < 1.5 || (_FallEntryWall > 2.5 && _FallEntryWall < 3.5);
                float depth = positive ? axis - bounds.x : bounds.y - axis;
                float rise = max(0, world.y - _SurfaceHeights.x);
                if (surface < .5) return float2(across, depth);
                if (abs(surface - _FallEntryWall) < .5) return float2(across, -rise);
                bool parallel = (alongX && surface < 2.5) || (!alongX && surface > 2.5);
                if (parallel) return float2(across, depth + rise);

                bool minimumSide = surface < 1.5 || (surface > 2.5 && surface < 3.5);
                return float2(across + (minimumSide ? -rise : rise), depth);
            }

            float FallArrival(float3 world, float surface, float2 unfolded)
            {
                float rise = max(0, world.y - _SurfaceHeights.x);
                if (_FallEntryWall < .5) return FloorDistance(world.xz) + rise + max(0, _WaveStart.y - _SurfaceHeights.x);
                float2 origin = UnfoldFallSurface(_WaveStart.xyz, _FallEntryWall);
                float arrival = length(unfolded - origin);
                bool alongX = _FallEntryWall < 2.5;
                bool side = surface > .5 && ((alongX && surface > 2.5) || (!alongX && surface < 2.5));
                if (side)
                {
                    // Match the near wall at its corner and the floor at the foot of the wall.
                    // Fade the corner route out before the far wall, which the wave reaches via the floor.
                    float across = abs((alongX ? world.z : world.x) - origin.x);
                    float descent = -origin.y;
                    float atCorner = length(float2(across, descent - rise));
                    float overFloor = length(float2(across + rise, descent));
                    float extent = alongX ? _RoomMax.x - _RoomMin.x : _RoomMax.z - _RoomMin.z;
                    arrival += (atCorner - overFloor) * (1 - smoothstep(0, extent, unfolded.y));
                }
                return _WaveStart.w + arrival;
            }

            float FallHexLine(float2 surfacePosition)
            {
                const float radius = .31;
                float2 spacing = radius * float2(3, sqrt(3));
                float2 a = (frac(surfacePosition / spacing + .5) - .5) * spacing;
                float2 b = (frac(surfacePosition / spacing) - .5) * spacing;
                float2 cell = abs(dot(a, a) < dot(b, b) ? a : b);
                float h = max(cell.y, dot(cell, float2(.8660254, .5)));
                float edge = abs(h - .24);
                float aa = .004;
                return 1 - smoothstep(.008 - aa, .008 + aa, edge);
            }
            #endif

            float ContinuousSurfaceDistance(float3 world, float surface)
            {
                float floorDistance = FloorDistance(world.xz);
                if (surface < .5) return floorDistance;
                if (surface > 5.5)
                {
                    float2 delta = abs(world.xz - _WaveStart.xz);
                    float vertical = abs(world.y - Tread(_WaveStart.z));
                    return _WaveStart.w + length(float2(delta.x, delta.y + vertical));
                }
                if (surface < 4.5)
                {
                    float bottom = _SurfaceSweep.y > 1 ? Tread(world.z) : _SurfaceHeights.x;
                    float2 delta = abs(world.xz - _WaveStart.xz);
                    if (_SurfaceSweep.y > 1) delta.y += abs(bottom - Tread(_WaveStart.z));
                    delta += (surface < 2.5 ? float2(1, 0) : float2(0, 1)) * max(0, world.y - bottom);
                    return _WaveStart.w + length(delta);
                }

                // Unfold each wall and the ceiling into the floor plane and take the earliest route.
                float2 low = _RoomMin.xz, high = _RoomMax.xz;
                float2 source = _WaveStart.xz, p = world.xz;
                float rise = world.y - _SurfaceHeights.x;
                float2 lowRoute = source + p - 2 * low + rise;
                float2 highRoute = 2 * high - source - p + rise;
                float2 across = source - p;
                float4 routes = float4(length(float2(lowRoute.x, across.y)), length(float2(highRoute.x, across.y)),
                    length(float2(across.x, lowRoute.y)), length(float2(across.x, highRoute.y)));
                routes = lerp(1e6, routes, _CeilingEdges);
                return _WaveStart.w + min(min(routes.x, routes.y), min(routes.z, routes.w));
            }

            float SurfaceDistance(float3 world, float surface)
            {
                if (_SurfaceSweep.x > .5) return ContinuousSurfaceDistance(world, surface);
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
                #if defined(ECHO_FALL_SURFACE)
                float2 folded = UnfoldFallSurface(input.positionWS, input.grid.y);
                float trail = _Radius - FallArrival(input.positionWS, input.grid.y, folded);
                float alpha = FallHexLine(folded) * smoothstep(-.1, .28, trail) * (1 - smoothstep(.35, 2.15, trail));
                return half4(1.35, .065, .035, alpha);
                #else
                half4 tint = _Tint;
                float2 floorPosition = input.positionWS.xz;
                if (_Mode > 2.5)
                {
                    tint.a *= smoothstep(-.04, .16, _Radius - input.arrival);
                }
                else if (_Mode > 1.5)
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
                        float margin = DetourMargin(float2(across, input.positionWS.y), detour);
                        clip(margin);
                        // Lag near the boundary so the front curls around the empty patch.
                        float bend = 1 - smoothstep(0, 2.4, margin);
                        arrival += .72 * bend;
                        rim = max(rim, (1 - smoothstep(0, .38, margin)) * .65);
                    }
                    float trail = _Radius - arrival;
                    float edge = smoothstep(0, .26, input.grid.x) * (1 - smoothstep(.74, 1, input.grid.x));
                    tint.a *= edge * smoothstep(-.1, .28, trail) * (1 - smoothstep(.35, 2.15, trail));
                    tint.rgb = lerp(tint.rgb, half3(1.35, .065, .035), input.detourContact) * (1 + rim);
                }
                return tint;
                #endif
            }
            ENDHLSL
        }
    }
}
