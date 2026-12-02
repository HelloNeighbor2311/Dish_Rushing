/// <summary>Hell counts only delivered clean bowls and broken bowls, never held or pending dishes.</summary>
public static class HellShiftRules
{
    public enum Result { InProgress, Won, TooManyBroken, TimeExpired }

    public static Result Evaluate(int delivered, int quota, int broken, int allowedBroken, float remaining)
    {
        if (broken > allowedBroken) return Result.TooManyBroken;
        if (remaining <= 0f) return Result.TimeExpired;
        if (delivered >= quota) return Result.Won;
        return Result.InProgress;
    }
}
