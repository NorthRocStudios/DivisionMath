//
// Copyright (c) 2026 Rex Woodfield and DivisionMath contributors
//
// This file is part of DivisionMath and is subject to the terms
// of the DivisionMath License. See the LICENSE.txt file in the
// project root for full license terms.
//
using DivisionEngine.MathLib;

namespace DivisionMath.Tests;

/// <summary>
/// Covers the HLSL intrinsics added in Phase 2 and the free-function matrix forwarders.
/// </summary>
public class MathIntrinsicTests
{
    [Fact]
    public void Mad_And_Fma_ComputeMultiplyAdd()
    {
        Assert.Equal(10f, math.mad(2f, 3f, 4f));
        Assert.Equal(new float3(10f, 10f, 10f), math.mad(new float3(2f, 2f, 2f), new float3(3f, 3f, 3f), new float3(4f, 4f, 4f)));
        Assert.Equal(10.0, math.mad(2.0, 3.0, 4.0));

        Assert.Equal(10f, math.fma(2f, 3f, 4f));
        Assert.Equal(10.0, math.fma(2.0, 3.0, 4.0));
        Assert.Equal(new float2(10f, 10f), math.fma(new float2(2f, 2f), new float2(3f, 3f), new float2(4f, 4f)));
    }

    [Fact]
    public void Fmod_TakesSignOfDividend()
    {
        Assert.Equal(1.5f, math.fmod(5.5f, 2f));
        Assert.Equal(-1.5f, math.fmod(-5.5f, 2f));
        Assert.Equal(1.5, math.fmod(5.5, 2.0));
        Assert.Equal(new float2(1.5f, 0f), math.fmod(new float2(5.5f, 4f), new float2(2f, 2f)));
    }

    [Fact]
    public void HyperbolicFunctions_MatchFramework()
    {
        Assert.Equal(float.Sinh(1.5f), math.sinh(1.5f));
        Assert.Equal(float.Cosh(1.5f), math.cosh(1.5f));
        Assert.Equal(float.Tanh(1.5f), math.tanh(1.5f));
        Assert.Equal(double.Sinh(1.5), math.sinh(1.5));
        Assert.Equal(new float3(0f, 0f, 0f), math.sinh(new float3(0f, 0f, 0f)));
        Assert.Equal(1f, math.cosh(new float2(0f, 0f)).x);
    }

    [Fact]
    public void Sincos_ReturnsBothParts()
    {
        math.sincos(0.7f, out var s, out var c);
        Assert.Equal(float.Sin(0.7f), s);
        Assert.Equal(float.Cos(0.7f), c);

        math.sincos(new float2(0.7f, 0.7f), out var sv, out var cv);
        Assert.Equal(s, sv.x);
        Assert.Equal(c, cv.x);
    }

    [Fact]
    public void Ldexp_ScalesByPowerOfTwo()
    {
        Assert.Equal(4f, math.ldexp(0.5f, 3));
        Assert.Equal(400.0, math.ldexp(100.0, 2));
        Assert.Equal(new float2(4f, 8f), math.ldexp(new float2(0.5f, 1f), new int2(3, 3)));
    }

    [Fact]
    public void BitConversions_RoundTrip()
    {
        // 1.0 as an IEEE-754 double is 0x3FF00000_00000000.
        Assert.Equal(1.0, math.asdouble(0u, 0x3FF00000u));

        var half = math.f32tof16(1f);
        Assert.Equal(0x3C00u, half); // 1.0 in float16
        Assert.Equal(1f, math.f16tof32(half));
        Assert.Equal(2f, math.f16tof32(math.f32tof16(2f)));
    }

    [Fact]
    public void Dst_BuildsDistanceVector()
    {
        var result = math.dst(new float4(1f, 2f, 3f, 4f), new float4(5f, 6f, 7f, 8f));

        Assert.Equal(1f, result.x);
        Assert.Equal(12f, result.y);
        Assert.Equal(21f, result.z);
        Assert.Equal(8f, result.w);
    }

    [Fact]
    public void Lit_ReturnsAmbientDiffuseSpecularOne()
    {
        var result = math.lit(0.5f, 0.5f, 2f);

        Assert.Equal(1f, result.x);
        Assert.Equal(0.5f, result.y);
        Assert.Equal(0.25f, result.z);
        Assert.Equal(1f, result.w);

        // Negative diffuse contribution clamps to zero and suppresses specular.
        var unlit = math.lit(-1f, 0.5f, 2f);
        Assert.Equal(0f, unlit.y);
        Assert.Equal(0f, unlit.z);
    }

    [Fact]
    public void ScalarStepSmoothstepAndModf_Exist()
    {
        Assert.Equal(1f, math.step(1f, 1f));
        Assert.Equal(0f, math.step(1f, 0.999f));
        Assert.Equal(1.0, math.step(1.0, 1.0));

        Assert.Equal(0.5f, math.smoothstep(0f, 1f, 0.5f));
        Assert.Equal(0f, math.smoothstep(0f, 1f, -1f));
        Assert.Equal(1f, math.smoothstep(0f, 1f, 2f));

        var fraction = math.modf(1.25f, out var integer);
        Assert.Equal(1f, integer);
        Assert.Equal(0.25f, fraction);
        Assert.Equal(-0.25, math.modf(-1.25, out var integerDouble));
        Assert.Equal(-1.0, integerDouble);
    }

    [Fact]
    public void UnsignedAbsAndSign()
    {
        Assert.Equal(5u, math.abs(5u));
        Assert.Equal(new uint2(1u, 2u), math.abs(new uint2(1u, 2u)));
        Assert.Equal(0u, math.sign(0u));
        Assert.Equal(1u, math.sign(7u));
        Assert.Equal(new uint3(1u, 0u, 1u), math.sign(new uint3(1u, 0u, 9u)));
    }

    [Fact]
    public void ComponentWiseIntrinsics_WorkOnMatrices()
    {
        var negative = new float2x2(-1, 2, -3, 4);

        var absolute = math.abs(negative);
        Assert.Equal(1f, absolute[0, 0]);
        Assert.Equal(2f, absolute[0, 1]);
        Assert.Equal(3f, absolute[1, 0]);
        Assert.Equal(4f, absolute[1, 1]);

        var clamped = math.clamp(negative, 0f, 1f);
        Assert.Equal(0f, clamped[0, 0]);
        Assert.Equal(1f, clamped[0, 1]);

        var maximum = math.max(negative, new float2x2(0, 0, 0, 0));
        Assert.Equal(0f, maximum[0, 0]);
        Assert.Equal(2f, maximum[0, 1]);

        var saturated = math.saturate(new float3x3(2f, 0.5f, -1f, 0, 0, 0, 0, 0, 0));
        Assert.Equal(1f, saturated[0, 0]);
        Assert.Equal(0.5f, saturated[0, 1]);
        Assert.Equal(0f, saturated[0, 2]);

        var lerped = math.lerp(new float2x2(0, 0, 0, 0), new float2x2(10, 10, 10, 10), 0.5f);
        Assert.Equal(5f, lerped[1, 1]);

        var intMatrix = math.abs(new int2x2(-1, 2, -3, 4));
        Assert.Equal(1, intMatrix[0, 0]);
        Assert.Equal(3, intMatrix[1, 0]);

        var halfMatrix = math.abs(new half2x2(-1f, 2f, -3f, 4f));
        Assert.Equal(1f, halfMatrix[0, 0]);
        Assert.Equal(3f, halfMatrix[1, 0]);

        Assert.Equal(-1f, math.sign(new float2x2(-5f, 0f, 2f, 0f))[0, 0]);
        Assert.Equal(0f, math.sign(new float2x2(-5f, 0f, 2f, 0f))[0, 1]);
    }

    [Fact]
    public void MatrixFreeFunctions_ForwardToTypeStatics()
    {
        var a = new float3x3(1, 2, 3, 0, 1, 4, 5, 6, 0);
        var b = new float3x3(1, 0, 1, 2, 1, 0, 0, 1, 1);

        Assert.Equal(float3x3.mul(a, b), math.mul(a, b));
        Assert.Equal(a * new float3(1, 2, 3), math.mul(a, new float3(1, 2, 3)));
        Assert.Equal(new float4(1, 2, 3, 1), math.mul(float4x4.translate(new float3(1, 2, 3)), new float4(0, 0, 0, 1)));

        // Rectangular and integer/half variants must exist too.
        Assert.Equal(new float2x3(1, 2, 3, 4, 5, 6), math.mul(new float2x2(1, 0, 0, 1), new float2x3(1, 2, 3, 4, 5, 6)));
        Assert.Equal(int2x2.identity, math.mul(int2x2.identity, int2x2.identity));
        Assert.Equal(half2x2.identity, math.mul(half2x2.identity, half2x2.identity));

        Assert.Equal(-2f, math.determinant(new float2x2(1, 2, 3, 4)));
        Assert.Equal(float3x3.determinant(a), math.determinant(a));
        Assert.Equal(1.0, math.determinant(double4x4.identity));

        var transposed = math.transpose(new float3x2(1, 2, 3, 4, 5, 6));
        Assert.Equal(1f, transposed[0, 0]);
        Assert.Equal(3f, transposed[0, 1]);
        Assert.Equal(5f, transposed[0, 2]);
        Assert.Equal(2f, transposed[1, 0]);
        Assert.Equal(6f, transposed[1, 2]);
        Assert.Equal(bool2x2.identity, math.transpose(bool2x2.identity));
    }
}
