//
// Copyright (c) 2026 Rex Woodfield and DivisionMath contributors
//
// This file is part of DivisionMath and is subject to the terms
// of the DivisionMath License. See the LICENSE.txt file in the
// project root for full license terms.
//
using DivisionEngine.MathLib;
using static DivisionMath.Tests.MatrixFixtures;

namespace DivisionMath.Tests;

public class MatrixInverseTests
{
    [Fact]
    public void Float3x3_Inverse_MatchesAdjugate()
    {
        var rng = new Random(4242);

        for (var iteration = 0; iteration < 100; iteration++)
        {
            var source = rng.RandomMatrix(3, 3);
            if (Math.Abs(Determinant(source)) < 0.5) continue;

            var matrix = ToFloat3x3(source);
            var inverse = float3x3.inverse(matrix);

            AssertClose(Inverse(source), Read(inverse), 2e-3, $"float3x3 inverse, iteration {iteration}");
            AssertClose(Identity(3), Read(matrix * inverse), 2e-3, $"float3x3 m * m^-1, iteration {iteration}");
        }
    }

    [Fact]
    public void Float3x3_Inverse_IsNotTransposed()
    {
        var matrix = new float3x3(
            1, 2, 3,
            0, 1, 4,
            5, 6, 0);

        var inverse = float3x3.inverse(matrix);

        // det = 1, so the inverse is exact: [[-24,18,5],[20,-15,-4],[-5,4,1]].
        // The defect this guards against produced [[-24,20,-5],[18,-15,4],[5,-4,1]].
        Assert.Equal(-24f, inverse[0, 0]);
        Assert.Equal(18f, inverse[0, 1]);
        Assert.Equal(5f, inverse[0, 2]);
        Assert.Equal(20f, inverse[1, 0]);
        Assert.Equal(-15f, inverse[1, 1]);
        Assert.Equal(-4f, inverse[1, 2]);
        Assert.Equal(-5f, inverse[2, 0]);
        Assert.Equal(4f, inverse[2, 1]);
        Assert.Equal(1f, inverse[2, 2]);
    }

    [Fact]
    public void Double3x3_Inverse_MatchesAdjugate()
    {
        var rng = new Random(5151);

        for (var iteration = 0; iteration < 100; iteration++)
        {
            var source = rng.RandomMatrix(3, 3);
            if (Math.Abs(Determinant(source)) < 0.5) continue;

            var matrix = ToDouble3x3(source);
            var inverse = double3x3.inverse(matrix);

            AssertClose(Inverse(source), Read(inverse), 1e-9, $"double3x3 inverse, iteration {iteration}");
            AssertClose(Identity(3), Read(matrix * inverse), 1e-9, $"double3x3 m * m^-1, iteration {iteration}");
        }
    }

    [Fact]
    public void Half3x3_Inverse_MatchesAdjugate()
    {
        var rng = new Random(6262);

        for (var iteration = 0; iteration < 100; iteration++)
        {
            var source = rng.RandomMatrix(3, 3);
            if (Math.Abs(Determinant(source)) < 0.5) continue;

            var matrix = ToHalf3x3(source);
            var inverse = half3x3.inverse(matrix);

            AssertClose(Inverse(source), Read(inverse), 5e-3, $"half3x3 inverse, iteration {iteration}");
            AssertClose(Identity(3), Read(matrix * inverse), 5e-3, $"half3x3 m * m^-1, iteration {iteration}");
        }
    }

    [Fact]
    public void Int3x3_Inverse_MatchesAdjugate()
    {
        var rng = new Random(7373);

        for (var iteration = 0; iteration < 100; iteration++)
        {
            var source = rng.RandomMatrix(3, 3, -2, 2);
            for (var row = 0; row < 3; row++)
            for (var column = 0; column < 3; column++)
                source[row, column] = Math.Round(source[row, column]);

            var determinant = Determinant(source);
            if (Math.Abs(determinant) < 0.5) continue;

            var matrix = new int3x3(
                (int)source[0, 0], (int)source[0, 1], (int)source[0, 2],
                (int)source[1, 0], (int)source[1, 1], (int)source[1, 2],
                (int)source[2, 0], (int)source[2, 1], (int)source[2, 2]);
            var inverse = int3x3.inverse(matrix);

            AssertClose(Inverse(source), Read(inverse), 2e-3, $"int3x3 inverse, iteration {iteration}");
        }
    }

    [Fact]
    public void TwoByTwoInverse_StillMatchesAdjugate()
    {
        var rng = new Random(8080);

        for (var iteration = 0; iteration < 100; iteration++)
        {
            var source = rng.RandomMatrix(2, 2);
            if (Math.Abs(Determinant(source)) < 0.5) continue;

            var expected = Inverse(source);
            AssertClose(expected, Read(ToFloat2x2(source).inverse()), 2e-3, $"float2x2 inverse, iteration {iteration}");
            AssertClose(expected, Read(ToDouble2x2(source).inverse()), 1e-9, $"double2x2 inverse, iteration {iteration}");
        }
    }

    [Fact]
    public void FourByFourInverse_StillMatchesAdjugate()
    {
        var rng = new Random(9191);

        for (var iteration = 0; iteration < 50; iteration++)
        {
            var source = rng.RandomMatrix(4, 4);
            if (Math.Abs(Determinant(source)) < 0.5) continue;

            var expected = Inverse(source);
            var floatMatrix = ToFloat4x4(source);
            var doubleMatrix = ToDouble4x4(source);

            AssertClose(expected, Read(float4x4.inverse(floatMatrix)), 5e-3, $"float4x4 inverse, iteration {iteration}");
            AssertClose(expected, Read(double4x4.inverse(doubleMatrix)), 1e-9, $"double4x4 inverse, iteration {iteration}");
            AssertClose(Identity(4), Read(floatMatrix * float4x4.inverse(floatMatrix)), 5e-3, $"float4x4 m * m^-1, iteration {iteration}");
        }
    }
}
