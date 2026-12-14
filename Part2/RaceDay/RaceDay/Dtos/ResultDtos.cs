using System.ComponentModel.DataAnnotations;

namespace RaceDay.Dtos
{
    /* Body for POST /api/enrolments/{id}/result and PUT /api/results/{id}. */
    public class ResultRequest
    {
        [Range(0, int.MaxValue)]
        public int? FinishTimeSeconds { get; set; }

        [Range(1, int.MaxValue)]
        public int? FinishPosition { get; set; }

        [Range(1, int.MaxValue)]
        public int? TotalFinishers { get; set; }
    }

    public class ResultResponse
    {
        public int ResultId { get; set; }
        public int EnrolmentId { get; set; }
        public int EventId { get; set; }
        public string EventName { get; set; } = string.Empty;
        public int ParticipantId { get; set; }
        public string ParticipantName { get; set; } = string.Empty;
        public int? FinishTimeSeconds { get; set; }
        public int? FinishPosition { get; set; }
        public int? TotalFinishers { get; set; }
        public DateTime CapturedAt { get; set; }
    }
}
