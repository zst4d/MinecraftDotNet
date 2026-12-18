namespace MinecraftDotNet.Core;

/// <summary>
/// Minimal port of Java 26.3 <c>net.minecraft.ReportedException</c>.
/// </summary>
public class ReportedException : Exception
{
    public ReportedException(CrashReport report)
        : base(report.Title, report.Exception)
    {
        Report = report;
    }

    public CrashReport Report { get; }
}