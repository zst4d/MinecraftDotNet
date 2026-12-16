using System.Globalization;
using System.IO;
using MinecraftDotNet.Nbt;
using Xunit;
using EntryResult = MinecraftDotNet.Nbt.StreamTagVisitor.EntryResult;
using ValueResult = MinecraftDotNet.Nbt.StreamTagVisitor.ValueResult;

namespace MinecraftDotNet.Tests;

public class NbtStreamingTests
{
    [Fact]
    public void Streaming_parse_visits_all_tag_types_in_binary_order()
    {
        var list = new ListTag();
        list.Add(IntTag.ValueOf(1));
        list.Add(IntTag.ValueOf(2));

        var nested = new CompoundTag();
        nested.PutString("s", "x");

        var compound = new CompoundTag();
        compound.PutByte("byte", (sbyte)-5);
        compound.PutShort("short", (short)300);
        compound.PutInt("int", -42);
        compound.PutLong("long", 1234567890123L);
        compound.PutFloat("float", 1.25F);
        compound.PutDouble("double", -2.5);
        compound.PutString("string", "hello");
        compound.PutByteArray("bytes", [1, 2, 255]);
        compound.PutIntArray("ints", [1, -2, 300]);
        compound.PutLongArray("longs", [1L, -2L, 5000000000L]);
        compound.Put("list", list);
        compound.Put("nested", nested);

        using var output = new MemoryStream();
        NbtIo.Write(compound, output);

        var visitor = new RecordingVisitor();
        var accounter = NbtAccounter.UnlimitedHeap();
        using var input = new MemoryStream(output.ToArray());
        NbtIo.Parse(input, visitor, accounter);

        Assert.Equal(
            [
                "root:COMPOUND",
                "entry:BYTE",
                "entry:BYTE:byte",
                "byte:-5",
                "entry:SHORT",
                "entry:SHORT:short",
                "short:300",
                "entry:INT",
                "entry:INT:int",
                "int:-42",
                "entry:LONG",
                "entry:LONG:long",
                "long:1234567890123",
                "entry:FLOAT",
                "entry:FLOAT:float",
                "float:1.25",
                "entry:DOUBLE",
                "entry:DOUBLE:double",
                "double:-2.5",
                "entry:STRING",
                "entry:STRING:string",
                "string:hello",
                "entry:BYTE[]",
                "entry:BYTE[]:bytes",
                "byte[]:1,2,255",
                "entry:INT[]",
                "entry:INT[]:ints",
                "int[]:1,-2,300",
                "entry:LONG[]",
                "entry:LONG[]:longs",
                "long[]:1,-2,5000000000",
                "entry:LIST",
                "entry:LIST:list",
                "list:INT:2",
                "element:INT:0",
                "int:1",
                "element:INT:1",
                "int:2",
                "containerEnd",
                "entry:COMPOUND",
                "entry:COMPOUND:nested",
                "entry:STRING",
                "entry:STRING:s",
                "string:x",
                "containerEnd",
                "containerEnd",
            ],
            visitor.Events);
        Assert.Equal(input.Length, input.Position);
        Assert.Equal(0, accounter.GetDepth());
    }

    [Fact]
    public void Parse_root_end_tag_and_root_results()
    {
        using (var input = new MemoryStream([0x00]))
        {
            var visitor = new RecordingVisitor();
            NbtIo.Parse(input, visitor, NbtAccounter.UnlimitedHeap());
            Assert.Equal(["root:END", "end"], visitor.Events);
            Assert.Equal(1, input.Position);
        }

        using (var input = new MemoryStream([0x00]))
        {
            var visitor = new RecordingVisitor { RootResponse = ValueResult.Halt };
            NbtIo.Parse(input, visitor, NbtAccounter.UnlimitedHeap());
            Assert.Equal(["root:END"], visitor.Events);
            Assert.Equal(1, input.Position);
        }

        byte[] rootWithSentinel = [0x0A, 0x00, 0x00, 0x00, 0xAA];

        using (var input = new MemoryStream(rootWithSentinel))
        {
            var visitor = new RecordingVisitor { RootResponse = ValueResult.Halt };
            NbtIo.Parse(input, visitor, NbtAccounter.UnlimitedHeap());
            Assert.Equal(["root:COMPOUND"], visitor.Events);
            Assert.Equal(1, input.Position);
        }

        using (var input = new MemoryStream(rootWithSentinel))
        {
            var visitor = new RecordingVisitor { RootResponse = ValueResult.Break };
            NbtIo.Parse(input, visitor, NbtAccounter.UnlimitedHeap());
            Assert.Equal(["root:COMPOUND"], visitor.Events);
            Assert.Equal(4, input.Position);
        }

        using (var input = new MemoryStream(rootWithSentinel))
        {
            var visitor = new RecordingVisitor();
            NbtIo.Parse(input, visitor, NbtAccounter.UnlimitedHeap());
            Assert.Equal(["root:COMPOUND", "containerEnd"], visitor.Events);
            Assert.Equal(4, input.Position);
        }
    }

    [Fact]
    public void Parse_compound_entry_results_skip_break_and_halt()
    {
        var compound = new CompoundTag();
        compound.PutInt("a", 1);
        compound.PutInt("b", 2);
        compound.PutInt("c", 3);
        using var output = new MemoryStream();
        NbtIo.Write(compound, output);
        byte[] bytes = output.ToArray();

        using (var input = new MemoryStream(bytes))
        {
            var visitor = new RecordingVisitor { EntryResponse = EntryResult.Skip };
            var accounter = NbtAccounter.UnlimitedHeap();
            NbtIo.Parse(input, visitor, accounter);
            Assert.Equal(
                ["root:COMPOUND", "entry:INT", "entry:INT", "entry:INT", "containerEnd"],
                visitor.Events);
            Assert.Equal(input.Length, input.Position);
            Assert.Equal(48, accounter.GetUsage());
        }

        using (var input = new MemoryStream(bytes))
        {
            var visitor = new RecordingVisitor { EntryResponse = EntryResult.Break };
            var accounter = NbtAccounter.UnlimitedHeap();
            NbtIo.Parse(input, visitor, accounter);
            Assert.Equal(["root:COMPOUND", "entry:INT", "containerEnd"], visitor.Events);
            Assert.Equal(input.Length, input.Position);
            Assert.Equal(48, accounter.GetUsage());
        }

        using (var input = new MemoryStream(bytes))
        {
            var visitor = new RecordingVisitor
            {
                NamedEntryHandler = (_, id) => id == "a" ? EntryResult.Skip : EntryResult.Enter,
            };
            var accounter = NbtAccounter.UnlimitedHeap();
            NbtIo.Parse(input, visitor, accounter);
            Assert.Equal(
                [
                    "root:COMPOUND",
                    "entry:INT",
                    "entry:INT:a",
                    "entry:INT",
                    "entry:INT:b",
                    "int:2",
                    "entry:INT",
                    "entry:INT:c",
                    "int:3",
                    "containerEnd",
                ],
                visitor.Events);
            Assert.Equal(input.Length, input.Position);
            Assert.Equal(234, accounter.GetUsage());
        }

        using (var input = new MemoryStream(bytes))
        {
            var visitor = new RecordingVisitor
            {
                NamedEntryHandler = (_, id) => id == "b" ? EntryResult.Break : EntryResult.Enter,
            };
            var accounter = NbtAccounter.UnlimitedHeap();
            NbtIo.Parse(input, visitor, accounter);
            Assert.Equal(
                [
                    "root:COMPOUND",
                    "entry:INT",
                    "entry:INT:a",
                    "int:1",
                    "entry:INT",
                    "entry:INT:b",
                    "containerEnd",
                ],
                visitor.Events);
            Assert.Equal(input.Length, input.Position);
            Assert.Equal(156, accounter.GetUsage());
        }

        using (var input = new MemoryStream(bytes))
        {
            var visitor = new RecordingVisitor
            {
                NamedEntryHandler = (_, id) => id == "b" ? EntryResult.Halt : EntryResult.Enter,
            };
            NbtIo.Parse(input, visitor, NbtAccounter.UnlimitedHeap());
            Assert.Equal(
                [
                    "root:COMPOUND",
                    "entry:INT",
                    "entry:INT:a",
                    "int:1",
                    "entry:INT",
                    "entry:INT:b",
                ],
                visitor.Events);
            Assert.Equal(15, input.Position);
        }
    }

    [Fact]
    public void Parse_list_results_skip_break_and_halt()
    {
        var list = new ListTag();
        list.Add(IntTag.ValueOf(1));
        list.Add(IntTag.ValueOf(2));
        list.Add(IntTag.ValueOf(3));
        byte[] bytes = WriteToBytes(list);

        using (var input = new MemoryStream(bytes))
        {
            var visitor = new RecordingVisitor();
            var accounter = NbtAccounter.UnlimitedHeap();
            ValueResult result = ListTag.Type.Parse(input, visitor, accounter);
            Assert.Equal(ValueResult.Continue, result);
            Assert.Equal(
                [
                    "list:INT:3",
                    "element:INT:0",
                    "int:1",
                    "element:INT:1",
                    "int:2",
                    "element:INT:2",
                    "int:3",
                    "containerEnd",
                ],
                visitor.Events);
            Assert.Equal(input.Length, input.Position);
            Assert.Equal(84, accounter.GetUsage());
        }

        using (var input = new MemoryStream(bytes))
        {
            var visitor = new RecordingVisitor
            {
                ElementHandler = (_, index) => index == 1 ? EntryResult.Skip : EntryResult.Enter,
            };
            var accounter = NbtAccounter.UnlimitedHeap();
            ListTag.Type.Parse(input, visitor, accounter);
            Assert.Equal(
                [
                    "list:INT:3",
                    "element:INT:0",
                    "int:1",
                    "element:INT:1",
                    "element:INT:2",
                    "int:3",
                    "containerEnd",
                ],
                visitor.Events);
            Assert.Equal(input.Length, input.Position);
            Assert.Equal(72, accounter.GetUsage());
        }

        using (var input = new MemoryStream(bytes))
        {
            var visitor = new RecordingVisitor
            {
                ElementHandler = (_, index) => index == 1 ? EntryResult.Break : EntryResult.Enter,
            };
            var accounter = NbtAccounter.UnlimitedHeap();
            ListTag.Type.Parse(input, visitor, accounter);
            Assert.Equal(
                ["list:INT:3", "element:INT:0", "int:1", "element:INT:1", "containerEnd"],
                visitor.Events);
            Assert.Equal(input.Length, input.Position);
            Assert.Equal(60, accounter.GetUsage());
        }

        using (var input = new MemoryStream(bytes))
        {
            var visitor = new RecordingVisitor { ListResponse = ValueResult.Break };
            var accounter = NbtAccounter.UnlimitedHeap();
            ValueResult result = ListTag.Type.Parse(input, visitor, accounter);
            Assert.Equal(ValueResult.Continue, result);
            Assert.Equal(["list:INT:3", "containerEnd"], visitor.Events);
            Assert.Equal(input.Length, input.Position);
            Assert.Equal(36, accounter.GetUsage());
        }

        using (var input = new MemoryStream(bytes))
        {
            var visitor = new RecordingVisitor { ListResponse = ValueResult.Halt };
            var accounter = NbtAccounter.UnlimitedHeap();
            ValueResult result = ListTag.Type.Parse(input, visitor, accounter);
            Assert.Equal(ValueResult.Halt, result);
            Assert.Equal(["list:INT:3"], visitor.Events);
            Assert.Equal(5, input.Position);
            Assert.Equal(36, accounter.GetUsage());
        }
    }

    [Fact]
    public void List_child_break_skips_the_remaining_elements()
    {
        var list = new ListTag();
        list.Add(IntTag.ValueOf(1));
        list.Add(IntTag.ValueOf(2));
        list.Add(IntTag.ValueOf(3));
        byte[] bytes = WriteToBytes(list);

        using var input = new MemoryStream(bytes);
        var visitor = new RecordingVisitor { ValueResponse = ValueResult.Break };
        var accounter = NbtAccounter.UnlimitedHeap();
        ValueResult result = ListTag.Type.Parse(input, visitor, accounter);

        Assert.Equal(ValueResult.Continue, result);
        Assert.Equal(
            ["list:INT:3", "element:INT:0", "int:1", "containerEnd"],
            visitor.Events);
        Assert.Equal(input.Length, input.Position);
        Assert.Equal(60, accounter.GetUsage());
    }

    [Fact]
    public void Parse_accounts_bytes_like_java_and_restores_depth()
    {
        var list = new ListTag();
        list.Add(IntTag.ValueOf(2));
        var compound = new CompoundTag();
        compound.PutInt("a", 1);
        compound.Put("list", list);

        using (var output = new MemoryStream())
        {
            NbtIo.Write(compound, output);
            using var input = new MemoryStream(output.ToArray());
            var accounter = NbtAccounter.UnlimitedHeap();
            NbtIo.Parse(input, new RecordingVisitor(), accounter);
            Assert.Equal(250, accounter.GetUsage());
            Assert.Equal(0, accounter.GetDepth());
        }

        byte[] nestedRoot =
        [
            0x0A, 0x00, 0x00,
            0x0A, 0x00, 0x01, 0x63,
            0x00,
            0x00,
        ];
        var depthAccounter = new NbtAccounter(long.MaxValue, 1);
        using (var input = new MemoryStream(nestedRoot))
        {
            NbtAccounterException error = Assert.Throws<NbtAccounterException>(
                () => NbtIo.Parse(input, new RecordingVisitor(), depthAccounter));
            Assert.Equal("Tried to read NBT tag with too high complexity, depth > 1", error.Message);
        }

        Assert.Equal(0, depthAccounter.GetDepth());
    }

    [Fact]
    public void Tag_accept_stream_visitor_covers_leaf_tags_and_roots()
    {
        (Tag Tag, string Event)[] cases =
        [
            (ByteTag.ValueOf((sbyte)-5), "byte:-5"),
            (ShortTag.ValueOf((short)300), "short:300"),
            (IntTag.ValueOf(-42), "int:-42"),
            (LongTag.ValueOf(9L), "long:9"),
            (FloatTag.ValueOf(1.5F), "float:1.5"),
            (DoubleTag.ValueOf(-2.5), "double:-2.5"),
            (StringTag.ValueOf("hello"), "string:hello"),
            (new ByteArrayTag([1, 2, 255]), "byte[]:1,2,255"),
            (new IntArrayTag([1, -2, 300]), "int[]:1,-2,300"),
            (new LongArrayTag([1L, -2L]), "long[]:1,-2"),
            (EndTag.Instance, "end"),
        ];

        foreach ((Tag tag, string expected) in cases)
        {
            var visitor = new RecordingVisitor();
            ValueResult result = tag.Accept(visitor);
            Assert.Equal(ValueResult.Continue, result);
            Assert.Equal([expected], visitor.Events);
        }

        Tag rootTag = IntTag.ValueOf(7);
        var rootVisitor = new RecordingVisitor();
        rootTag.AcceptAsRoot(rootVisitor);
        Assert.Equal(["root:INT", "int:7"], rootVisitor.Events);

        var haltedVisitor = new RecordingVisitor { RootResponse = ValueResult.Halt };
        rootTag.AcceptAsRoot(haltedVisitor);
        Assert.Equal(["root:INT"], haltedVisitor.Events);

        var brokenVisitor = new RecordingVisitor { RootResponse = ValueResult.Break };
        rootTag.AcceptAsRoot(brokenVisitor);
        Assert.Equal(["root:INT"], brokenVisitor.Events);

        var list = new ListTag();
        list.Add(IntTag.ValueOf(42));
        list.Add(StringTag.ValueOf("two"));
        var compound = new CompoundTag();
        compound.Put("list", list);

        var mixedVisitor = new RecordingVisitor();
        ValueResult mixedResult = compound.Accept(mixedVisitor);
        Assert.Equal(ValueResult.Continue, mixedResult);
        Assert.Equal(
            [
                "entry:LIST",
                "entry:LIST:list",
                "list:COMPOUND:2",
                "element:COMPOUND:0",
                "entry:INT",
                "entry:INT:",
                "int:42",
                "containerEnd",
                "element:COMPOUND:1",
                "entry:STRING",
                "entry:STRING:",
                "string:two",
                "containerEnd",
                "containerEnd",
                "containerEnd",
            ],
            mixedVisitor.Events);
    }

    [Fact]
    public void ParseCompressed_reads_streams_and_files()
    {
        var tag = new CompoundTag();
        tag.PutString("name", "world");
        string[] expected =
        [
            "root:COMPOUND",
            "entry:STRING",
            "entry:STRING:name",
            "string:world",
            "containerEnd",
        ];

        using (var output = new MemoryStream())
        {
            NbtIo.WriteCompressed(tag, output);
            using var input = new MemoryStream(output.ToArray());
            var visitor = new RecordingVisitor();
            NbtIo.ParseCompressed(input, visitor, NbtAccounter.UnlimitedHeap());
            Assert.Equal(expected, visitor.Events);
        }

        string directory = Path.Combine(Path.GetTempPath(), "MinecraftDotNetTests", Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(directory);
        try
        {
            string gzipFile = Path.Combine(directory, "compressed.dat");
            NbtIo.WriteCompressed(tag, gzipFile);
            var visitor = new RecordingVisitor();
            NbtIo.ParseCompressed(gzipFile, visitor, NbtAccounter.UnlimitedHeap());
            Assert.Equal(expected, visitor.Events);
        }
        finally
        {
            Directory.Delete(directory, true);
        }

        using (var input = new MemoryStream([0x01, 0x02, 0x03, 0x04]))
        {
            IOException error = Assert.Throws<IOException>(
                () => NbtIo.ParseCompressed(input, new RecordingVisitor(), NbtAccounter.UnlimitedHeap()));
            Assert.NotNull(error.InnerException);
        }
    }

    [Fact]
    public void TagType_skip_helpers_and_parse_root()
    {
        byte[] bytePayload = WriteToBytes(new ByteArrayTag([1, 2, 255]));
        byte[] byteWithSentinel = [.. bytePayload, 0x7F];
        using (var input = new MemoryStream(byteWithSentinel))
        {
            var accounter = NbtAccounter.UnlimitedHeap();
            ByteArrayTag.Type.Skip(input, accounter);
            Assert.Equal(bytePayload.Length, input.Position);
            Assert.Equal(0x7F, input.ReadByte());
            Assert.Equal(0, accounter.GetUsage());
        }

        byte[] stringPayload = WriteToBytes(StringTag.ValueOf("hello"));
        byte[] stringWithSentinel = [.. stringPayload, 0x7F];
        using (var input = new MemoryStream(stringWithSentinel))
        {
            StringTag.Type.Skip(input, NbtAccounter.UnlimitedHeap());
            Assert.Equal(stringPayload.Length, input.Position);
            Assert.Equal(0x7F, input.ReadByte());
        }

        var list = new ListTag();
        list.Add(IntTag.ValueOf(1));
        list.Add(IntTag.ValueOf(2));
        byte[] listPayload = WriteToBytes(list);
        byte[] listWithSentinel = [.. listPayload, 0x7F];
        using (var input = new MemoryStream(listWithSentinel))
        {
            var accounter = NbtAccounter.UnlimitedHeap();
            ListTag.Type.Skip(input, accounter);
            Assert.Equal(listPayload.Length, input.Position);
            Assert.Equal(0x7F, input.ReadByte());
            Assert.Equal(0, accounter.GetDepth());
        }

        var compound = new CompoundTag();
        compound.PutInt("a", 1);
        byte[] compoundPayload = WriteToBytes(compound);
        byte[] twoCompounds = [.. compoundPayload, .. compoundPayload, 0x7F];
        using (var input = new MemoryStream(twoCompounds))
        {
            var accounter = NbtAccounter.UnlimitedHeap();
            CompoundTag.Type.Skip(input, 2, accounter);
            Assert.Equal(compoundPayload.Length * 2, input.Position);
            Assert.Equal(0x7F, input.ReadByte());
            Assert.Equal(0, accounter.GetDepth());
            Assert.Equal(0, accounter.GetUsage());
        }

        byte[] threeInts = [0, 0, 0, 1, 0, 0, 0, 2, 0, 0, 0, 3, 0x7F];
        using (var input = new MemoryStream(threeInts))
        {
            var accounter = NbtAccounter.UnlimitedHeap();
            IntTag.Type.Skip(input, 3, accounter);
            Assert.Equal(12, input.Position);
            Assert.Equal(0x7F, input.ReadByte());
            Assert.Equal(0, accounter.GetUsage());
        }

        using (var input = new MemoryStream([0, 0, 0, 7]))
        {
            var visitor = new RecordingVisitor();
            var accounter = NbtAccounter.UnlimitedHeap();
            IntTag.Type.ParseRoot(input, visitor, accounter);
            Assert.Equal(["root:INT", "int:7"], visitor.Events);
            Assert.Equal(4, input.Position);
            Assert.Equal(12, accounter.GetUsage());
        }

        using (var input = new MemoryStream([0, 0, 0, 7, 0x7F]))
        {
            var visitor = new RecordingVisitor { RootResponse = ValueResult.Break };
            var accounter = NbtAccounter.UnlimitedHeap();
            IntTag.Type.ParseRoot(input, visitor, accounter);
            Assert.Equal(["root:INT"], visitor.Events);
            Assert.Equal(4, input.Position);
            Assert.Equal(0x7F, input.ReadByte());
            Assert.Equal(0, accounter.GetUsage());
        }

        using (var input = new MemoryStream([0, 0, 0, 7]))
        {
            var visitor = new RecordingVisitor { RootResponse = ValueResult.Halt };
            var accounter = NbtAccounter.UnlimitedHeap();
            IntTag.Type.ParseRoot(input, visitor, accounter);
            Assert.Equal(["root:INT"], visitor.Events);
            Assert.Equal(0, input.Position);
            Assert.Equal(0, accounter.GetUsage());
        }

        TagType invalid = TagTypes.GetType(13);
        using (var input = new MemoryStream())
        {
            var accounter = NbtAccounter.UnlimitedHeap();
            IOException parseError = Assert.Throws<IOException>(
                () => invalid.Parse(input, new RecordingVisitor(), accounter));
            Assert.Equal("Invalid tag id: 13", parseError.Message);

            IOException skipError = Assert.Throws<IOException>(() => invalid.Skip(input, accounter));
            Assert.Equal("Invalid tag id: 13", skipError.Message);

            IOException countSkipError = Assert.Throws<IOException>(
                () => invalid.Skip(input, 2, accounter));
            Assert.Equal("Invalid tag id: 13", countSkipError.Message);
        }
    }

    [Fact]
    public void Skip_is_best_effort_at_end_of_stream_and_end_tag_skip_is_noop()
    {
        using (var input = new MemoryStream([0x03, 0x00, 0x00]))
        {
            var visitor = new RecordingVisitor { RootResponse = ValueResult.Break };
            NbtIo.Parse(input, visitor, NbtAccounter.UnlimitedHeap());
            Assert.Equal(["root:INT"], visitor.Events);
            Assert.Equal(3, input.Position);
        }

        using (var input = new MemoryStream([0x01, 0x02]))
        {
            var accounter = NbtAccounter.UnlimitedHeap();
            IntTag.Type.Skip(input, accounter);
            Assert.Equal(2, input.Position);
            IntTag.Type.Skip(input, accounter);
            Assert.Equal(2, input.Position);
            Assert.Equal(0, accounter.GetUsage());
        }

        using (var input = new MemoryStream([0x00, 0x05, 0x01, 0x02, 0x03]))
        {
            StringTag.Type.Skip(input, NbtAccounter.UnlimitedHeap());
            Assert.Equal(5, input.Position);
        }

        using (var input = new MemoryStream([0x7F]))
        {
            EndTag.Type.Skip(input, int.MaxValue, NbtAccounter.UnlimitedHeap());
            Assert.Equal(0, input.Position);
            Assert.Equal(0x7F, input.ReadByte());
        }

        using (var input = new MemoryStream([0x03, 0x00, 0x00, 0x00, 0x01]))
        {
            var visitor = new RecordingVisitor { ListResponse = ValueResult.Break };
            var accounter = NbtAccounter.UnlimitedHeap();
            ValueResult result = ListTag.Type.Parse(input, visitor, accounter);
            Assert.Equal(ValueResult.Continue, result);
            Assert.Equal(["list:INT:1", "containerEnd"], visitor.Events);
            Assert.Equal(5, input.Position);
            Assert.Equal(36, accounter.GetUsage());
            Assert.Equal(0, accounter.GetDepth());
        }
    }

    [Fact]
    public void Parse_rejects_malformed_list_and_invalid_root_id()
    {
        using (var input = new MemoryStream([0x03, 0xFF, 0xFF, 0xFF, 0xFF]))
        {
            var accounter = new NbtAccounter(1000, 3);
            NbtFormatException error = Assert.Throws<NbtFormatException>(
                () => ListTag.Type.Parse(input, new RecordingVisitor(), accounter));
            Assert.Equal("ListTag length cannot be negative: -1", error.Message);
            Assert.Equal(0, accounter.GetDepth());
        }

        using (var input = new MemoryStream([0x0D, 0x00, 0x00]))
        {
            var visitor = new RecordingVisitor();
            IOException error = Assert.Throws<IOException>(
                () => NbtIo.Parse(input, visitor, NbtAccounter.UnlimitedHeap()));
            Assert.Equal("Invalid tag id: 13", error.Message);
            Assert.Equal(["root:INVALID[13]"], visitor.Events);
        }

        using (var input = new MemoryStream([0x0D]))
        {
            var visitor = new RecordingVisitor { RootResponse = ValueResult.Halt };
            NbtIo.Parse(input, visitor, NbtAccounter.UnlimitedHeap());
            Assert.Equal(["root:INVALID[13]"], visitor.Events);
            Assert.Equal(1, input.Position);
        }
    }

    private static byte[] WriteToBytes(Tag tag)
    {
        using var output = new MemoryStream();
        tag.Write(output);
        return output.ToArray();
    }

    private sealed class RecordingVisitor : StreamTagVisitor
    {
        public List<string> Events { get; } = [];

        public ValueResult RootResponse { get; set; } = ValueResult.Continue;

        public ValueResult ListResponse { get; set; } = ValueResult.Continue;

        public ValueResult ValueResponse { get; set; } = ValueResult.Continue;

        public ValueResult ContainerEndResponse { get; set; } = ValueResult.Continue;

        public ValueResult EndResponse { get; set; } = ValueResult.Continue;

        public EntryResult EntryResponse { get; set; } = EntryResult.Enter;

        public EntryResult NamedEntryResponse { get; set; } = EntryResult.Enter;

        public EntryResult ElementResponse { get; set; } = EntryResult.Enter;

        public Func<TagType, ValueResult>? RootHandler { get; set; }

        public Func<TagType, int, ValueResult>? ListHandler { get; set; }

        public Func<TagType, EntryResult>? EntryHandler { get; set; }

        public Func<TagType, string, EntryResult>? NamedEntryHandler { get; set; }

        public Func<TagType, int, EntryResult>? ElementHandler { get; set; }

        public ValueResult VisitRootEntry(TagType type)
        {
            Events.Add("root:" + type.Name);
            return RootHandler?.Invoke(type) ?? RootResponse;
        }

        public ValueResult VisitList(TagType elementType, int size)
        {
            Events.Add($"list:{elementType.Name}:{size}");
            return ListHandler?.Invoke(elementType, size) ?? ListResponse;
        }

        public EntryResult VisitEntry(TagType type)
        {
            Events.Add("entry:" + type.Name);
            return EntryHandler?.Invoke(type) ?? EntryResponse;
        }

        public EntryResult VisitEntry(TagType type, string id)
        {
            Events.Add($"entry:{type.Name}:{id}");
            return NamedEntryHandler?.Invoke(type, id) ?? NamedEntryResponse;
        }

        public EntryResult VisitElement(TagType type, int index)
        {
            Events.Add($"element:{type.Name}:{index}");
            return ElementHandler?.Invoke(type, index) ?? ElementResponse;
        }

        public ValueResult VisitContainerEnd()
        {
            Events.Add("containerEnd");
            return ContainerEndResponse;
        }

        public ValueResult VisitEnd()
        {
            Events.Add("end");
            return EndResponse;
        }

        public ValueResult Visit(string value)
        {
            Events.Add("string:" + value);
            return ValueResponse;
        }

        public ValueResult Visit(sbyte value)
        {
            Events.Add("byte:" + value.ToString(CultureInfo.InvariantCulture));
            return ValueResponse;
        }

        public ValueResult Visit(short value)
        {
            Events.Add("short:" + value.ToString(CultureInfo.InvariantCulture));
            return ValueResponse;
        }

        public ValueResult Visit(int value)
        {
            Events.Add("int:" + value.ToString(CultureInfo.InvariantCulture));
            return ValueResponse;
        }

        public ValueResult Visit(long value)
        {
            Events.Add("long:" + value.ToString(CultureInfo.InvariantCulture));
            return ValueResponse;
        }

        public ValueResult Visit(float value)
        {
            Events.Add("float:" + value.ToString(CultureInfo.InvariantCulture));
            return ValueResponse;
        }

        public ValueResult Visit(double value)
        {
            Events.Add("double:" + value.ToString(CultureInfo.InvariantCulture));
            return ValueResponse;
        }

        public ValueResult Visit(byte[] value)
        {
            Events.Add("byte[]:" + string.Join(",", value));
            return ValueResponse;
        }

        public ValueResult Visit(int[] value)
        {
            Events.Add("int[]:" + string.Join(",", value));
            return ValueResponse;
        }

        public ValueResult Visit(long[] value)
        {
            Events.Add("long[]:" + string.Join(",", value));
            return ValueResponse;
        }
    }
}
