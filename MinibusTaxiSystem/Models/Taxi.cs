using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations.Schema;
using System.ComponentModel.DataAnnotations;
using System.Linq;
using System.Web;

namespace MinibusTaxiSystem.Models
{
    public class Taxi
    {
        [Key]
        public int TaxiId { get; set; }

        [Required]
        [StringLength(20)]
        public string RegistrationNumber { get; set; }

        [Required]
        [StringLength(50)]
        public string Make { get; set; }

        [Required]
        [StringLength(50)]
        public string Model { get; set; }

        [Required]
        public int Year { get; set; }

        [Required]
        public int Capacity { get; set; } // Minimum 10 people

        [StringLength(50)]
        public string Color { get; set; }

        public string TaxiPicture { get; set; }

        [Required]
        public bool IsAvailable { get; set; } = true;

        // Foreign Keys
        public int DriverId { get; set; }
        public int OwnerId { get; set; }

        // Navigation Properties
        [ForeignKey("DriverId")]
        public virtual Driver Driver { get; set; }

        [ForeignKey("OwnerId")]
        public virtual Owner Owner { get; set; }
    }
}