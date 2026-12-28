namespace LmsDapper.Models;

public sealed class TermStats
{
    public string TermCode { get; set; } = "";
    public int Enrolled { get; set; }
    public int Completed { get; set; }
    public int Failed { get; set; }
    public decimal? AverageScore { get; set; }
}