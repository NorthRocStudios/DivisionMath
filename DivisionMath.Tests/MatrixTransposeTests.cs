//
// Copyright (c) 2026 Rex Woodfield and DivisionMath contributors
//
// This file is part of DivisionMath and is subject to the terms
// of the DivisionMath License. See the LICENSE.txt file in the
// project root for full license terms.
//
using static DivisionMath.Tests.MatrixFixtures;

namespace DivisionMath.Tests;

public class MatrixTransposeTests
{
    [Fact]
    public void Transpose_SwapsRowsAndColumns_ForEveryMatrixType()
    {
        var rng = new Random(3131);
        var sawAsymmetry = false;

        foreach (var (name, rows, columns) in AllMatrices())
        {
            var values = rng.RandomMatrix(rows, columns, -1, 1);
            var matrix = Make(name, values);
            var transposed = Transpose(matrix);

            var source = Read(matrix, rows, columns);
            var result = Read(transposed, columns, rows);

            for (var row = 0; row < rows; row++)
            for (var column = 0; column < columns; column++)
            {
                Assert.Equal(source[row, column], result[column, row]);

                if (row < columns && column < rows && row != column && source[row, column] != result[row, column])
                    sawAsymmetry = true;
            }
        }

        Assert.True(sawAsymmetry, "transpose never changed an element; it may be returning its input unchanged.");
    }
}
