namespace Pinissues.Models
{
    public class MatchplayStandingRow
    {
        public int Position { get; set; }
        public int PlayerId { get; set; }
        public string PlayerName { get; set; } = string.Empty;
        public int? IfpaId { get; set; }
        public decimal? Points { get; set; }
        public int? GamesPlayed { get; set; }
    }
}
