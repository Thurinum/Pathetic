module Tonemap;
import CPUType;
import AgX;

public enum Tonemapper
{
    None = 0,
    Reinhard = 1,
    AGX = 3
}

[CPUType("TonemapParams")]
struct Params
{
    Tonemapper Tonemapper;
    float Exposure;
}

Texture2D<float4> hdrColor;
RWTexture2D<float4> color;
ConstantBuffer<Params> params;

public float3 Reinhard(float3 hdr)
{
    return hdr / (1.0 + hdr);
}

public float3 Tonemap(float3 hdr, Tonemapper mode)
{
    if (mode == Tonemapper.Reinhard)
        return Reinhard(hdr);

    if (mode == Tonemapper.AGX)
        return AgX(hdr, AGX_PUNCHY);

    return hdr;
}

public float3 LinearToSRGB(float3 linear)
{
    linear = max(linear, float3(0.0));

    float3 low = linear * 12.92;
    float3 high = 1.055 * pow(linear, 1.0 / 2.4) - 0.055;

    return select(linear <= float3(0.0031308), low, high);
}

[shader("compute")]
[numthreads(8, 8, 1)]
void main(uint3 dispatchThreadId : SV_DispatchThreadID)
{
    uint2 frameSize;
    color.GetDimensions(frameSize.x, frameSize.y);
    uint2 pixel = dispatchThreadId.xy;
    if (any(pixel >= frameSize))
        return;

    float3 hdr = hdrColor.Load(int3(int2(pixel), 0)).rgb;
    hdr *= exp2(params.Exposure);
    float3 ldr = Tonemap(hdr, params.Tonemapper);
    color[pixel] = float4(LinearToSRGB(ldr), 1.0);
}
