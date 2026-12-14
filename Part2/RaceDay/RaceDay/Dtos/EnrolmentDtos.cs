using System.ComponentModel.DataAnnotations;

namespace RaceDay.Dtos
{
    /* Body for POST /api/events/{eventId}/enrolments. */
    public class EnrolRequest
    {
        [Range(1, int.MaxValue)]
        public int CategoryId { get; set; }
    }

    /* Body for PUT /api/enrolments/{id}/status. */
    public class UpdateEnrolmentStatusRequest
    {
        [Required]
        public string Status { get; set; } = string.Empty;
    }

    public class EnrolmentResponse
    {
        public int EnrolmentId { get; set; }
        public int ParticipantId { get; set; }
        public string ParticipantName { get; set; } = string.Empty;
        public int EventId { get; set; }
        public string EventName { get; set; } = string.Empty;
        public int CategoryId { get; set; }
        public string CategoryName { get; set; } = string.Empty;
        public DateTime EnrolmentDate { get; set; }
        public string Status { get; set; } = string.Empty;
    }
}
