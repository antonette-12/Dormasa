using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace Dormasa.Web.Models
{
    public class LandlordViewingSetting
    {
        [Key]
        public int Id { get; set; }

        [Required]
        public int LandlordId { get; set; }

        [ForeignKey(nameof(LandlordId))]
        public AppUser? Landlord { get; set; }

        [Range(6, 20)]
        public int StartHour { get; set; } = 9;

        [Range(7, 21)]
        public int EndHour { get; set; } = 17;

        public bool IsSundayOpen { get; set; } = false;

        [Range(15, 120)]
        public int VisitLengthMinutes { get; set; } = 30;

        [Range(1, 5)]
        public int SlotsPerHour { get; set; } = 1;

        [StringLength(600)]
        public string? BlockedDatesCsv { get; set; }
    }
}