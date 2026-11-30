//
// Copyright (c) 2026 Rex Woodfield and DivisionMath contributors
//
// This file is part of DivisionMath and is subject to the terms
// of the DivisionMath License. See the LICENSE.txt file in the
// project root for full license terms.
//
using System.Reflection;
using DivisionEngine.MathLib;

namespace DivisionMath.Tests;

/// <summary>
/// Locks in the HLSL-faithful edge-case behaviour: no exceptions, NaN/Inf propagation,
/// and exact reciprocals.
/// </summary>
public class MathSemanticsTests
{
    [Fact]
    public void Clamp_DoesNotThrow_WhenMinimumExceedsMaximum()
    {
        var exception = Record.Exception(() =>
        {
            _ = math.clamp(5f, 1f, 0f);
            _ = math.clamp(5, 1, 0);
            _ = math.clamp(5u, 1u, 0u);
            _ = math.clamp(new float2(5f, 5f), 1f, 0f);
        });

        Assert.Null(exception);
    }

    [Fact]
    public void Sign_ReturnsZero_ForNaN()
    {
        Assert.Equal(0f, math.sign(float.NaN));
        Assert.Equal(0.0, math.sign(double.NaN));
    }

    [Fact]
    public void Saturate_ReturnsZero_ForNaN()
    {
        Assert.Equal(0f, math.saturate(float.NaN));
        Assert.Equal(0.0, math.saturate(double.NaN));
        Assert.Equal(0f, math.saturate(new float3(float.NaN, 2f, -1f)).x);
        Assert.Equal(1f, math.saturate(2f));
        Assert.Equal(0f, math.saturate(-1f));
    }

    [Fact]
    public void Reciprocal_IsExact_ForScalarsAndVectors()
    {
        Assert.Equal(1f / 3f, math.rcp(3f));
        Assert.Equal(1f / 3f, math.rcp(new float2(3f, 3f)).x);
        Assert.Equal(0.5f, math.rsqrt(4f));
        Assert.Equal(0.5f, math.rsqrt(new float2(4f, 4f)).x);
        Assert.Equal(1.0 / 3.0, math.rcp(3.0));
        Assert.Equal(0.5, math.rsqrt(4.0));
    }

    [Fact]
    public void Normalize_OfZeroVector_ReturnsNaN()
    {
        var normalized = math.normalize(new float3(0f, 0f, 0f));
        Assert.True(float.IsNaN(normalized.x) && float.IsNaN(normalized.y) && float.IsNaN(normalized.z));

        var normalizedDouble = math.normalize(new double2(0.0, 0.0));
        Assert.True(double.IsNaN(normalizedDouble.x));
    }

    [Fact]
    public void Inverse_OfSingularMatrix_ReturnsNonFiniteValues()
    {
        var singular = new float3x3(
            1, 2, 3,
            2, 4, 6,
            1, 1, 1);
        var inverse = float3x3.inverse(singular);

        var nonFinite = false;
        for (var row = 0; row < 3; row++)
        for (var column = 0; column < 3; column++)
            nonFinite |= !float.IsFinite(inverse[row, column]);

        Assert.True(nonFinite, "singular inverse should propagate Inf/NaN rather than return zero");
    }

    [Fact]
    public void FractionalPart_MatchesHlsl()
    {
        Assert.Equal(0.75f, math.frac(-1.25f));
        Assert.Equal(0.25f, math.frac(1.25f));
    }

    [Fact]
    public void Round_UsesTiesToEven_LikeHlsl()
    {
        Assert.Equal(2f, math.round(2.5f));
        Assert.Equal(4f, math.round(3.5f));
        Assert.Equal(-2f, math.round(-2.5f));
    }

    [Fact]
    public void Noise_IsNoLongerPartOfTheSurface()
    {
        var overloads = typeof(math)
            .GetMethods(BindingFlags.Public | BindingFlags.Static)
            .Where(method => method.Name == "noise")
            .ToList();

        Assert.Empty(overloads);
    }
}
