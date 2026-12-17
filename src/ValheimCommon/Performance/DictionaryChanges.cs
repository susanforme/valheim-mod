using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq.Expressions;
using System.Reflection;

namespace ValheimCommon.Performance;

// A count alone misses remove/add or replacement in the same tick. Use a
// version only for the standard dictionary, and always scan on unknown runtimes.
internal sealed class DictionaryChanges
{
    private readonly bool _canTrack;
    private object _source;
    private Func<int> _read;
    private int _version;
    private int _count;

    internal DictionaryChanges(bool trackReplacements = false)
    {
        _canTrack = !trackReplacements || DetectsReplacements();
    }

    // Some runtimes bump the version on insert but not on assignment.
    // Profile IDs are append-only. Jotunn must also detect a new value for an existing key.
    private static bool DetectsReplacements()
    {
        var probe = new Dictionary<int, int> { [0] = 1 };
        var read = TryBind(probe);
        if (read == null) return false;
        int before = read();
        probe[0] = 2;
        return read() != before;
    }

    internal bool Unchanged(object source)
    {
        if (!ReferenceEquals(source, _source))
        {
            _source = source;
            _read = _canTrack ? TryBind(source) : null;
            _count = -1;
        }
        return _read != null && _count == ((IDictionary)source).Count && _version == _read();
    }

    // Only acknowledge a complete traversal. A failed import must be retried.
    internal void Scanned(object source)
    {
        if (_read == null || !ReferenceEquals(source, _source)) return;
        _version = _read();
        _count = ((IDictionary)source).Count;
    }

    private static Func<int> TryBind(object source)
    {
        Type type = source.GetType();
        if (!type.IsGenericType || type.GetGenericTypeDefinition() != typeof(Dictionary<,>)) return null;
        try
        {
            const BindingFlags flags = BindingFlags.Instance | BindingFlags.NonPublic;
            var version = type.GetField("_version", flags) ?? type.GetField("version", flags);
            if (version?.FieldType != typeof(int)) return null;
            var read = Expression.Lambda<Func<int>>(Expression.Field(Expression.Constant(source), version)).Compile();
            _ = read();
            return read;
        }
        catch (Exception)
        {
            return null;
        }
    }
}
