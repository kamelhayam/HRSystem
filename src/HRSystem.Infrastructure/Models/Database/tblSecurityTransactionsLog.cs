namespace HRSystem.Infrastructure.Models.Database;

public partial class TblSecurityTransactionsLog
{
    public decimal TransId { get; set; }

    public decimal EmpCode { get; set; }

    public string Date { get; set; } = null!;

    public string Time { get; set; } = null!;

    public string? ActionType { get; set; }

    public decimal? ReaderId { get; set; }

    public int? Ui { get; set; }

    public string? Ip { get; set; }

    public string? Logtype { get; set; }

    public short? VehicleType { get; set; }
}
