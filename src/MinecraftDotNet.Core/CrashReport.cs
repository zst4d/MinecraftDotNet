using System.Text;

namespace MinecraftDotNet.Core;

/// <summary>
/// Minimal port of Java 26.3 <c>net.minecraft.CrashReport</c> used by registry loading.
/// </summary>
public class CrashReport
{
    public CrashReport(string title, Exception exception)
    {
        Title = title;
        Exception = exception;
    }

    public string Title { get; }

    public Exception Exception { get; }

    private readonly List<CrashReportCategory> _details = new();

    public CrashReportCategory AddCategory(string name)
    {
        var category = new CrashReportCategory(name);
        _details.Add(category);
        return category;
    }

    public static CrashReport ForThrowable(Exception exception, string title)
    {
        if (exception is ReportedException reported)
        {
            return reported.Report;
        }

        return new CrashReport(title, exception);
    }

    public string GetDetails()
    {
        var builder = new StringBuilder();
        foreach (CrashReportCategory category in _details)
        {
            category.GetDetails(builder);
            builder.Append("\n\n");
        }

        return builder.ToString();
    }
}

public class CrashReportCategory
{
    private sealed record Entry(string Key, string Value)
    {
        public Entry(string key, object? rawValue)
            : this(key, rawValue switch
            {
                null => "~~NULL~~",
                Exception exception => "~~ERROR~~ " + exception.GetType().Name + ": " + (exception.Message ?? "null"),
                _ => rawValue.ToString() ?? "null",
            })
        {
        }
    }

    private readonly List<Entry> _entries = new();

    public CrashReportCategory(string name)
    {
        Name = name;
    }

    public string Name { get; }

    public CrashReportCategory SetDetail(string key, Func<string> callback)
    {
        ArgumentNullException.ThrowIfNull(key);
        ArgumentNullException.ThrowIfNull(callback);
        try
        {
            SetDetail(key, callback());
        }
        catch (Exception exception)
        {
            SetDetailError(key, exception);
        }

        return this;
    }

    public CrashReportCategory SetDetail(string key, object? value)
    {
        ArgumentNullException.ThrowIfNull(key);
        _entries.Add(new Entry(key, value));
        return this;
    }

    public void SetDetailError(string key, Exception? error)
    {
        SetDetail(key, error);
    }

    public void GetDetails(StringBuilder builder)
    {
        ArgumentNullException.ThrowIfNull(builder);
        builder.Append("-- ").Append(Name).Append(" --\n");
        builder.Append("Details:");
        foreach (Entry entry in _entries)
        {
            builder.Append("\n\t").Append(entry.Key).Append(": ").Append(entry.Value);
        }
    }
}