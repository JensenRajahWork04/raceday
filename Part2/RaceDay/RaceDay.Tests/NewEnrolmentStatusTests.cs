using Microsoft.AspNetCore.Mvc;
using RaceDay.Auth;
using RaceDay.Controllers;
using RaceDay.Dtos;
using static RaceDay.Tests.TestHelpers;

namespace RaceDay.Tests
{
    /* A new enrolment waits for the Organiser to confirm it */
    public class NewEnrolmentStatusTests
    {
        [Fact]
        public async Task Enrol_NewEnrolment_StartsAsPending()
        {
            using var db = CreateDb();
            var organiser = AddUser(db, Roles.Organiser, "org@test.com");
            var participant = AddUser(db, Roles.Participant, "pat@test.com");
            var ev = AddEvent(db, organiser.UserId);
            var cat = AddCategory(db, ev.EventId);
            var controller = WithSession(new EnrolmentsController(db), participant.UserId, Roles.Participant);

            await controller.Enrol(ev.EventId, new EnrolRequest { CategoryId = cat.CategoryId });

            Assert.Equal("Pending", db.Enrolments.Single().Status);
        }
    }
}
