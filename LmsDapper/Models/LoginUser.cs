namespace LmsDapper.Models;

public sealed class LoginUser
{
    public long Id { get; set; }
    public string FirstName { get; set; } = "";
    public byte Status { get; set; }
}