namespace VgcCollege.Web.Services;

public static class GradeService
{
    public static string CalculateGrade(decimal score, decimal maxScore)
    {
        if (maxScore <= 0)
        {
            throw new ArgumentOutOfRangeException(nameof(maxScore), "Max score must be greater than zero.");
        }

        if (score < 0 || score > maxScore)
        {
            throw new ArgumentOutOfRangeException(nameof(score), "Score must be between 0 and max score.");
        }

        var pct = score / maxScore * 100m;
        return pct switch
        {
            >= 85m => "A",
            >= 70m => "B",
            >= 55m => "C",
            >= 40m => "D",
            _ => "F"
        };
    }
}
