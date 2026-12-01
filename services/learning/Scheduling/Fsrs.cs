namespace Ayence.Learning.Scheduling;

public enum Grade { Again = 1, Hard = 2, Good = 3, Easy = 4 }

public sealed record CardState(double Stability, double Difficulty, DateTimeOffset Due, DateTimeOffset LastReview, int Reps, int Lapses);

public sealed record ReviewOutcome(CardState State, int IntervalDays);

public sealed record FsrsParameters(double RequestedRetention = 0.9, int MaximumInterval = 365);

public sealed class Fsrs(FsrsParameters? parameters = null)
{
    private static readonly double[] W =
    [
        0.4872, 1.4003, 3.7145, 13.8206, 5.1618, 1.2298, 0.8975, 0.0310, 1.6474,
        0.1367, 1.0461, 2.1072, 0.0793, 0.3246, 1.5870, 0.2272, 2.8755,
    ];
    private const double Decay = -0.5;
    private const double Factor = 19.0 / 81.0;

    public FsrsParameters Parameters { get; } = parameters ?? new FsrsParameters();

    private static double ClampD(double d) => Math.Clamp(d, 1, 10);
    private static double ClampS(double s) => Math.Clamp(s, 0.01, 36500);

    public static double Retrievability(double elapsedDays, double stability) =>
        Math.Pow(1 + Factor * elapsedDays / stability, Decay);

    public int Interval(double stability)
    {
        var days = stability / Factor * (Math.Pow(Parameters.RequestedRetention, 1 / Decay) - 1);
        return Math.Clamp((int)Math.Round(days), 1, Parameters.MaximumInterval);
    }

    public static (double Stability, double Difficulty) Initial(Grade g) =>
        (ClampS(W[(int)g - 1]), ClampD(W[4] - Math.Exp(W[5] * ((int)g - 1)) + 1));

    public static double NextDifficulty(double d, Grade g)
    {
        var next = d - W[6] * ((int)g - 3);
        var easyInitial = ClampD(W[4] - Math.Exp(W[5] * 3) + 1);
        return ClampD(W[7] * easyInitial + (1 - W[7]) * next);
    }

    public static double StabilityOnRecall(double d, double s, double r, Grade g)
    {
        var hard = g == Grade.Hard ? W[15] : 1;
        var easy = g == Grade.Easy ? W[16] : 1;
        var increase = Math.Exp(W[8]) * (11 - d) * Math.Pow(s, -W[9]) * (Math.Exp(W[10] * (1 - r)) - 1) * hard * easy;
        return ClampS(s * (1 + increase));
    }

    public static double StabilityOnLapse(double d, double s, double r) =>
        ClampS(W[11] * Math.Pow(d, -W[12]) * (Math.Pow(s + 1, W[13]) - 1) * Math.Exp(W[14] * (1 - r)));

    public ReviewOutcome Review(CardState? card, Grade g, DateTimeOffset at)
    {
        if (card is null)
        {
            var (s0, d0) = Initial(g);
            var iv0 = Interval(s0);
            return new ReviewOutcome(new CardState(s0, d0, at.AddDays(iv0), at, 1, g == Grade.Again ? 1 : 0), iv0);
        }

        var elapsed = Math.Max(0, (at - card.LastReview).TotalDays);
        var r = Retrievability(elapsed, card.Stability);
        var d = NextDifficulty(card.Difficulty, g);
        var s = g == Grade.Again ? StabilityOnLapse(card.Difficulty, card.Stability, r)
                                 : StabilityOnRecall(card.Difficulty, card.Stability, r, g);
        var iv = Interval(s);
        return new ReviewOutcome(
            new CardState(s, d, at.AddDays(iv), at, card.Reps + 1, card.Lapses + (g == Grade.Again ? 1 : 0)), iv);
    }

    public IReadOnlyDictionary<Grade, int> Preview(CardState? card, DateTimeOffset at) =>
        Enum.GetValues<Grade>().ToDictionary(g => g, g => Review(card, g, at).IntervalDays);
}
