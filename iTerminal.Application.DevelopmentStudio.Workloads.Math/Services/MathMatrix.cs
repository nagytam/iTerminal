using iTerminal.Application.DevelopmentStudio.Workloads.Math.Model;
using static iTerminal.Application.DevelopmentStudio.Workloads.Math.Model.MathExprs;

namespace iTerminal.Application.DevelopmentStudio.Workloads.Math.Services;

/// <summary>Matrices as lists of rows: the determinant, the inverse, the transpose, the trace and the products, in exact arithmetic where the entries allow.</summary>
public static class MathMatrix
{
    private const int MaxDeterminantSize = 7;

    /// <summary>The entries of a matrix. A vector is one row.</summary>
    internal static MathExpr[,] ToArray(MathExpr expr, out int rows, out int columns)
    {
        if (IsMatrix(expr, out rows, out columns))
        {
            var data = new MathExpr[rows, columns];
            for (int r = 0; r < rows; r++)
            {
                IReadOnlyList<MathExpr> row = ArgsOf(ArgsOf(expr)[r]);
                for (int c = 0; c < columns; c++) data[r, c] = row[c];
            }

            return data;
        }

        if (expr is MathApply { Head: "List" } vector)
        {
            var data = new MathExpr[1, vector.Args.Count];
            for (int c = 0; c < vector.Args.Count; c++) data[0, c] = vector.Args[c];
            rows = 1;
            columns = vector.Args.Count;
            return data;
        }

        throw new MathException("A matrix or a vector is expected.");
    }

    internal static MathExpr FromArray(MathExpr[,] data, bool vector)
    {
        int rows = data.GetLength(0);
        int columns = data.GetLength(1);
        if (vector && rows == 1) return List(Enumerable.Range(0, columns).Select(c => data[0, c]));
        return List(Enumerable.Range(0, rows).Select(r => List(Enumerable.Range(0, columns).Select(c => data[r, c]))));
    }

    public static bool IsVector(MathExpr expr) => expr is MathApply { Head: "List" } list && list.Args.All(arg => arg is not MathApply { Head: "List" });

    public static MathExpr Transpose(MathExpr expr)
    {
        if (IsVector(expr))
        {
            return List(ArgsOf(expr).Select(item => List([item])));
        }

        MathExpr[,] data = ToArray(expr, out int rows, out int columns);
        var result = new MathExpr[columns, rows];
        for (int r = 0; r < rows; r++)
        {
            for (int c = 0; c < columns; c++) result[c, r] = data[r, c];
        }

        return FromArray(result, vector: false);
    }

    public static MathExpr Trace(MathExpr expr)
    {
        MathExpr[,] data = ToArray(expr, out int rows, out int columns);
        if (rows != columns) throw new MathException("The trace needs a square matrix.");
        return MathAlgebra.Plus(Enumerable.Range(0, rows).Select(i => data[i, i]));
    }

    /// <summary>The determinant by cofactor expansion, which keeps symbolic entries exact and needs no division.</summary>
    public static MathExpr Determinant(MathExpr expr)
    {
        MathExpr[,] data = ToArray(expr, out int rows, out int columns);
        if (rows != columns) throw new MathException("The determinant needs a square matrix.");
        if (rows > MaxDeterminantSize) throw new MathException($"The determinant is computed up to size {MaxDeterminantSize}.");
        return Determinant(data);
    }

    private static MathExpr Determinant(MathExpr[,] data)
    {
        int n = data.GetLength(0);
        if (n == 0) return One;
        if (n == 1) return data[0, 0];
        var terms = new List<MathExpr>();
        for (int column = 0; column < n; column++)
        {
            if (IsZero(data[0, column])) continue;
            var minor = new MathExpr[n - 1, n - 1];
            for (int r = 1; r < n; r++)
            {
                int target = 0;
                for (int c = 0; c < n; c++)
                {
                    if (c == column) continue;
                    minor[r - 1, target++] = data[r, c];
                }
            }

            MathExpr sign = column % 2 == 0 ? One : Int(-1);
            terms.Add(MathAlgebra.Times([sign, data[0, column], Determinant(minor)]));
        }

        return MathAlgebra.Plus(terms);
    }

    /// <summary>The inverse by Gauss-Jordan elimination. A matrix with no pivot is singular.</summary>
    public static MathExpr Inverse(MathExpr expr)
    {
        MathExpr[,] data = ToArray(expr, out int n, out int columns);
        if (n != columns) throw new MathException("The inverse needs a square matrix.");
        var work = new MathExpr[n, 2 * n];
        for (int r = 0; r < n; r++)
        {
            for (int c = 0; c < n; c++)
            {
                work[r, c] = data[r, c];
                work[r, n + c] = r == c ? One : Zero;
            }
        }

        for (int column = 0; column < n; column++)
        {
            int pivot = Enumerable.Range(column, n - column).FirstOrDefault(r => !IsZero(work[r, column]), -1);
            if (pivot < 0) throw new MathException("The matrix is singular.");
            SwapRows(work, pivot, column, 2 * n);
            MathExpr inverse = MathAlgebra.Power(work[column, column], Int(-1));
            for (int c = 0; c < 2 * n; c++) work[column, c] = MathAlgebra.Times([work[column, c], inverse]);
            for (int r = 0; r < n; r++)
            {
                if (r == column || IsZero(work[r, column])) continue;
                MathExpr factor = work[r, column];
                for (int c = 0; c < 2 * n; c++)
                {
                    work[r, c] = MathAlgebra.Plus([work[r, c], MathAlgebra.Times([Int(-1), factor, work[column, c]])]);
                }
            }
        }

        var result = new MathExpr[n, n];
        for (int r = 0; r < n; r++)
        {
            for (int c = 0; c < n; c++) result[r, c] = work[r, n + c];
        }

        return FromArray(result, vector: false);
    }

    /// <summary>The product of two matrices or vectors; two vectors give their scalar product, and a scalar multiplies.</summary>
    public static MathExpr Multiply(MathExpr a, MathExpr b)
    {
        if (a is not MathApply { Head: "List" } && b is not MathApply { Head: "List" })
        {
            return MathAlgebra.Times([a, b]);
        }

        if (a is not MathApply { Head: "List" } || b is not MathApply { Head: "List" })
        {
            throw new MathException("A matrix cannot be multiplied by a scalar here; use the element-wise operator.");
        }

        if (IsVector(a) && IsVector(b))
        {
            if (ArgsOf(a).Count != ArgsOf(b).Count) throw new MathException("The vectors have different lengths.");
            return MathAlgebra.Plus(ArgsOf(a).Zip(ArgsOf(b), (x, y) => MathAlgebra.Times([x, y])));
        }

        MathExpr[,] left = ToArray(a, out int leftRows, out int leftColumns);
        MathExpr[,] right = ToArray(b, out int rightRows, out int rightColumns);
        if (leftColumns != rightRows) throw new MathException("The dimensions of the matrices do not match.");
        var result = new MathExpr[leftRows, rightColumns];
        for (int r = 0; r < leftRows; r++)
        {
            for (int c = 0; c < rightColumns; c++)
            {
                result[r, c] = MathAlgebra.Plus(Enumerable.Range(0, leftColumns).Select(k => MathAlgebra.Times([left[r, k], right[k, c]])));
            }
        }

        return FromArray(result, vector: IsVector(a) || IsVector(b));
    }

    /// <summary>Solves a square linear system <c>A x = b</c> by Cramer's rule, in exact arithmetic where the entries allow.</summary>
    internal static IReadOnlyList<MathExpr> SolveCramer(MathExpr[,] coefficients, MathExpr[] constants)
    {
        int n = constants.Length;
        var matrix = new MathExpr[n, n];
        for (int r = 0; r < n; r++)
        {
            for (int c = 0; c < n; c++) matrix[r, c] = coefficients[r, c];
        }

        MathExpr denominator = Determinant(matrix);
        if (IsZero(denominator)) throw new MathException("The system has no unique solution.");
        var solution = new MathExpr[n];
        for (int column = 0; column < n; column++)
        {
            var replaced = (MathExpr[,])matrix.Clone();
            for (int r = 0; r < n; r++) replaced[r, column] = constants[r];
            solution[column] = MathAlgebra.Times([Determinant(replaced), MathAlgebra.Power(denominator, Int(-1))]);
        }

        return solution;
    }

    private static void SwapRows(MathExpr[,] work, int a, int b, int width)
    {
        if (a == b) return;
        for (int c = 0; c < width; c++)
        {
            (work[a, c], work[b, c]) = (work[b, c], work[a, c]);
        }
    }
}
