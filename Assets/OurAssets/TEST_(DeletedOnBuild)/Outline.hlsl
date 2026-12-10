struct ScharrOpperators
{
    float3x3 x;
    float3x3 y;
};

ScharrOpperators GetEdgeDectectionKernels()
{
    ScharrOpperators kernels;
    kernels.x = float3x3(-3, -10, -3, 0, 0, 0, 3, 10, 3);
    kernels.y = float3x3(-3, 0, 3,-10, 0, 10, -3, 0, 3);
    return kernels;
}
void DepthBasedOutlines_float(float2 screenUV,float2 px, out float outline)
{
    outline = 0;
    #if defined(UNITY_DECLARE_DEPTH_TEXTURE_INCLUDED)
    ScharrOpperators kernels = GetEdgeDectectionKernels();
    float gx = 0;
    float gy = 0;
    for (int i = -1; i <= 1; i++)
    {
        for (int j = -1; j <= 1;j++)
        {
            if (i == 0 && j == 0) continue;
            float2 offset = float2(i, j);
            float d = SampleSceneDepth(screenUV + offset);
            gx += d * kernels.x[i + 1][j + 1];
            gy += d * kernels.y[i + 1][j + 1];
        }

    }
    float g = sqrt(gx * gx + gy * gy);
    outline = step(.02, g);
    #endif
}

void NormalBasedOutlines_float(float2 screenUV, float2 px, out float outline)
{
    outline = 0;
#if defined(UNITY_DECLARE_NORMALS_TEXTURE_INCLUDED)
    ScharrOpperators kernels = GetEdgeDectectionKernels();
    float gx = 0;
    float gy = 0;
    float3 cn = SamplerSceneNormals(screenUV);
    for (int i = -1; i <= 1; i++)
    {
        for (int j = -1; j <= 1; j++)
        {
            if (i == 0 && j == 0)
                continue;
            float2 offset = float2(i, j);
            float3 n = SampleSceneNormals(screenUV + offset);
            float dp = dot(cn, n);
            gx += dp * kernels.x[i + 1][j + 1];
            gy += dp * kernels.y[i + 1][j + 1];
        }

    }
    float g = sqrt(gx * gx + gy * gy);
    outline = step(2, g);
    #endif
}