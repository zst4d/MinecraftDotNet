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
            builder.AppendLine();
        }

        return builder.ToString();
    }
}

public class CrashReportCategory
{
    private readonly Dictionary<string, Func<string>> _details = new();

    public CrashReportCategory(string name)
    {
        Name = name;
    }

    public string Name { get; }

    public void SetDetail(string key, Func<string> value)
    {
        ArgumentNullException.ThrowIfNull(key);
        ArgumentNullException.ThrowIfNull(value);
        _details[key] = value;
    }

    public void GetDetails(StringBuilder builder)
    {
        ArgumentNullException.ThrowIfNull(builder);
        builder.AppendLine(Name + ":");
        foreach (KeyValuePair<string, Func<string>> detail in _details)
        {
            builder.Append(detail.Key).Append(": ").AppendLine(detail.Value());
        }
    }
}