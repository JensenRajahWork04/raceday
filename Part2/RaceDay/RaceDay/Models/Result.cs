namespace RaceDay.Models
{
    public class Result
    {
        public int ResultId { get; set; }
        public int EnrolmentId { get; set; }
        public int? FinishTimeSeconds { get; set; }
        public int? FinishPosition { get; set; }
        public int? TotalFinishers { get; set; }
        public int? CapturedByUserId { get; set; }
        public DateTime CapturedAt { get; set; }

        public Enrolment Enrolment { get; set; } = null!;
        public AppUser? CapturedBy { get; set; }
    }
}
