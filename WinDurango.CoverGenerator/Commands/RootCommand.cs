using System.ComponentModel.DataAnnotations;
using DotMake.CommandLine;
using Microsoft.Extensions.Logging;
using SkiaSharp;
using WinDurango.CoverGenerator.Extensions;

namespace WinDurango.CoverGenerator.Commands;

    [CliCommand(Description = "WinDurango asset generator")]
    public class RootCommand(ILogger<RootCommand> logger);