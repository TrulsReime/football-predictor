using FootballPredictor.Core.Models;

namespace FootballPredictor.Core.Evaluation;

public sealed record BacktestSettings(IReadOnlySet<int> ValidationSeasons, IReadOnlySet<int> TestSeasons, int FeatureFromSeason)
{
    /// <summary>
    /// Tuning on 2016/17 to 2018/19, testing on 2021/22 to 2025/26. The two seasons in between were
    /// largely played without crowds, so they are only used as training data.
    /// </summary>
    public static BacktestSettings PremierLeague { get; } = new(
        new HashSet<int> { 2016, 2017, 2018 },
        new HashSet<int> { 2021, 2022, 2023, 2024, 2025 },
        FeatureFromSeason: 2003);
}

public sealed record ModelScore(
    string Name,
    int Matches,
    double LogLoss,
    double Brier,
    double Rps,
    double? ValidationRps,
    bool Kept,
    IReadOnlyList<CalibrationBin> Calibration);

public sealed record BacktestReport(
    DateTimeOffset GeneratedAt,
    string League,
    IReadOnlyList<string> ValidationSeasons,
    IReadOnlyList<string> TestSeasons,
    string SelectedModel,
    int Matches,
    int ExcludedWithoutOdds,
    IReadOnlyList<ModelScore> Models,
    ModelScore Benchmark);

/// <summary>What the predict command needs to rebuild the chosen model.</summary>
public sealed record ModelConfig(string SelectedModel, EloParameters Elo, DixonColesParameters DixonColes, int FeatureFromSeason);
