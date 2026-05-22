using System.Collections.Generic;

namespace inventoryweb.ViewModels
{
    public class TypeStatCard
    {
        public string TableName { get; set; } = "";
        public string DisplayName { get; set; } = "";
        public int Total { get; set; }
        public Dictionary<string, int> StatusCounts { get; set; } = new();
        public Dictionary<string, int> SourceCounts { get; set; } = new();
    }

    public class StatisticsViewModel
    {
        public List<TypeStatCard> Cards { get; set; } = new();
        public List<string> AllStatuses { get; set; } = new();
        public List<string> AllSources { get; set; } = new();
    }
}