//
// Copyright (c) 2026 Rex Woodfield and DivisionMath contributors
//
// This file is part of DivisionMath and is subject to the terms
// of the DivisionMath License. See the LICENSE.txt file in the
// project root for full license terms.
//
using System.Reflection;
using DivisionEngine.MathLib;
using static DivisionMath.Tests.MatrixFixtures;

namespace DivisionMath.Tests;

/// <summary>
/// Guards the shape of the public surface. Every numeric matrix must expose the same
/// multiplicative feature set regardless of element type or dimensions.
/// </summary>
public class MatrixSurfaceTests
{
    private static bool HasMethod(Type type, string name, params Type[] parameters) =>
        type.GetMethod(name, BindingFlags.Public | BindingFlags.Static, null, parameters, null) is not null;

    private static Type ScalarType(string element) => element switch
    {
        "int" => typeof(int),
        "uint" => typeof(uint),
        "double" => typeof(double),
        _ => typeof(float),
    };

    [Fact]
    public void EveryNumericMatrix_SupportsTheFullMultiplicativeSurface()
    {
        var missing = new List<string>();

        foreach (var (name, rows, columns) in AllMatrices())
        {
            if (name.StartsWith("bool", StringComparison.Ordinal)) continue;

            var type = MatrixType(name);
            var element = ElementOf(name);
            var scalar = ScalarType(element);
            var rowVector = MatrixType($"{element}{rows}");
            var columnVector = MatrixType($"{element}{columns}");

            if (!HasMethod(type, "mul", type, scalar)) missing.Add($"{name}: mul(m, s)");
            if (!HasMethod(type, "mul", type, columnVector)) missing.Add($"{name}: mul(m, v)");
            if (!HasMethod(type, "mul", rowVector, type)) missing.Add($"{name}: mul(v, m)");
            if (!HasMethod(type, "op_Division", type, scalar)) missing.Add($"{name}: operator /(m, s)");
            if (!HasMethod(type, "op_UnaryNegation", type)) missing.Add($"{name}: unary -");
            if (!HasMethod(type, "op_UnaryPlus", type)) missing.Add($"{name}: unary +");

            for (var k = 2; k <= 4; k++)
                if (!HasMethod(type, "mul", type, MatrixType($"{element}{columns}x{k}")))
                    missing.Add($"{name}: mul({rows}x{columns} * {columns}x{k})");
        }

        Assert.True(missing.Count == 0, "Missing members:" + Environment.NewLine + string.Join(Environment.NewLine, missing));
    }

    [Fact]
    public void SquareMatrices_ExposeDeterminantAndInverse()
    {
        var missing = new List<string>();

        foreach (var (name, rows, columns) in AllMatrices())
        {
            if (rows != columns || name.StartsWith("bool", StringComparison.Ordinal)) continue;

            var type = MatrixType(name);
            var element = ElementOf(name);
            // Integer matrices promote to float; the other element types invert in their own type.
            var inverseType = element is "int" or "uint" ? MatrixType($"float{rows}x{columns}") : type;

            if (type.GetMethod("determinant", BindingFlags.Public | BindingFlags.Static, null, [type], null) is null)
                missing.Add($"{name}: determinant");
            if (type.GetMethod("inverse", BindingFlags.Public | BindingFlags.Static, null, [type], null) is null)
                missing.Add($"{name}: inverse");
            if (type.GetMethod("determinant", BindingFlags.Public | BindingFlags.Instance, null, Type.EmptyTypes, null) is null)
                missing.Add($"{name}: determinant()");
            if (type.GetMethod("inverse", BindingFlags.Public | BindingFlags.Instance, null, Type.EmptyTypes, null)?.ReturnType != inverseType)
                missing.Add($"{name}: inverse() returning {inverseType.Name}");
        }

        Assert.True(missing.Count == 0, "Missing members:" + Environment.NewLine + string.Join(Environment.NewLine, missing));
    }

    [Fact]
    public void BoolMatrices_ExposeZeroAndSquareOnesExposeIdentity()
    {
        var missing = new List<string>();

        foreach (var (name, rows, columns) in AllMatrices())
        {
            if (!name.StartsWith("bool", StringComparison.Ordinal)) continue;

            var type = MatrixType(name);
            if (type.GetProperty("zero", BindingFlags.Public | BindingFlags.Static) is null) missing.Add($"{name}: zero");
            if (rows == columns && type.GetProperty("identity", BindingFlags.Public | BindingFlags.Static) is null)
                missing.Add($"{name}: identity");
        }

        Assert.True(missing.Count == 0, "Missing members:" + Environment.NewLine + string.Join(Environment.NewLine, missing));
    }

    [Fact]
    public void OutOfRangeIndexers_Throw()
    {
        var matrix = new float2x3(1, 2, 3, 4, 5, 6);

        Assert.Throws<IndexOutOfRangeException>(() => matrix[2, 0]);
        Assert.Throws<IndexOutOfRangeException>(() => matrix[0, 3]);
        Assert.Throws<IndexOutOfRangeException>(() => matrix[3]);
        Assert.Throws<IndexOutOfRangeException>(() => matrix[2, 0] = 1f);

        var boolean = new bool2x2(true);
        Assert.Throws<IndexOutOfRangeException>(() => boolean[2, 0]);
        Assert.Throws<IndexOutOfRangeException>(() => boolean[0, 2]);
    }

    [Fact]
    public void ThreeByFourMatrices_WidenToFourByFour()
    {
        var source = new float3x4(
            1, 2, 3, 4,
            5, 6, 7, 8,
            9, 10, 11, 12);

        float4x4 widened = source;

        Assert.Equal(1f, widened[0, 0]);
        Assert.Equal(4f, widened[0, 3]);
        Assert.Equal(12f, widened[2, 3]);
        Assert.Equal(0f, widened[3, 0]);
        Assert.Equal(1f, widened[3, 3]);

        var doubleSource = new double3x4(
            1, 2, 3, 4,
            5, 6, 7, 8,
            9, 10, 11, 12);
        double4x4 doubleWidened = doubleSource;

        Assert.Equal(12.0, doubleWidened[2, 3]);
        Assert.Equal(1.0, doubleWidened[3, 3]);
    }
}
