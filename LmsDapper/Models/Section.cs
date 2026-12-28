namespace LmsDapper.Models;

public sealed class Section
{
    public long Id { get; set; }
    public string SectionCode { get; set; } = "";
    public int CourseId { get; set; }
    public Course? Course { get; set; }
}