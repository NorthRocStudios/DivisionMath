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
/// Half-precision types are float-backed on the CPU, but they are distinct types, so every
/// intrinsic needs a half overload that preserves the type.
/// </summary>
public class HalfSupportTests
{
    [Fact]
    public void HalfVectors_ConvertToAndFromFloatVectors()
    {
        half2 half = new half2(1f, 2f);
        float2 widened = half; // implicit promotion
        Assert.Equal(1f, widened.x);
        Assert.Equal(2f, widened.y);

        half2 narrowed = (half2)new float2(3f, 4f); // explicit narrowing
        Assert.Equal(3f, narrowed.x);
        Assert.Equal(4f, narrowed.y);
    }

    [Fact]
    public void UnaryIntrinsics_PreserveHalfType()
    {
        half3 value = new half3(0f, 0f, 0f);

        half3 cosine = math.cos(value);
        half3 sine = math.sin(value);
        half2 normalized = math.normalize(new half2(3f, 4f));

        Assert.IsType<half3>(cosine);
        Assert.Equal(1f, cosine.x);
        Assert.Equal(0f, sine.x);
        Assert.IsType<half2>(normalized);
        Assert.Equal(0.6f, normalized.x, 3);
        Assert.Equal(0.8f, normalized.y, 3);
    }

    [Fact]
    public void BinaryIntrinsics_PreserveHalfType()
    {
        half2 a = new half2(1f, 2f);
        half2 b = new half2(3f, 1f);

        half2 maximum = math.max(a, b);
        Assert.IsType<half2>(maximum);
        Assert.Equal(3f, maximum.x);
        Assert.Equal(2f, maximum.y);

        Assert.Equal(0f, math.step(new half2(1f, 1f), new half2(0.5f, 1.5f)).x);
        Assert.Equal(1f, math.step(new half2(1f, 1f), new half2(0.5f, 1.5f)).y);
    }

    [Fact]
    public void Reductions_ReturnFloat()
    {
        Assert.Equal(5f, math.length(new half2(3f, 4f)));
        Assert.Equal(25f, math.dot(new half3(3f, 4f, 0f), new half3(3f, 4f, 0f)));
        Assert.Equal(5f, math.distance(new half2(0f, 0f), new half2(3f, 4f)));
    }

    [Fact]
    public void Predicates_ReturnBoolVectors()
    {
        var result = math.isnan(new half2(float.NaN, 1f));

        Assert.IsType<bool2>(result);
        Assert.True(result.x);
        Assert.False(result.y);
    }

    [Fact]
    public void OutParameterOverloads_ExistForHalf()
    {
        var fraction = math.modf(new half2(1.5f, -2.25f), out var integerPart);

        Assert.Equal(1f, integerPart.x);
        Assert.Equal(0.5f, fraction.x, 3);

        math.sincos(new half2(0.5f, 0.5f), out var s, out var c);
        Assert.Equal(float.Sin(0.5f), s.x, 3);
        Assert.Equal(float.Cos(0.5f), c.x, 3);

        Assert.Equal(4f, math.ldexp(new half2(0.5f, 1f), new int2(3, 3)).x);
    }

    [Fact]
    public void HalfMatrixOperations_StillWork()
    {
        var identity = half3x3.identity;
        var scaled = new half3x3(2f);

        var product = math.mul(identity, scaled);

        Assert.Equal(2f, product[0, 0]);
        Assert.Equal(2f, product[2, 2]);
        Assert.Equal(1f, math.transpose(identity)[0, 0]);
    }
}
