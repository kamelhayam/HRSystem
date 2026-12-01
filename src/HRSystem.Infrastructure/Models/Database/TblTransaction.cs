namespace HRSystem.Infrastructure.Models.Database;

public partial class TblTransaction
{
    public int TransId { get; set; }

    public decimal EmpCode { get; set; }

    public string Date { get; set; } = null!;

    public string Time { get; set; } = null!;

    public string ActionType { get; set; } = null!;

    public decimal? ReaderId { get; set; }

    public int? Ui { get; set; }

    public string? ActionType2 { get; set; }

    public int? InegartionStatus { get; set; }
}