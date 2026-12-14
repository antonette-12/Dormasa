using System.ComponentModel.DataAnnotations;

namespace Dormasa.Web.Models
{
    public class University
    {
        [Key]
        public int Id { get; set; }

        [Required]
        [StringLength(120)]
        public string Name { get; set; } = string.Empty;

        [Required]
        [StringLength(60)]
        public string ShortName { get; set; } = string.Empty;

        [Required]
        [StringLength(80)]
        public string Area { get; set; } = string.Empty;

        public double Latitude { get; set; } = 14.5979;

        public double Longitude { get; set; } = 121.0108;

        public ICollection<Accommodation> Accommodations { get; set; } = new List<Accommodation>();
    }
}