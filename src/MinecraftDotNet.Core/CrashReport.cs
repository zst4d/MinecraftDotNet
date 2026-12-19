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

    public CrashReportCategory AddCategory(string name) => AddCategory(name, 1);

    public CrashReportCategory AddCategory(string name, int nestedOffset)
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
    private sealed record Entry(string Key, string Value);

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
            return SetDetail(key, callback());
        }
        catch (Exception exception)
        {
            return SetDetailError(key, exception);
        }
    }

    public CrashReportCategory SetDetail(string key, object? value)
    {
        ArgumentNullException.ThrowIfNull(key);
        string detail = value switch
        {
            null => "~~NULL~~",
            Exception exception => "~~ERROR~~ " + exception.GetType().Name + ": " + (exception.Message ?? "null"),
            _ => value.ToString() ?? "null",
        };
        _entries.Add(new Entry(key, detail));
        return this;
    }

    public CrashReportCategory SetDetailError(string key, Exception error)
    {
        ArgumentNullException.ThrowIfNull(error);
        return SetDetail(key, (object)error);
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