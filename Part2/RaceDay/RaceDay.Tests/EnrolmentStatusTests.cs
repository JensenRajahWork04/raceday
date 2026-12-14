using Microsoft.AspNetCore.Mvc;
using RaceDay.Auth;
using RaceDay.Controllers;
using RaceDay.Data;
using RaceDay.Dtos;
using RaceDay.Models;
using static RaceDay.Tests.TestHelpers;

namespace RaceDay.Tests
{
    /* PUT api/enrolments/{id}/status: only the owning Organiser may change an enrolment's status */
    public class EnrolmentStatusTests
    {
        private static (AppDbContext Db, Event Ev, Enrolment Enrolment, AppUser Organiser) Arrange()
        {
            var db = CreateDb();
            var organiser = AddUser(db, Roles.Organiser, "org@test.com");
            var participant = AddUser(db, Roles.Participant, "pat@test.com");
            var ev = AddEvent(db, organiser.UserId);
            var cat = AddCategory(db, ev.EventId);
            var enrolment = new Enrolment { ParticipantId = participant.UserId, EventId = ev.EventId, CategoryId = cat.CategoryId };
            db.Enrolments.Add(enrolment);
            db.SaveChanges();
            return (db, ev, enrolment, organiser);
        }

        [Fact]
        public async Task UpdateStatus_OwningOrganiser_ConfirmsEnrolment()
        {
            var (db, _, enrolment, organiser) = Arrange();
            using (db)
            {
                var controller = WithSession(new EnrolmentsController(db), organiser.UserId, Roles.Organiser);

                var result = await controller.UpdateStatus(enrolment.EnrolmentId, new UpdateEnrolmentStatusRequest { Status = "Confirmed" });

                Assert.IsType<OkObjectResult>(result);
                Assert.Equal("Confirmed", db.Enrolments.Single().Status);
            }
        }

        [Fact]
        public async Task UpdateStatus_DifferentOrganiser_Returns403()
        {
            var (db, _, enrolment, _) = Arrange();
            using (db)
            {
                var other = AddUser(db, Roles.Organiser, "other@test.com");
                var controller = WithSession(new EnrolmentsController(db), other.UserId, Roles.Organiser);

                var result = await controller.UpdateStatus(enrolment.EnrolmentId, new UpdateEnrolmentStatusRequest { Status = "Confirmed" });

                var status = Assert.IsType<StatusCodeResult>(result);
                Assert.Equal(403, status.StatusCode);
                Assert.Equal("Pending", db.Enrolments.Single().Status);
            }
        }

        [Fact]
        public async Task UpdateStatus_UnknownStatus_Returns400()
        {
            var (db, _, enrolment, organiser) = Arrange();
            using (db)
            {
                var controller = WithSession(new EnrolmentsController(db), organiser.UserId, Roles.Organiser);

                var result = await controller.UpdateStatus(enrolment.EnrolmentId, new UpdateEnrolmentStatusRequest { Status = "Banana" });

                Assert.IsType<BadRequestObjectResult>(result);
            }
        }

        [Fact]
        public async Task UpdateStatus_UnknownEnrolment_Returns404()
        {
            var (db, _, _, organiser) = Arrange();
            using (db)
            {
                var controller = WithSession(new EnrolmentsController(db), organiser.UserId, Roles.Organiser);

                var result = await controller.UpdateStatus(9999, new UpdateEnrolmentStatusRequest { Status = "Confirmed" });

                Assert.IsType<NotFoundObjectResult>(result);
            }
        }
    }
}
