module TemporalAccumulation;

import CPUType;

[CPUType("TemporalAccumulationParams")]
struct Params
{
    uint Reset;
    uint MaxFrames;
}

RWTexture2D<float4> hdrColor;
Texture2D<float4> pathTracerColor;
RWTexture2D<float4> accumImage;
ConstantBuffer<Params> params;

[shader("compute")]
[numthreads(8, 8, 1)]
void main(uint3 dispatchThreadId : SV_DispatchThreadID)
{
    uint2 frameSize;
    hdrColor.GetDimensions(frameSize.x, frameSize.y);
    uint2 pixel = dispatchThreadId.xy;
    if (any(pixel >= frameSize))
        return;

    float3 estimate = pathTracerColor.Load(int3(pixel, 0)).rgb;

    float4 accum = (params.Reset != 0) ? float4(0.0) : accumImage[pixel];
    if (params.MaxFrames == 0 || uint(accum.a) < params.MaxFrames)
    {
        accum += float4(estimate, 1.0);
        accumImage[pixel] = accum;
    }

    hdrColor[pixel] = float4(accum.rgb / max(accum.a, 1.0), 1.0);
}
