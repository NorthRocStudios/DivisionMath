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
/// Type-agnostic construction and inspection of the matrix types, plus independent
/// reference implementations used to validate the library's algebra.
/// </summary>
internal static class MatrixFixtures
{
    private static readonly Assembly Lib = typeof(math).Assembly;
    private static readonly string[] ElementTypes = ["bool", "int", "uint", "half", "float", "double"];
    private static readonly int[] Dims = [2, 3, 4];

    public static IEnumerable<(string TypeName, int Rows, int Columns)> AllMatrices()
    {
        foreach (var element in ElementTypes)
        foreach (var rows in Dims)
        foreach (var columns in Dims)
            yield return ($"{element}{rows}x{columns}", rows, columns);
    }

    public static Type MatrixType(string name) => Lib.GetTypes().First(t => t.Name == name);

    public static string ElementOf(string typeName) => new(typeName.TakeWhile(char.IsLetter).ToArray());

    /// <summary>Rounds/clamps values the same way <see cref="Make"/> does, for integer element types.</summary>
    public static double[,] Normalize(double[,] values, string element)
    {
        if (element is not ("int" or "uint")) return values;

        var result = new double[values.GetLength(0), values.GetLength(1)];
        for (var row = 0; row < values.GetLength(0); row++)
        for (var column = 0; column < values.GetLength(1); column++)
            result[row, column] = element == "uint"
                ? Math.Max(0, Math.Round(values[row, column]))
                : Math.Round(values[row, column]);
        return result;
    }

    public static object Make(string typeName, double[,] values)
    {
        var type = MatrixType(typeName);
        var element = ElementOf(typeName);
        int rows = values.GetLength(0), columns = values.GetLength(1);
        var args = new object[rows * columns];
        var index = 0;
        for (var row = 0; row < rows; row++)
        for (var column = 0; column < columns; column++)
            args[index++] = ToScalar(values[row, column], element);
        return Activator.CreateInstance(type, args)!;
    }

    private static object ToScalar(double value, string element) => element switch
    {
        "bool" => Math.Abs(value) > 0.5,
        "int" => (int)Math.Round(value),
        "uint" => (uint)Math.Max(0, Math.Round(value)),
        _ => (float)value,
    };

    public static double[,] Read(object matrix, int rows, int columns)
    {
        var indexer = matrix.GetType().GetMethod("get_Item", [typeof(int), typeof(int)])
            ?? throw new InvalidOperationException($"{matrix.GetType().Name} has no [row, column] indexer.");
        var result = new double[rows, columns];
        for (var row = 0; row < rows; row++)
        for (var column = 0; column < columns; column++)
            result[row, column] = Convert.ToDouble(indexer.Invoke(matrix, [row, column]));
        return result;
    }

    public static double[,] Read(float3x3 m) => Read((object)m, 3, 3);
    public static double[,] Read(double3x3 m) => Read((object)m, 3, 3);
    public static double[,] Read(half3x3 m) => Read((object)m, 3, 3);
    public static double[,] Read(int2x2 m) => Read((object)m, 2, 2);
    public static double[,] Read(float2x2 m) => Read((object)m, 2, 2);
    public static double[,] Read(double2x2 m) => Read((object)m, 2, 2);
    public static double[,] Read(float4x4 m) => Read((object)m, 4, 4);
    public static double[,] Read(double4x4 m) => Read((object)m, 4, 4);

    public static object Transpose(object matrix)
    {
        var type = matrix.GetType();
        var method = type.GetMethod("transpose", [type])
            ?? throw new InvalidOperationException($"{type.Name} has no transpose({type.Name}).");
        return method.Invoke(null, [matrix])!;
    }

    public static double[,] RandomMatrix(this Random rng, int rows, int columns, double min = -3, double max = 3)
    {
        var result = new double[rows, columns];
        for (var row = 0; row < rows; row++)
        for (var column = 0; column < columns; column++)
            result[row, column] = rng.NextDouble() * (max - min) + min;
        return result;
    }

    public static float3x3 ToFloat3x3(double[,] m) => new(
        (float)m[0, 0], (float)m[0, 1], (float)m[0, 2],
        (float)m[1, 0], (float)m[1, 1], (float)m[1, 2],
        (float)m[2, 0], (float)m[2, 1], (float)m[2, 2]);

    public static double3x3 ToDouble3x3(double[,] m) => new(
        m[0, 0], m[0, 1], m[0, 2],
        m[1, 0], m[1, 1], m[1, 2],
        m[2, 0], m[2, 1], m[2, 2]);

    public static half3x3 ToHalf3x3(double[,] m) => new(
        (float)m[0, 0], (float)m[0, 1], (float)m[0, 2],
        (float)m[1, 0], (float)m[1, 1], (float)m[1, 2],
        (float)m[2, 0], (float)m[2, 1], (float)m[2, 2]);

    public static float2x2 ToFloat2x2(double[,] m) =>
        new((float)m[0, 0], (float)m[0, 1], (float)m[1, 0], (float)m[1, 1]);

    public static double2x2 ToDouble2x2(double[,] m) =>
        new(m[0, 0], m[0, 1], m[1, 0], m[1, 1]);

    public static float4x4 ToFloat4x4(double[,] m) => new(
        (float)m[0, 0], (float)m[0, 1], (float)m[0, 2], (float)m[0, 3],
        (float)m[1, 0], (float)m[1, 1], (float)m[1, 2], (float)m[1, 3],
        (float)m[2, 0], (float)m[2, 1], (float)m[2, 2], (float)m[2, 3],
        (float)m[3, 0], (float)m[3, 1], (float)m[3, 2], (float)m[3, 3]);

    public static double4x4 ToDouble4x4(double[,] m) => new(
        m[0, 0], m[0, 1], m[0, 2], m[0, 3],
        m[1, 0], m[1, 1], m[1, 2], m[1, 3],
        m[2, 0], m[2, 1], m[2, 2], m[2, 3],
        m[3, 0], m[3, 1], m[3, 2], m[3, 3]);

    /// <summary>Reference matrix product: result[i,j] = sum over k of a[i,k] * b[k,j].</summary>
    public static double[,] Multiply(double[,] a, double[,] b)
    {
        int rows = a.GetLength(0), inner = a.GetLength(1), columns = b.GetLength(1);
        var result = new double[rows, columns];
        for (var row = 0; row < rows; row++)
        for (var column = 0; column < columns; column++)
        {
            double sum = 0;
            for (var k = 0; k < inner; k++) sum += a[row, k] * b[k, column];
            result[row, column] = sum;
        }
        return result;
    }

    /// <summary>Reference determinant by recursive cofactor expansion.</summary>
    public static double Determinant(double[,] m)
    {
        var n = m.GetLength(0);
        if (n == 1) return m[0, 0];
        if (n == 2) return m[0, 0] * m[1, 1] - m[0, 1] * m[1, 0];

        double determinant = 0;
        for (var column = 0; column < n; column++)
        {
            var minor = new double[n - 1, n - 1];
            for (var row = 1; row < n; row++)
            {
                for (int source = 0, target = 0; source < n; source++)
                {
                    if (source == column) continue;
                    minor[row - 1, target++] = m[row, source];
                }
            }
            determinant += (column % 2 == 0 ? 1 : -1) * m[0, column] * Determinant(minor);
        }
        return determinant;
    }

    /// <summary>Reference inverse via the adjugate (transpose of the cofactor matrix).</summary>
    public static double[,] Inverse(double[,] m)
    {
        var n = m.GetLength(0);
        var determinant = Determinant(m);
        var inverse = new double[n, n];
        for (var row = 0; row < n; row++)
        for (var column = 0; column < n; column++)
        {
            var minor = new double[n - 1, n - 1];
            for (int sourceRow = 0, targetRow = 0; sourceRow < n; sourceRow++)
            {
                if (sourceRow == row) continue;
                for (int sourceColumn = 0, targetColumn = 0; sourceColumn < n; sourceColumn++)
                {
                    if (sourceColumn == column) continue;
                    minor[targetRow, targetColumn++] = m[sourceRow, sourceColumn];
                }
                targetRow++;
            }

            // Cofactor of (row, column) lands at [column, row] in the inverse.
            inverse[column, row] = (row + column) % 2 == 0 ? Determinant(minor) / determinant : -Determinant(minor) / determinant;
        }
        return inverse;
    }

    public static double[,] Identity(int n)
    {
        var result = new double[n, n];
        for (var i = 0; i < n; i++) result[i, i] = 1;
        return result;
    }

    public static void AssertClose(double[,] expected, double[,] actual, double tolerance, string context)
    {
        Assert.Equal(expected.GetLength(0), actual.GetLength(0));
        Assert.Equal(expected.GetLength(1), actual.GetLength(1));
        for (var row = 0; row < expected.GetLength(0); row++)
        for (var column = 0; column < expected.GetLength(1); column++)
        {
            var e = expected[row, column];
            var a = actual[row, column];
            Assert.True(Math.Abs(e - a) <= tolerance * Math.Max(1, Math.Max(Math.Abs(e), Math.Abs(a))),
                $"{context}: [{row},{column}] expected {e:F6} but got {a:F6}");
        }
    }
}
