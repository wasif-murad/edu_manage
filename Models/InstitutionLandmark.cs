using System.Collections.Generic;

namespace edu_manage.Models
{
    public class InstitutionLandmark
    {
        public int Id { get; set; }
        public string Title { get; set; } = string.Empty;
        public string BengaliTitle { get; set; } = string.Empty;
        public string InstitutionName { get; set; } = string.Empty;
        public string Location { get; set; } = string.Empty;
        public string Established { get; set; } = string.Empty;
        public string Category { get; set; } = string.Empty;
        public string ShortDescription { get; set; } = string.Empty;
        public string DetailedDescription { get; set; } = string.Empty;
        public string ImageUrl { get; set; } = string.Empty;
        public string FallbackGradient { get; set; } = string.Empty;
        public string Tag { get; set; } = string.Empty;
    }
}
