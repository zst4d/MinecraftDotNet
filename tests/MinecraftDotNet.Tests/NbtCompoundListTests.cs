using MinecraftDotNet.Nbt;
using Xunit;

namespace MinecraftDotNet.Tests;

public class NbtCompoundListTests
{
    [Fact]
    public void Compound_put_get_remove_and_contains()
    {
        var compound = new CompoundTag();
        Assert.True(compound.IsEmpty());
        Assert.Null(compound.Get("missing"));
        Assert.False(compound.Contains("missing"));

        compound.PutInt("a", 1);
        compound.PutString("b", "text");
        Assert.Equal(2, compound.Size());
        Assert.Equal(IntTag.ValueOf(1), compound.Get("a"));
        Assert.Equal("text", compound.GetString("b"));
        Assert.True(compound.Contains("a"));

        Tag? old = compound.PutInt("a", 2);
        Assert.Equal(IntTag.ValueOf(1), old);
        Assert.Equal(2, compound.Size());

        Tag? removed = compound.Remove("a");
        Assert.Equal(IntTag.ValueOf(2), removed);
        Assert.Null(compound.Get("a"));
        Assert.Null(compound.Remove("a"));
    }

    [Fact]
    public void Compound_put_typed_helpers()
    {
        var compound = new CompoundTag();
        compound.PutByte("byte", (sbyte)-5);
        compound.PutShort("short", (short)300);
        compound.PutLong("long", 123456789L);
        compound.PutFloat("float", 1.25F);
        compound.PutDouble("double", 2.5);
        compound.PutBoolean("bool", true);
        compound.PutByteArray("bytes", [1, 2]);
        compound.PutIntArray("ints", [3]);
        compound.PutLongArray("longs", [4L]);

        Assert.Equal((sbyte)-5, compound.GetByteOr("byte", 0));
        Assert.Equal((short)300, compound.GetShortOr("short", 0));
        Assert.Equal(123456789L, compound.GetLongOr("long", 0));
        Assert.Equal(1.25F, compound.GetFloatOr("float", 0));
        Assert.Equal(2.5, compound.GetDoubleOr("double", 0));
        Assert.True(compound.GetBooleanOr("bool", false));
        Assert.Equal(new byte[] { 1, 2 }, compound.GetByteArray("bytes"));
        Assert.Equal(new[] { 3 }, compound.GetIntArray("ints"));
        Assert.Equal(new[] { 4L }, compound.GetLongArray("longs"));
        Assert.Equal((sbyte)1, compound.GetByteOr("bool", 0));
    }

    [Fact]
    public void Compound_getters_convert_across_numeric_kinds()
    {
        var compound = new CompoundTag();
        compound.Put("v", LongTag.ValueOf(0x12345678L));
        Assert.Equal(0x12345678, compound.GetIntOr("v", -1));
        Assert.Equal((sbyte)0x78, compound.GetByteOr("v", 0));

        compound.Put("f", DoubleTag.ValueOf(-3.7));
        Assert.Equal(-4, compound.GetIntOr("f", 99));
        Assert.Equal(-4L, compound.GetLongOr("f", 99));

        compound.Put("s", StringTag.ValueOf("text"));
        Assert.Equal(7, compound.GetIntOr("s", 7));
        Assert.Null(compound.GetInt("s"));
        Assert.Equal("text", compound.GetStringOr("s", "fallback"));
        Assert.Equal("fallback", compound.GetStringOr("v", "fallback"));
    }

    [Fact]
    public void Compound_optional_getters_return_null_for_missing_or_wrong_kind()
    {
        var compound = new CompoundTag();
        compound.PutString("s", "x");
        Assert.Null(compound.GetByte("missing"));
        Assert.Null(compound.GetByte("s"));
        Assert.Null(compound.GetInt("missing"));
        Assert.Null(compound.GetCompound("s"));
        Assert.Null(compound.GetList("s"));
        Assert.Null(compound.GetByteArray("s"));
        Assert.Null(compound.GetBoolean("missing"));
        Assert.Null(compound.GetBoolean("s"));

        compound.PutByte("b", (sbyte)2);
        Assert.True(compound.GetBoolean("b"));
        Assert.Equal((sbyte)2, compound.GetByte("b"));
        compound.PutByte("b0", (sbyte)0);
        Assert.False(compound.GetBoolean("b0"));
    }

    [Fact]
    public void Compound_getCompoundOrEmpty_and_getListOrEmpty_are_fresh()
    {
        var compound = new CompoundTag();
        CompoundTag a = compound.GetCompoundOrEmpty("x");
        ListTag b = compound.GetListOrEmpty("y");
        Assert.NotSame(a, compound.GetCompoundOrEmpty("x"));
        Assert.NotSame(b, compound.GetListOrEmpty("y"));
        a.PutInt("k", 1);
        Assert.Null(compound.GetCompound("x"));

        var inner = new CompoundTag();
        compound.Put("inner", inner);
        Assert.Same(inner, compound.GetCompound("inner"));
        Assert.Same(inner, compound.GetCompoundOrEmpty("inner"));
    }

    [Fact]
    public void Compound_merge_recurses_into_compounds_and_copies_values()
    {
        var left = new CompoundTag();
        var leftInner = new CompoundTag();
        leftInner.PutInt("x", 1);
        leftInner.PutInt("y", 2);
        left.Put("inner", leftInner);
        left.PutInt("keep", 5);
        left.PutInt("replace", 1);

        var right = new CompoundTag();
        var rightInner = new CompoundTag();
        rightInner.PutInt("y", 20);
        rightInner.PutInt("z", 30);
        right.Put("inner", rightInner);
        right.PutInt("replace", 9);
        right.PutString("added", "v");

        left.Merge(right);

        CompoundTag mergedInner = left.GetCompound("inner")!;
        Assert.Equal(1, mergedInner.GetIntOr("x", -1));
        Assert.Equal(20, mergedInner.GetIntOr("y", -1));
        Assert.Equal(30, mergedInner.GetIntOr("z", -1));
        Assert.Equal(5, left.GetIntOr("keep", -1));
        Assert.Equal(9, left.GetIntOr("replace", -1));
        Assert.Equal("v", left.GetStringOr("added", ""));

        // Values are copied: later edits to the source do not leak.
        rightInner.PutInt("z", 999);
        Assert.Equal(30, mergedInner.GetIntOr("z", -1));
    }

    [Fact]
    public void Compound_keySet_entrySet_values_and_forEach()
    {
        var compound = new CompoundTag();
        compound.PutInt("a", 1);
        compound.PutString("b", "two");

        Assert.Equal(new HashSet<string> { "a", "b" }, compound.KeySet());
        Assert.Equal(2, compound.EntrySet().Count());
        Assert.Contains(compound.Values(), t => t.Equals(StringTag.ValueOf("two")));

        var seen = new List<string>();
        compound.ForEach((key, _) => seen.Add(key));
        Assert.Equal(2, seen.Count);
    }

    [Fact]
    public void Compound_equality_and_hash_match_java_map_semantics()
    {
        var a = new CompoundTag();
        a.PutInt("x", 1);
        a.PutString("y", "two");

        var b = new CompoundTag();
        b.PutString("y", "two");
        b.PutInt("x", 1);

        Assert.Equal(a, b);
        Assert.Equal(a.GetHashCode(), b.GetHashCode());
        // Java HashMap hash: sum of (keyHash ^ valueHash).
        int expected = unchecked((JavaStringHash("x") ^ IntTag.ValueOf(1).GetHashCode())
            + (JavaStringHash("y") ^ StringTag.ValueOf("two").GetHashCode()));
        Assert.Equal(expected, a.GetHashCode());

        b.PutInt("x", 2);
        Assert.NotEqual(a, b);
        Assert.Equal(0, new CompoundTag().GetHashCode());
    }

    // Java String.hashCode: h = 31*h + c over UTF-16 code units.
    private static int JavaStringHash(string value)
    {
        unchecked
        {
            int hash = 0;
            foreach (char c in value)
            {
                hash = 31 * hash + c;
            }

            return hash;
        }
    }

    [Fact]
    public void Compound_null_arguments_throw()
    {
        var compound = new CompoundTag();
        Assert.Throws<ArgumentNullException>(() => compound.Put(null!, IntTag.ValueOf(1)));
        Assert.Throws<ArgumentNullException>(() => compound.Put("x", null!));
        Assert.Throws<ArgumentNullException>(() => compound.Get(null!));
        Assert.Throws<ArgumentNullException>(() => compound.PutString("x", null!));
    }

    [Fact]
    public void List_add_get_set_remove_and_insert()
    {
        var list = new ListTag();
        Assert.True(list.IsEmpty());
        list.Add(IntTag.ValueOf(1));
        list.Add(StringTag.ValueOf("two"));
        list.Add(0, ByteTag.ValueOf((sbyte)0));

        Assert.Equal(3, list.Size());
        Assert.Equal(ByteTag.ValueOf((sbyte)0), list.Get(0));
        Assert.False(list.IsEmpty());

        Assert.Equal(IntTag.ValueOf(1), list.Set(1, LongTag.ValueOf(9L)));
        Assert.Equal(9L, list.Get(1).AsLong());

        Assert.True(list.SetTag(2, DoubleTag.ValueOf(2.5)));
        Assert.True(list.AddTag(3, EndTag.Instance));
        Assert.Equal(EndTag.Instance, list.Get(3));

        Assert.Equal(ByteTag.ValueOf((sbyte)0), list.Remove(0));
        Assert.Equal(LongTag.ValueOf(9L), list.Get(0));
        Assert.Equal(DoubleTag.ValueOf(2.5), list.Get(1));
        Assert.Equal(3, list.Size());

        list.Clear();
        Assert.True(list.IsEmpty());
        Assert.Throws<ArgumentOutOfRangeException>(() => list.Get(0));
    }

    [Fact]
    public void List_typed_getters_and_out_of_range_defaults()
    {
        var list = new ListTag();
        list.Add(IntTag.ValueOf(10));
        list.Add(StringTag.ValueOf("s"));
        list.Add(new IntArrayTag([7, 8]));
        list.Add(new LongArrayTag([9L]));

        Assert.Equal(10, list.GetIntOr(0, -1));
        Assert.Equal(-1, list.GetIntOr(1, -1));
        Assert.Equal(-1, list.GetIntOr(99, -1));
        Assert.Equal(-1, list.GetIntOr(-1, -1));
        Assert.Null(list.GetInt(99));
        Assert.Equal("s", list.GetStringOr(1, "fallback"));
        Assert.Equal("fallback", list.GetStringOr(0, "fallback"));
        Assert.Equal(new[] { 7, 8 }, list.GetIntArray(2));
        Assert.Equal(new[] { 9L }, list.GetLongArray(3));
        Assert.Equal(10.0, list.GetDoubleOr(0, -1.0));
        Assert.Equal(10F, list.GetFloatOr(0, -1F));
        Assert.Equal((short)10, list.GetShortOr(0, -1));
        Assert.Null(list.GetCompound(0));
        Assert.Equal(new CompoundTag(), list.GetCompoundOrEmpty(0));
        Assert.Equal(new ListTag(), list.GetListOrEmpty(0));
    }

    [Fact]
    public void List_compoundStream_skips_non_compounds()
    {
        var list = new ListTag();
        var a = new CompoundTag();
        var b = new CompoundTag();
        list.Add(IntTag.ValueOf(1));
        list.Add(a);
        list.Add(StringTag.ValueOf("x"));
        list.Add(b);

        var compounds = list.CompoundStream().ToList();
        Assert.Equal(2, compounds.Count);
        Assert.Same(a, compounds[0]);
        Assert.Same(b, compounds[1]);
    }

    [Fact]
    public void List_addAndUnwrap_removes_wrapper_compounds()
    {
        var list = new ListTag();

        var wrapper = new CompoundTag();
        wrapper.Put("", IntTag.ValueOf(42));
        list.AddAndUnwrap(wrapper);
        Assert.Equal(IntTag.ValueOf(42), list.Get(0));

        var plain = new CompoundTag();
        plain.Put("k", IntTag.ValueOf(1));
        list.AddAndUnwrap(plain);
        Assert.Same(plain, list.Get(1));

        var twoKeys = new CompoundTag();
        twoKeys.Put("", IntTag.ValueOf(1));
        twoKeys.Put("k", IntTag.ValueOf(2));
        list.AddAndUnwrap(twoKeys);
        Assert.Same(twoKeys, list.Get(2));

        var emptyKeyCompound = new CompoundTag();
        emptyKeyCompound.Put("", IntTag.ValueOf(3));
        list.AddAndUnwrap(emptyKeyCompound);
        Assert.Equal(IntTag.ValueOf(3), list.Get(3));
    }

    [Fact]
    public void List_addAndUnwrap_plain_compound_stays_whole()
    {
        // Java tryUnwrap only replaces a single-entry {"":value} compound.
        var list = new ListTag();
        var wrapped = new CompoundTag();
        wrapped.Put("", StringTag.ValueOf("v"));
        list.AddAndUnwrap(wrapped);
        Assert.Equal(StringTag.ValueOf("v"), list.Get(0));
    }

    [Fact]
    public void List_equality_uses_element_order()
    {
        var a = new ListTag();
        a.Add(IntTag.ValueOf(1));
        a.Add(IntTag.ValueOf(2));

        var b = new ListTag();
        b.Add(IntTag.ValueOf(1));
        b.Add(IntTag.ValueOf(2));

        var c = new ListTag();
        c.Add(IntTag.ValueOf(2));
        c.Add(IntTag.ValueOf(1));

        Assert.Equal(a, b);
        Assert.Equal(a.GetHashCode(), b.GetHashCode());
        Assert.NotEqual(a, c);
        Assert.Equal(1, new ListTag().GetHashCode());
    }
}
