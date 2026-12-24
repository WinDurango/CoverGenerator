namespace WinDurango.CoverGenerator;

public static class Constants
{
    /// <summary>
    /// Serilog console output line template
    /// </summary>
    public const string ConsoleOutputTemplate =
        "{Timestamp:HH:mm:ss} [{Level:u3} | {SourceContext}] {Message:lj}{NewLine}{Exception}";
}