using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations.Schema;
using System.ComponentModel.DataAnnotations;
using System.Linq;
using System.Web;

namespace MinibusTaxiSystem.Models
{
    public class TripCharge
    {
        [Key]
        public int TripChargeId { get; set; }

        [Required]
        public int TripRequestId { get; set; }

        [Required]
        [Range(0, double.MaxValue)]
        public decimal Amount { get; set; }

        [StringLength(500)]
        public string ChargeBreakdown { get; set; }

        [Required]
        public string Status { get; set; } = "Pending"; // Pending, Accepted, Rejected

        public string RejectionReason { get; set; }
        public DateTime ChargedDate { get; set; } = DateTime.Now;
        public DateTime? ResponseDate { get; set; }

        // New fields for workflow tracking
        public string CreatedBy { get; set; } // Owner, Admin
        public int? CreatedById { get; set; } // OwnerId or Admin UserId
        public DateTime? AdminReviewedDate { get; set; }
        public DateTime? SentToCustomerDate { get; set; }

        // Navigation Property
        [ForeignKey("TripRequestId")]
        public virtual TripRequest TripRequest { get; set; }
    }
}