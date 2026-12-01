# Football Predictor: design

Status: approved (2026-12-01)

## Why

This is a portfolio project. It should show that I can take a real problem from raw data to a running product: fetch data, build and evaluate models honestly, and ship something people can open in a browser.

Raw accuracy is not the selling point. Football is noisy, and bookmaker odds are a very strong benchmark that few hobby models beat. The project is judged on method instead: probabilistic forecasts, proper scoring rules, no data leakage, and an honest comparison against the market.

## What it is

A pipeline that runs every week. It:

1. downloads the latest results,
2. refits a ladder of models,
3. predicts home win, draw and away win probabilities for the coming fixtures,
4. publishes them to a static website, together with a backtest report and a running track record of earlier predictions.

## Goals

- Weekly predictions for one league, published automatically to a public website.
- A backtest report comparing every model against simple baselines and against closing odds, using log loss, Brier score and RPS (ranked probability score).
- A live track record. Every published prediction is kept and scored once the result is in.
- A clean, tested C# codebase with CI.
- Jupyter notebooks that explore the data and check the C# models against reference implementations in Python.

## Non-goals (v1)

- Player-level data, lineups, injuries.
- A custom xG model.
- In-play predictions.
- More than one league. Adding a league later should be easy, but v1 ships one.
- User accounts or any backend server.
- Betting advice, stake sizing or lists of "value bets".

## Anti-goals

- Results that look good because of leakage, meaning anything trained on information that was not known before kickoff.
- Claiming the model beats the bookmakers without out-of-sample evidence.
- Over-engineering: microservices, containers, cloud databases. The dataset is small.
- Using odds as a model input. Odds are the benchmark. As an input, the model would mostly copy the market.

## Constraints

- Free to run. No paid APIs or hosting.
- Data comes from football-data.co.uk CSV files (results, match statistics, odds). FBref removed its advanced stats in January 2026, so there is no free xG source to rely on.
- football-data.co.uk claims copyright on its CSV files. Raw data is downloaded at runtime and never committed.
- Development machine: Windows with .NET SDK 10.0.103 and Anaconda.
- The repository must be public to use GitHub Pages for free.

## Approaches considered

1. **All C#.** Fastest route to a polished product and shows architecture, testing and automation. Weak for exploration, since C# notebooks (Polyglot Notebooks) were deprecated in 2026.
2. **C# for everything that runs, Python notebooks as a scratchpad.** Chosen. The product side uses the language I know best, the analysis side gives a realistic start in Python, and production stays in one language.
3. **All Python.** Best ecosystem for data science, but a slower start and less of the software engineering side on show.

## Decided

- Language split: C# (.NET 10) for ingestion, models, evaluation, the command line tool and the website. Python only in `analysis/`.
- Static website on GitHub Pages, updated by a weekly GitHub Actions job.
- League: Premier League. It has the richest free data (match statistics and odds for about 25 seasons) and runs August to May. Eliteserien is a candidate for a later version.

## Proposed defaults (open to change)

**Models.** A ladder. Each step has to beat the one before it on validation RPS to stay in.

0. Base rates: league-wide home, draw and away frequencies.
1. Elo rating with home advantage.
2. Dixon-Coles: Poisson goal model with attack and defence strength per team, home advantage, a correction for low-scoring results and time-decay weighting. Fitted by maximum likelihood.
3. Gradient boosting (ML.NET LightGBM, multiclass) on pre-match features: Elo difference, Dixon-Coles probabilities and rolling form from match statistics.

Models that do not make the cut still appear in the backtest report. The website's headline prediction comes from the best model.

**Benchmark.** Closing odds turned into probabilities with the bookmaker margin removed.

**Evaluation.** Walk-forward by matchweek over the last five complete seasons. Metrics: log loss, Brier score, RPS, plus a calibration table.

**Storage.** A DuckDB file rebuilt from the CSV files on every run. The notebooks read the same file.

**Website.** Blazor WebAssembly published as static files. It reads JSON exported by the pipeline and has three views: upcoming predictions, track record, backtest.

**Automation.**
- `ci.yml`: build and test on every push.
- `weekly.yml`: on a schedule and on manual trigger. Ingest, fit, predict, export JSON, commit the new prediction files, deploy the site.

**Tests.** xUnit with small fixture CSV files, so tests never touch the network.

**Language of code and docs.** English.

## Proposed layout

```
src/
  FootballPredictor.Core/      domain types, models, metrics (no I/O)
  FootballPredictor.Data/      CSV download and parsing, DuckDB storage
  FootballPredictor.Cli/       console app: ingest, backtest, predict, export
  FootballPredictor.Web/       Blazor WebAssembly site; exported JSON in wwwroot/data
tests/
  FootballPredictor.Core.Tests/
  FootballPredictor.Data.Tests/
analysis/                      Jupyter notebooks and environment.yml
data/                          raw CSV files and DuckDB file (git-ignored)
docs/design.md
.github/workflows/
```

## Left to the builder

- Optimiser for Dixon-Coles: an existing numerics library or a hand-written one.
- Elo parameters (K factor, home advantage), tuned on validation seasons.
- Promoted teams without history. Default: start them at the average rating of the relegated teams.
- Source of upcoming fixtures. First check whether football-data.co.uk publishes upcoming fixtures. Fallback: API-Football free tier, with the key stored as a GitHub secret.
- Which seasons to train on, as long as the evaluation seasons stay out of training.
- Time of the weekly run.
- Visual design of the site.
