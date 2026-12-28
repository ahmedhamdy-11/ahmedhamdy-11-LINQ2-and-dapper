namespace LmsDapper.Models;

public class StudentUpdateRow
{
    public string StudentNumber { get; set; } = "";

    public decimal? CurrentGpa { get; set; }

    public string? EmergencyContactPhone { get; set; }
}