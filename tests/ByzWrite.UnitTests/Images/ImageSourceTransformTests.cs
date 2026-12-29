using System.Collections.Immutable;
using System.Text.Json;
using ByzWrite.Application.Contracts;
using Xunit;

namespace ByzWrite.UnitTests.Images;

public sealed class ImageSourceTransformTests
{
    private const int RawWidth = 120;
    private const int RawHeight = 80;

    public static TheoryData<ImageExifOrientation, int> AllOrientationsAndRotations()
    {
        var data = new TheoryData<ImageExifOrientation, int>();
        foreach (var orientation in Enum.GetValues<ImageExifOrientation>())
        {
            foreach (var rotation in new[] { 0, 90, 180, 270 })
            {
                data.Add(orientation, rotation);
            }
        }

        return data;
    }

    [Theory]
    [MemberData(nameof(AllOrientationsAndRotations))]
    public void MapRawPointToDisplayed_and_inverse_round_trip_across_all_32_combinations(
        ImageExifOrientation exifOrientation,
        int viewRotationDegrees)
    {
        var transform = new ImageSourceTransform(exifOrientation, viewRotationDegrees);
        var (dispW, dispH) = transform.GetDisplayedSize(RawWidth, RawHeight);

        var expectedSwaps = transform.SwapsDimensionsFromExif ^ transform.SwapsDimensionsFromViewRotation;
        Assert.Equal(expectedSwaps, transform.SwapsRawDimensions);
        Assert.Equal(expectedSwaps ? RawHeight : RawWidth, dispW);
        Assert.Equal(expectedSwaps ? RawWidth : RawHeight, dispH);

        (double X, double Y)[] samplePoints =
        [
            (0.0, 0.0),
            (RawWidth, 0.0),
            (0.0, RawHeight),
            (RawWidth, RawHeight),
            (0.5, 0.5),
            (17.5, 63.5),
            (RawWidth - 0.5, RawHeight - 0.5),
            (RawWidth / 2.0, RawHeight / 2.0),
        ];

        foreach (var (rawX, rawY) in samplePoints)
        {
            var (dx, dy) = transform.MapRawPointToDisplayed(rawX, rawY, RawWidth, RawHeight);
            Assert.InRange(dx, -1e-9, dispW + 1e-9);
            Assert.InRange(dy, -1e-9, dispH + 1e-9);

            var (roundTripX, roundTripY) = transform.MapDisplayedPointToRaw(dx, dy, RawWidth, RawHeight);
            Assert.Equal(rawX, roundTripX, precision: 9);
            Assert.Equal(rawY, roundTripY, precision: 9);
        }
    }

    [Fact]
    public void View_rotation_normalization_and_helpers_work_as_expected()
    {
        var t = new ImageSourceTransform(ImageExifOrientation.RightTop, -90);
        Assert.Equal(ImageExifOrientation.RightTop, t.ExifOrientation);
        Assert.Equal(270, t.ViewRotationDegrees);
        Assert.False(t.IsIdentity);

        var cw = t.WithViewRotationClockwise();
        Assert.Equal(0, cw.ViewRotationDegrees);
        Assert.Equal(ImageExifOrientation.RightTop, cw.ExifOrientation);

        var cw2 = cw.WithViewRotationClockwise();
        Assert.Equal(90, cw2.ViewRotationDegrees);

        var reset = cw2.WithResetViewRotation();
        Assert.Equal(0, reset.ViewRotationDegrees);
        Assert.Equal(ImageExifOrientation.RightTop, reset.ExifOrientation);

        Assert.True(ImageSourceTransform.Default.IsIdentity);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(9)]
    public void Invalid_exif_orientation_throws(int invalidValue)
    {
        Assert.Throws<ArgumentOutOfRangeException>(() =>
            new ImageSourceTransform((ImageExifOrientation)invalidValue, 0));
    }

    [Theory]
    [InlineData(15)]
    [InlineData(45)]
    [InlineData(-1)]
    public void Non_right_angle_view_rotation_throws(int invalidDegrees)
    {
        Assert.Throws<ArgumentOutOfRangeException>(() =>
            new ImageSourceTransform(ImageExifOrientation.TopLeft, invalidDegrees));
    }

    [Fact]
    public void ImageSourceTransform_round_trips_through_System_Text_Json()
    {
        var original = new ImageSourceTransform(ImageExifOrientation.RightTop, 270);
        var json = JsonSerializer.Serialize(original);
        var deserialized = JsonSerializer.Deserialize<ImageSourceTransform>(json);

        Assert.NotNull(deserialized);
        Assert.Equal(original, deserialized);
        Assert.Equal(ImageExifOrientation.RightTop, deserialized.ExifOrientation);
        Assert.Equal(270, deserialized.ViewRotationDegrees);
    }

    [Fact]
    public void OriginalImagePayload_and_DecodedSourceImage_use_value_equality_and_sha256()
    {
        ImmutableArray<byte> bytesA = [1, 2, 3, 4, 5];
        ImmutableArray<byte> bytesB = [1, 2, 3, 4, 5];
        ImmutableArray<byte> displayPng = [9, 8, 7, 6];

        var payloadA = new OriginalImagePayload("photo.jpg", SourceImageOrigin.File, "IMAGE/JPEG", 100, 60, bytesA, "C:\\photo.jpg");
        var payloadB = new OriginalImagePayload("photo.jpg", SourceImageOrigin.File, "image/jpeg", 100, 60, bytesB, "C:\\photo.jpg");

        Assert.Equal(payloadA, payloadB);
        Assert.Equal(payloadA.GetHashCode(), payloadB.GetHashCode());
        Assert.Equal("image/jpeg", payloadA.MediaType);
        Assert.Equal(64, payloadA.Sha256.Length);

        var decodedA = new DecodedSourceImage(payloadA, ImageSourceTransform.Default, displayPng, 100, 60);
        var decodedB = new DecodedSourceImage(payloadB, ImageSourceTransform.Default, [9, 8, 7, 6], 100, 60);

        Assert.Equal(decodedA, decodedB);
        Assert.Equal(decodedA.GetHashCode(), decodedB.GetHashCode());
    }
}
