using FootballPredictor.Cli;

namespace FootballPredictor.Cli.Tests;

public class CliArgsTests
{
    [Fact]
    public void Parse_Defaults()
    {
        var args = CliArgsParser.Parse(["ingest"]);

        Assert.Equal(new CliArgs("ingest", "data", "out", null, 2000), args);
    }

    [Fact]
    public void Parse_Today()
    {
        var args = CliArgsParser.Parse(["predict", "--today", "2026-12-03"]);

        Assert.Equal(new DateOnly(2026, 12, 3), args.Today);
    }

    [Fact]
    public void Parse_AllOptions()
    {
        var args = CliArgsParser.Parse(["backtest", "--data", "d", "--out", "o", "--from", "2010"]);

        Assert.Equal(new CliArgs("backtest", "d", "o", null, 2010), args);
    }

    [Fact]
    public void Parse_UnknownCommand_Throws()
    {
        Assert.Throws<ArgumentException>(() => CliArgsParser.Parse(["train"]));
    }

    [Fact]
    public void Parse_UnknownOption_Throws()
    {
        Assert.Throws<ArgumentException>(() => CliArgsParser.Parse(["ingest", "--verbose", "yes"]));
    }

    [Fact]
    public void Parse_NoArguments_Throws()
    {
        Assert.Throws<ArgumentException>(() => CliArgsParser.Parse([]));
    }
}
