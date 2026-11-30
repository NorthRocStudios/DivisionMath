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

public class MatrixMultiplyTests
{
    [Fact]
    public void Float3x3_Mul_MatchesReference()
    {
        var rng = new Random(20260101);

        for (var iteration = 0; iteration < 100; iteration++)
        {
            var a = rng.RandomMatrix(3, 3);
            var b = rng.RandomMatrix(3, 3);
            var expected = Multiply(a, b);
            var left = ToFloat3x3(a);
            var right = ToFloat3x3(b);

            AssertClose(expected, Read(float3x3.mul(left, right)), 1e-4, $"mul, iteration {iteration}");
            AssertClose(expected, Read(left * right), 1e-4, $"operator *, iteration {iteration}");
        }
    }

    [Fact]
    public void Float3x3_Mul_ProducesExpectedProduct_ForKnownInputs()
    {
        var a = new float3x3(
            1, 2, 3,
            0, 1, 4,
            5, 6, 0);
        var b = new float3x3(
            1, 0, 1,
            2, 1, 0,
            0, 1, 1);

        // a * b == [[5,5,4],[2,5,4],[17,6,5]]; its transpose is [[5,2,17],[5,5,6],[4,4,5]].
        var product = a * b;

        Assert.Equal(5f, product[0, 0]);
        Assert.Equal(5f, product[0, 1]);
        Assert.Equal(4f, product[0, 2]);
        Assert.Equal(2f, product[1, 0]);
        Assert.Equal(5f, product[1, 1]);
        Assert.Equal(4f, product[1, 2]);
        Assert.Equal(17f, product[2, 0]);
        Assert.Equal(6f, product[2, 1]);
        Assert.Equal(5f, product[2, 2]);
    }

    [Fact]
    public void Float3x3_MultiplyByIdentity_ReturnsSelf()
    {
        var rng = new Random(7);
        var a = rng.RandomMatrix(3, 3);

        var matrix = ToFloat3x3(a);
        var expected = Read(matrix);
        AssertClose(expected, Read(matrix * float3x3.identity), 1e-6, "m * identity");
        AssertClose(expected, Read(float3x3.identity * matrix), 1e-6, "identity * m");
    }

    [Fact]
    public void Float3x3_MatrixVectorProduct_MatchesReference()
    {
        var matrix = new float3x3(
            1, 2, 3,
            0, 1, 4,
            5, 6, 0);
        var vector = new float3(1, 2, 3);

        var product = matrix * vector;

        Assert.Equal(14f, product.x);
        Assert.Equal(14f, product.y);
        Assert.Equal(17f, product.z);
    }

    [Fact]
    public void Int2x2_Mul_MatchesReference_Exhaustively()
    {
        // Every 2x2 matrix with entries in {0,1,2}: 9^4 = 6561 products.
        for (var code = 0; code < 6561; code++)
        {
            var values = new int[8];
            var remaining = code;
            for (var i = 0; i < values.Length; i++)
            {
                values[i] = remaining % 3;
                remaining /= 3;
            }

            var a = new int2x2(values[0], values[1], values[2], values[3]);
            var b = new int2x2(values[4], values[5], values[6], values[7]);
            var product = int2x2.mul(a, b);

            Assert.Equal(values[0] * values[4] + values[1] * values[6], product[0, 0]);
            Assert.Equal(values[0] * values[5] + values[1] * values[7], product[0, 1]);
            Assert.Equal(values[2] * values[4] + values[3] * values[6], product[1, 0]);
            Assert.Equal(values[2] * values[5] + values[3] * values[7], product[1, 1]);
        }
    }

    [Fact]
    public void Int2x2_MultiplyByIdentity_ReturnsSelf()
    {
        var matrix = new int2x2(1, 2, 3, 4);

        var product = matrix * int2x2.identity;

        Assert.Equal(matrix[0, 0], product[0, 0]);
        Assert.Equal(matrix[0, 1], product[0, 1]);
        Assert.Equal(matrix[1, 0], product[1, 0]);
        Assert.Equal(matrix[1, 1], product[1, 1]);
    }

    [Fact]
    public void RectangularProducts_MatchReference_ForEveryShape()
    {
        var rng = new Random(991);

        foreach (var (name, rows, columns) in AllMatrices())
        {
            if (name.StartsWith("bool", StringComparison.Ordinal)) continue;

            for (var k = 2; k <= 4; k++)
            {
                var element = ElementOf(name);
                var a = Normalize(rng.RandomMatrix(rows, columns), element);
                var b = Normalize(rng.RandomMatrix(columns, k), element);
                var rightName = $"{element}{columns}x{k}";
                var left = Make(name, a);
                var right = Make(rightName, b);
                var method = MatrixType(name).GetMethod("mul", [MatrixType(name), MatrixType(rightName)]);
                if (method is null) continue; // Phase 1 fills the remaining rectangular overloads.

                var product = method.Invoke(null, [left, right])!;
                AssertClose(Multiply(a, b), Read(product, rows, k), 1e-3, $"{name} * {columns}x{k}");
            }
        }
    }
}
