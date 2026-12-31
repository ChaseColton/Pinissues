namespace Pinissues.Models;

public class TimeOutMatchplayTournamentViewModel
{
    public int TournamentId { get; set; }
    public string Name { get; set; } = string.Empty;
    public string Status { get; set; } = string.Empty;
    public DateTime? StartUtc { get; set; }
    public string? LocationName { get; set; }
    public List<TimeOutParticipantSummary> Participants { get; set; } = new();
}

