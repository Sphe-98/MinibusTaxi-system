using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations.Schema;
using System.ComponentModel.DataAnnotations;
using System.Linq;
using System.Web;

namespace MinibusTaxiSystem.Models
{
    public class TripRequest
    {
        [Key]
        public int TripRequestId { get; set; }

        [Required]
        [StringLength(100)]
        public string CustomerName { get; set; }

        [Required]
        [EmailAddress]
        public string CustomerEmail { get; set; }

        [Required]
        [StringLength(15)]
        public string CustomerPhone { get; set; }

        [Required]
        [StringLength(200)]
        public string PickupLocation { get; set; }

        [Required]
        [StringLength(200)]
        public string Destination { get; set; }

        [Required]
        public DateTime RequestedDate { get; set; }

        [Required]
        [Range(10, int.MaxValue, ErrorMessage = "Minimum 10 people required")]
        public int NumberOfPeople { get; set; }

        public string SpecialRequirements { get; set; }

        // Foreign Keys
        public int? TaxiId { get; set; }
        public int? DriverId { get; set; }

        // Status tracking
        [Required]
        public string Status { get; set; } = "Pending"; // Pending, Assigned, Accepted, Rejected, Completed

        public string RejectionReason { get; set; }
        public DateTime? AssignedDate { get; set; }
        public DateTime? ResponseDate { get; set; }
        public DateTime CreatedDate { get; set; } = DateTime.Now;

        // Navigation Properties
        [ForeignKey("TaxiId")]
        public virtual Taxi Taxi { get; set; }

        [ForeignKey("DriverId")]
        public virtual Driver Driver { get; set; }
        // Add this collection to link TripCharges
        public virtual ICollection<TripCharge> TripCharges { get; set; }
    }
}