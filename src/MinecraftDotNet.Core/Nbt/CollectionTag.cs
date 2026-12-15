namespace MinecraftDotNet.Nbt;

/// <summary>
/// A tag that holds a sequence of values: a list tag or an array tag.
/// Port of the Java 26.3 <c>net.minecraft.nbt.CollectionTag</c> interface.
/// </summary>
/// <remarks>
/// Java returns <c>Tag</c> from <see cref="Get"/>. The array tags return a boxed
/// numeric tag (for example <c>ByteTag</c>), so <see cref="Get"/> stays
/// <see cref="Tag"/>-typed here as well.
/// </remarks>
public interface CollectionTag : Tag, IEnumerable<Tag>
{
    void Clear();

    bool SetTag(int index, Tag tag);

    bool AddTag(int index, Tag tag);

    Tag Remove(int index);

    Tag Get(int index);

    int Size();

    bool IsEmpty => Size() == 0;

    // Java's default iterator walks by index with the live size.
    IEnumerator<Tag> IEnumerable<Tag>.GetEnumerator() => new CollectionTagEnumerator(this);

    System.Collections.IEnumerator System.Collections.IEnumerable.GetEnumerator() =>
        ((IEnumerable<Tag>)this).GetEnumerator();

    private sealed class CollectionTagEnumerator(CollectionTag owner) : IEnumerator<Tag>
    {
        private int _index;
        private Tag? _current;

        public Tag Current => _current ?? throw new InvalidOperationException();

        object System.Collections.IEnumerator.Current => Current;

        public bool MoveNext()
        {
            if (_index < owner.Size())
            {
                _current = owner.Get(_index++);
                return true;
            }

            _current = null;
            return false;
        }

        public void Reset() => _index = 0;

        public void Dispose()
        {
        }
    }
}
