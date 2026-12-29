using ByzWrite.Application.Contracts;
using ByzWrite.Core.Results;
using ByzWrite.Core.Validation;

namespace ByzWrite.Application.Selection;

/// <summary>
/// Immutable 3x3 projective homography matrix in row-major order mapping source coordinates
/// to destination coordinates (<c>x' = (M00*x + M01*y + M02)/w, y' = (M10*x + M11*y + M12)/w</c>).
/// </summary>
public sealed record ProjectiveHomography2D(
    double M00,
    double M01,
    double M02,
    double M10,
    double M11,
    double M12,
    double M20,
    double M21,
    double M22)
{
    private const double PivotEpsilon = 1e-12;
    private const double DeterminantEpsilon = 1e-14;

    public static ProjectiveHomography2D Identity { get; } = new(
        1.0, 0.0, 0.0,
        0.0, 1.0, 0.0,
        0.0, 0.0, 1.0);

    public (double X, double Y) MapPoint(double x, double y)
    {
        var w = (M20 * x) + (M21 * y) + M22;
        if (!double.IsFinite(w) || Math.Abs(w) < DeterminantEpsilon)
        {
            return (double.NaN, double.NaN);
        }

        return (
            ((M00 * x) + (M01 * y) + M02) / w,
            ((M10 * x) + (M11 * y) + M12) / w);
    }

    public static (int OutputWidth, int OutputHeight) ComputeRectifiedDimensions(
        PerspectiveQuad quad,
        int sourceWidth,
        int sourceHeight)
    {
        ArgumentNullException.ThrowIfNull(quad);
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(sourceWidth);
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(sourceHeight);

        var tlx = quad.TopLeft.X * sourceWidth;
        var tly = quad.TopLeft.Y * sourceHeight;
        var trx = quad.TopRight.X * sourceWidth;
        var try_ = quad.TopRight.Y * sourceHeight;
        var brx = quad.BottomRight.X * sourceWidth;
        var bry = quad.BottomRight.Y * sourceHeight;
        var blx = quad.BottomLeft.X * sourceWidth;
        var bly = quad.BottomLeft.Y * sourceHeight;

        var topLength = Distance(tlx, tly, trx, try_);
        var bottomLength = Distance(blx, bly, brx, bry);
        var leftLength = Distance(tlx, tly, blx, bly);
        var rightLength = Distance(trx, try_, brx, bry);

        var outputWidth = Math.Max(1, (int)Math.Round(Math.Max(topLength, bottomLength), MidpointRounding.AwayFromZero));
        var outputHeight = Math.Max(1, (int)Math.Round(Math.Max(leftLength, rightLength), MidpointRounding.AwayFromZero));
        return (outputWidth, outputHeight);
    }

    private static double Distance(double x1, double y1, double x2, double y2)
    {
        var dx = x2 - x1;
        var dy = y2 - y1;
        return Math.Sqrt((dx * dx) + (dy * dy));
    }

    public static Result<ProjectiveHomography2D, Diagnostic> FromQuadToRect(
        PerspectiveQuad quad,
        int sourceWidth,
        int sourceHeight,
        int destWidth,
        int destHeight)
    {
        if (quad is null)
        {
            return Result.Fail<ProjectiveHomography2D>(
                DiagnosticCodes.CropInvalidPerspective,
                "Perspective quad is required.");
        }

        if (sourceWidth <= 0 || sourceHeight <= 0 || destWidth <= 0 || destHeight <= 0)
        {
            return Result.Fail<ProjectiveHomography2D>(
                DiagnosticCodes.CropInvalidParameters,
                "Source and destination dimensions must be positive for perspective rectification.");
        }

        var quadValidation = quad.Validate();
        if (quadValidation.IsFailure)
        {
            return Result.Fail<ProjectiveHomography2D>(quadValidation.Error);
        }

        double[] sx =
        [
            quad.TopLeft.X * sourceWidth,
            quad.TopRight.X * sourceWidth,
            quad.BottomRight.X * sourceWidth,
            quad.BottomLeft.X * sourceWidth,
        ];
        double[] sy =
        [
            quad.TopLeft.Y * sourceHeight,
            quad.TopRight.Y * sourceHeight,
            quad.BottomRight.Y * sourceHeight,
            quad.BottomLeft.Y * sourceHeight,
        ];
        double[] dx = [0.0, destWidth, destWidth, 0.0];
        double[] dy = [0.0, 0.0, destHeight, destHeight];

        var a = new double[8, 8];
        var b = new double[8];

        for (var i = 0; i < 4; i++)
        {
            var r0 = i * 2;
            var r1 = r0 + 1;

            a[r0, 0] = sx[i];
            a[r0, 1] = sy[i];
            a[r0, 2] = 1.0;
            a[r0, 6] = -dx[i] * sx[i];
            a[r0, 7] = -dx[i] * sy[i];
            b[r0] = dx[i];

            a[r1, 3] = sx[i];
            a[r1, 4] = sy[i];
            a[r1, 5] = 1.0;
            a[r1, 6] = -dy[i] * sx[i];
            a[r1, 7] = -dy[i] * sy[i];
            b[r1] = dy[i];
        }

        if (!TrySolveLinearSystem8(a, b, out var h))
        {
            return Result.Fail<ProjectiveHomography2D>(
                DiagnosticCodes.CropInvalidPerspective,
                "Perspective quad produces a singular or ill-conditioned homography.");
        }

        var matrix = new ProjectiveHomography2D(
            h[0], h[1], h[2],
            h[3], h[4], h[5],
            h[6], h[7], 1.0);

        var det = ComputeDeterminant(matrix);
        if (!double.IsFinite(det) || Math.Abs(det) <= DeterminantEpsilon)
        {
            return Result.Fail<ProjectiveHomography2D>(
                DiagnosticCodes.CropInvalidPerspective,
                "Perspective homography matrix is non-invertible.");
        }

        return Result.Ok(matrix);
    }

    private static double ComputeDeterminant(ProjectiveHomography2D m)
        => (m.M00 * ((m.M11 * m.M22) - (m.M12 * m.M21)))
         - (m.M01 * ((m.M10 * m.M22) - (m.M12 * m.M20)))
         + (m.M02 * ((m.M10 * m.M21) - (m.M11 * m.M20)));

    private static bool TrySolveLinearSystem8(double[,] a, double[] b, out double[] solution)
    {
        const int n = 8;
        solution = new double[n];

        for (var col = 0; col < n; col++)
        {
            var pivotRow = col;
            var maxAbs = Math.Abs(a[col, col]);
            for (var row = col + 1; row < n; row++)
            {
                var candidate = Math.Abs(a[row, col]);
                if (candidate > maxAbs)
                {
                    maxAbs = candidate;
                    pivotRow = row;
                }
            }

            if (maxAbs < PivotEpsilon || !double.IsFinite(maxAbs))
            {
                return false;
            }

            if (pivotRow != col)
            {
                for (var k = col; k < n; k++)
                {
                    (a[col, k], a[pivotRow, k]) = (a[pivotRow, k], a[col, k]);
                }

                (b[col], b[pivotRow]) = (b[pivotRow], b[col]);
            }

            var pivot = a[col, col];
            for (var row = col + 1; row < n; row++)
            {
                var factor = a[row, col] / pivot;
                a[row, col] = 0.0;
                for (var k = col + 1; k < n; k++)
                {
                    a[row, k] -= factor * a[col, k];
                }

                b[row] -= factor * b[col];
            }
        }

        for (var row = n - 1; row >= 0; row--)
        {
            var sum = b[row];
            for (var k = row + 1; k < n; k++)
            {
                sum -= a[row, k] * solution[k];
            }

            var val = sum / a[row, row];
            if (!double.IsFinite(val))
            {
                return false;
            }

            solution[row] = val;
        }

        return true;
    }
}
