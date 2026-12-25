using DotMake.CommandLine;

namespace WinDurango.CoverGenerator.Commands.Generate;

[CliCommand(Description = "Generate an asset", Parent = typeof(RootCommand), Name = "generate")]
public class RootGenerateCommand;