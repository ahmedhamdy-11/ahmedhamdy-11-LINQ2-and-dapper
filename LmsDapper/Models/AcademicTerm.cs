namespace LmsDapper.Models;

public sealed class AcademicTerm
{
    public int Id { get; set; }
    public short AcademicYear { get; set; }
    public string TermCode { get; set; } = "";
    public string Name { get; set; } = "";
    public DateTime StartDate { get; set; }
    public DateTime EndDate { get; set; }
    public DateTime RegistrationStartDate { get; set; }
    public DateTime RegistrationEndDate { get; set; }
    public byte Status { get; set; }
}