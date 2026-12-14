namespace RaceDay.Models
{
    /* Associative entity: links a Participant, an Event and the Category they chose.
       Resolves the many-to-many relationship between Users and Events. */
    public class Enrolment
    {
        public int EnrolmentId { get; set; }
        public int ParticipantId { get; set; }
        public int EventId { get; set; }
        public int CategoryId { get; set; }
        public DateTime EnrolmentDate { get; set; }
        public string Status { get; set; } = EnrolmentStatuses.Pending;

        public AppUser Participant { get; set; } = null!;
        public Event Event { get; set; } = null!;
        public Category Category { get; set; } = null!;

        /* 0..1 - an enrolment has at most one result. */
        public Result? Result { get; set; }
    }
}
