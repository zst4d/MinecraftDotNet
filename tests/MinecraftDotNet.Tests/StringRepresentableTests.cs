using System.Globalization;
using MinecraftDotNet.Core;
using MinecraftDotNet.Util;
using MinecraftDotNet.World.Level.Block;
using Xunit;

namespace MinecraftDotNet.Tests;

public class StringRepresentableTests
{
    public static TheoryData<StringRepresentable, string> Values => new()
    {
        { Direction.Down, "down" },
        { Direction.Up, "up" },
        { Direction.North, "north" },
        { Direction.South, "south" },
        { Direction.West, "west" },
        { Direction.East, "east" },
        { Direction.Axis.X, "x" },
        { Direction.Axis.Y, "y" },
        { Direction.Axis.Z, "z" },
        { FrontAndTop.DownEast, "down_east" },
        { FrontAndTop.DownNorth, "down_north" },
        { FrontAndTop.DownSouth, "down_south" },
        { FrontAndTop.DownWest, "down_west" },
        { FrontAndTop.UpEast, "up_east" },
        { FrontAndTop.UpNorth, "up_north" },
        { FrontAndTop.UpSouth, "up_south" },
        { FrontAndTop.UpWest, "up_west" },
        { FrontAndTop.WestUp, "west_up" },
        { FrontAndTop.EastUp, "east_up" },
        { FrontAndTop.NorthUp, "north_up" },
        { FrontAndTop.SouthUp, "south_up" },
        { Rotation.None, "none" },
        { Rotation.Clockwise90, "clockwise_90" },
        { Rotation.Clockwise180, "180" },
        { Rotation.CounterClockwise90, "counterclockwise_90" },
        { Mirror.None, "none" },
        { Mirror.LeftRight, "left_right" },
        { Mirror.FrontBack, "front_back" },
    };

    [Theory]
    [MemberData(nameof(Values))]
    public void Existing_enum_like_types_implement_StringRepresentable(StringRepresentable value, string name)
    {
        Assert.Equal(name, value.GetSerializedName());
    }

    [Fact]
    public void Threshold_matches_java()
    {
        Assert.Equal(16, StringRepresentable.PreBuiltMapThreshold);
    }

    [Fact]
    public void CreateNameLookup_finds_values_in_small_arrays()
    {
        TestValue[] values =
        [
            new("alpha"),
            new("beta"),
            new("gamma"),
        ];

        Func<string, TestValue?> lookup = StringRepresentable.CreateNameLookup(values);
        Assert.Same(values[0], lookup("alpha"));
        Assert.Same(values[1], lookup("beta"));
        Assert.Same(values[2], lookup("gamma"));
        Assert.Null(lookup("missing"));
        Assert.Null(lookup("ALPHA"));
        Assert.Null(lookup(null!));
    }

    [Fact]
    public void CreateNameLookup_uses_custom_converter()
    {
        TestValue[] values =
        [
            new("Alpha"),
            new("Beta"),
        ];

        Func<string, TestValue?> lookup =
            StringRepresentable.CreateNameLookup(values, value => value.GetSerializedName().ToUpperInvariant());
        Assert.Same(values[0], lookup("ALPHA"));
        Assert.Same(values[1], lookup("BETA"));
        Assert.Null(lookup("Alpha"));
    }

    [Fact]
    public void CreateNameLookup_finds_values_in_arrays_above_threshold()
    {
        TestValue[] values = NamedValues(17);

        Func<string, TestValue?> lookup = StringRepresentable.CreateNameLookup(values);
        Assert.Same(values[0], lookup("v0"));
        Assert.Same(values[16], lookup("v16"));
        Assert.Null(lookup("missing"));
        Assert.Null(lookup(null!));
    }

    [Fact]
    public void CreateNameLookup_uses_linear_scan_at_threshold()
    {
        // At exactly 16 values Java scans linearly, so a duplicate name returns the first match.
        TestValue[] values = [.. NamedValues(15), new TestValue("v0")];

        Func<string, TestValue?> lookup = StringRepresentable.CreateNameLookup(values);
        Assert.Same(values[0], lookup("v0"));
    }

    [Fact]
    public void CreateNameLookup_rejects_duplicate_names_above_threshold()
    {
        TestValue[] values = [.. NamedValues(16), new TestValue("v0")];

        Assert.Throws<InvalidOperationException>(() => StringRepresentable.CreateNameLookup(values));
    }

    [Fact]
    public void CreateNameLookup_rejects_null_arguments()
    {
        TestValue[] values = [new("alpha")];
        Assert.Throws<ArgumentNullException>(() => StringRepresentable.CreateNameLookup<TestValue>(null!));
        Assert.Throws<ArgumentNullException>(() => StringRepresentable.CreateNameLookup(values, null!));
    }

    private static TestValue[] NamedValues(int count) =>
        Enumerable.Range(0, count)
            .Select(i => new TestValue("v" + i.ToString(CultureInfo.InvariantCulture)))
            .ToArray();

    private sealed record TestValue(string Name) : StringRepresentable
    {
        public string GetSerializedName() => Name;
    }
}
