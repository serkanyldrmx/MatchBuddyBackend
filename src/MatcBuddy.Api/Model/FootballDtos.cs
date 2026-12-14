namespace MatcBuddy.Api.Model
{
    public class FootballClubDto
    {
        public string Id { get; set; } = string.Empty;
        public string Name { get; set; } = string.Empty;
        public string? Colour1 { get; set; }
        public string? Colour2 { get; set; }
        public string? Badge { get; set; }
    }

    public class FootballClubsDto
    {
        public bool Ready { get; set; }
        public string? Season { get; set; }
        public List<FootballClubDto> Clubs { get; set; } = new();
    }

    public class FootballStandingDto
    {
        public int Rank { get; set; }
        public string ClubId { get; set; } = string.Empty;
        public string Name { get; set; } = string.Empty;
        public string? Badge { get; set; }
        public int Played { get; set; }
        public int Win { get; set; }
        public int Draw { get; set; }
        public int Loss { get; set; }
        public int GoalsFor { get; set; }
        public int GoalsAgainst { get; set; }
        public int GoalDifference => GoalsFor - GoalsAgainst;
        public int Points { get; set; }
        /// <summary>Son 5 sonuç, eskiden yeniye: W / D / L.</summary>
        public List<string> Form { get; set; } = new();
    }

    public class FootballMatchDto
    {
        public string Id { get; set; } = string.Empty;
        public int Round { get; set; }
        /// <summary>Türkiye saati.</summary>
        public DateTime Kickoff { get; set; }
        public string HomeId { get; set; } = string.Empty;
        public string HomeName { get; set; } = string.Empty;
        public string? HomeBadge { get; set; }
        public string AwayId { get; set; } = string.Empty;
        public string AwayName { get; set; } = string.Empty;
        public string? AwayBadge { get; set; }
        public int? HomeScore { get; set; }
        public int? AwayScore { get; set; }
        public bool IsHome { get; set; }
        public bool IsLive { get; set; }
        /// <summary>Tutulan takım açısından: W / D / L (oynanmış maçta).</summary>
        public string? Result { get; set; }
    }

    public class MyClubDto
    {
        /// <summary>null: oyuncu henüz takım seçmedi.</summary>
        public FootballClubDto? Club { get; set; }
        public bool Ready { get; set; }
        public string? Season { get; set; }
        public DateTime? UpdatedAt { get; set; }
        public FootballStandingDto? Standing { get; set; }
        public List<FootballMatchDto> Last { get; set; } = new();
        public List<FootballMatchDto> Next { get; set; } = new();
        public List<FootballStandingDto> Table { get; set; } = new();
    }

    public class SetMyClubRequest
    {
        /// <summary>null / boş: seçimi kaldır.</summary>
        public string? ClubId { get; set; }
    }
}
