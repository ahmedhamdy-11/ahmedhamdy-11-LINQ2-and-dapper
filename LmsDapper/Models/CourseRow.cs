namespace LmsDapper.Models;

public sealed class CourseRow
{
    public string Code { get; set; } = "";
    public string Title { get; set; } = "";
    public int CreditHours { get; set; }
    public string DepartmentName { get; set; } = "";
}