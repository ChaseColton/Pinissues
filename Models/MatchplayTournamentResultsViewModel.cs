namespace Pinissues.Models
{
    public class MatchplayTournamentResultsViewModel
    {
        public int TournamentId { get; set; }
        public string? Name { get; set; }
        public string? Status { get; set; }
        public string? Type { get; set; }
        public string? StartUtc { get; set; }
        public List<MatchplayStandingRow> Standings { get; set; } = [];
    }
}
