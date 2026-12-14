using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Abstractions;
using Microsoft.AspNetCore.Mvc.Filters;
using Microsoft.AspNetCore.Routing;
using RaceDay.Auth;
using RaceDay.Controllers;
using RaceDay.Data;
using RaceDay.Dtos;
using RaceDay.Models;
using static RaceDay.Tests.TestHelpers;

namespace RaceDay.Tests
{
    /* Registration and login */
    public class AuthTests
    {
        private static RegisterRequest NewRegister(string email = "a@test.com", string role = "Organiser") => new RegisterRequest
        {
            FullName = "Test User",
            Email = email,
            Password = "Password123",
            Role = role
        };

        [Fact]
        public async Task Register_ValidRequest_Returns201AndStoresHashedPassword()
        {
            using var db = CreateDb();
            var controller = new AuthController(db);

            var result = await controller.Register(NewRegister());

            var created = Assert.IsType<ObjectResult>(result);
            Assert.Equal(201, created.StatusCode);
            var profile = Assert.IsType<UserProfileResponse>(created.Value);
            Assert.Equal("a@test.com", profile.Email);
            Assert.NotEqual("Password123", db.Users.Single().PasswordHash); /* never stored in plain text */
        }

        [Fact]
        public async Task Register_DuplicateEmail_Returns409()
        {
            using var db = CreateDb();
            var controller = new AuthController(db);
            await controller.Register(NewRegister());

            var result = await controller.Register(NewRegister());

            Assert.IsType<ConflictObjectResult>(result);
        }

        [Fact]
        public async Task Login_ValidCredentials_Returns200AndStartsSession()
        {
            using var db = CreateDb();
            await new AuthController(db).Register(NewRegister());
            var controller = WithSession(new AuthController(db));

            var result = await controller.Login(new LoginRequest { Email = "a@test.com", Password = "Password123" });

            var ok = Assert.IsType<OkObjectResult>(result);
            var auth = Assert.IsType<AuthResponse>(ok.Value);
            Assert.Equal("Organiser", auth.Role);
            Assert.Equal(auth.UserId, controller.HttpContext.Session.GetInt32(SessionKeys.UserId));
        }

        [Fact]
        public async Task Login_WrongPassword_Returns401()
        {
            using var db = CreateDb();
            await new AuthController(db).Register(NewRegister());
            var controller = WithSession(new AuthController(db));

            var result = await controller.Login(new LoginRequest { Email = "a@test.com", Password = "WrongPassword" });

            Assert.IsType<UnauthorizedObjectResult>(result);
        }

        [Fact]
        public async Task Login_UnknownEmail_Returns401()
        {
            using var db = CreateDb();
            var controller = WithSession(new AuthController(db));

            var result = await controller.Login(new LoginRequest { Email = "nobody@test.com", Password = "Password123" });

            Assert.IsType<UnauthorizedResult>(result);
        }
    }

    /* Role-based access: the [SessionAuthorize] filter */
    public class SessionAuthorizeTests
    {
        private static AuthorizationFilterContext MakeContext(int? userId, string? role)
        {
            var session = new FakeSession();
            if (userId != null) session.SetInt32(SessionKeys.UserId, userId.Value);
            if (role != null) session.SetString(SessionKeys.Role, role);
            var http = new DefaultHttpContext { Session = session };
            var actionContext = new ActionContext(http, new RouteData(), new ActionDescriptor());
            return new AuthorizationFilterContext(actionContext, new List<IFilterMetadata>());
        }

        [Fact]
        public void NotLoggedIn_Returns401()
        {
            var context = MakeContext(null, null);
            new SessionAuthorizeAttribute(Roles.Organiser).OnAuthorization(context);
            Assert.IsType<UnauthorizedResult>(context.Result);
        }

        [Fact]
        public void LoggedInAsWrongRole_Returns403()
        {
            var context = MakeContext(1, Roles.Participant);
            new SessionAuthorizeAttribute(Roles.Organiser).OnAuthorization(context);
            var result = Assert.IsType<StatusCodeResult>(context.Result);
            Assert.Equal(403, result.StatusCode);
        }

        [Fact]
        public void LoggedInAsCorrectRole_IsAllowed()
        {
            var context = MakeContext(1, Roles.Organiser);
            new SessionAuthorizeAttribute(Roles.Organiser).OnAuthorization(context);
            Assert.Null(context.Result);
        }

        [Fact]
        public void NoRoleRequired_AnyLoggedInUserIsAllowed()
        {
            var context = MakeContext(1, Roles.Participant);
            new SessionAuthorizeAttribute().OnAuthorization(context);
            Assert.Null(context.Result);
        }
    }

    /* Event management by an Organiser */
    public class EventTests
    {
        private static EventRequest NewEventRequest(int eventTypeId = 1) => new EventRequest
        {
            Name = "Durban 10K",
            Location = "Durban Beachfront",
            DistanceKm = 10,
            EventDate = DateTime.Now.AddDays(60),
            EventTypeId = eventTypeId
        };

        [Fact]
        public async Task CreateEvent_AsOrganiser_Returns201AndOwnsEvent()
        {
            using var db = CreateDb();
            var organiser = AddUser(db, Roles.Organiser, "org@test.com");
            var controller = WithSession(new EventsController(db, null!), organiser.UserId, Roles.Organiser);

            var result = await controller.CreateEvent(NewEventRequest());

            var created = Assert.IsType<ObjectResult>(result);
            Assert.Equal(201, created.StatusCode);
            Assert.Equal(organiser.UserId, db.Events.Single().OrganiserId);
        }

        [Fact]
        public async Task CreateEvent_UnknownEventType_Returns400()
        {
            using var db = CreateDb();
            var organiser = AddUser(db, Roles.Organiser, "org@test.com");
            var controller = WithSession(new EventsController(db, null!), organiser.UserId, Roles.Organiser);

            var result = await controller.CreateEvent(NewEventRequest(eventTypeId: 99));

            Assert.IsType<BadRequestObjectResult>(result);
        }

        [Fact]
        public async Task UpdateEvent_ByDifferentOrganiser_Returns403()
        {
            using var db = CreateDb();
            var owner = AddUser(db, Roles.Organiser, "owner@test.com");
            var other = AddUser(db, Roles.Organiser, "other@test.com");
            var ev = AddEvent(db, owner.UserId);
            var controller = WithSession(new EventsController(db, null!), other.UserId, Roles.Organiser);

            var result = await controller.UpdateEvent(ev.EventId, NewEventRequest());

            var status = Assert.IsType<StatusCodeResult>(result);
            Assert.Equal(403, status.StatusCode);
        }

        [Fact]
        public async Task DeleteEvent_ByOwner_Returns204AndRemovesIt()
        {
            using var db = CreateDb();
            var owner = AddUser(db, Roles.Organiser, "owner@test.com");
            var ev = AddEvent(db, owner.UserId);
            var controller = WithSession(new EventsController(db, null!), owner.UserId, Roles.Organiser);

            var result = await controller.DeleteEvent(ev.EventId);

            Assert.IsType<NoContentResult>(result);
            Assert.Empty(db.Events);
        }

        [Fact]
        public async Task GetEvent_UnknownId_Returns404()
        {
            using var db = CreateDb();
            var controller = new EventsController(db, null!);

            var result = await controller.GetEvent(999);

            Assert.IsType<NotFoundObjectResult>(result);
        }
    }

    /* Enrolments: success and failure */
    public class EnrolmentTests
    {
        /* Creates an organiser, a future event with one category, and a participant */
        private static (AppDbContext db, Event ev, Category cat, AppUser participant) Arrange(DateOnly? dob = null, int? minAge = null, int? maxAge = null, int daysFromNow = 30)
        {
            var db = CreateDb();
            var organiser = AddUser(db, Roles.Organiser, "org@test.com");
            var ev = AddEvent(db, organiser.UserId, daysFromNow);
            var cat = AddCategory(db, ev.EventId, "Open", minAge, maxAge);
            var participant = AddUser(db, Roles.Participant, "pat@test.com", dob);
            return (db, ev, cat, participant);
        }

        [Fact]
        public async Task Enrol_ValidRequest_Returns201()
        {
            var (db, ev, cat, participant) = Arrange();
            using (db)
            {
                var controller = WithSession(new EnrolmentsController(db), participant.UserId, Roles.Participant);

                var result = await controller.Enrol(ev.EventId, new EnrolRequest { CategoryId = cat.CategoryId });

                var created = Assert.IsType<ObjectResult>(result);
                Assert.Equal(201, created.StatusCode);
                Assert.Single(db.Enrolments);
            }
        }

        [Fact]
        public async Task Enrol_SameEventTwice_Returns409()
        {
            var (db, ev, cat, participant) = Arrange();
            using (db)
            {
                var controller = WithSession(new EnrolmentsController(db), participant.UserId, Roles.Participant);
                await controller.Enrol(ev.EventId, new EnrolRequest { CategoryId = cat.CategoryId });

                var result = await controller.Enrol(ev.EventId, new EnrolRequest { CategoryId = cat.CategoryId });

                Assert.IsType<ConflictObjectResult>(result);
            }
        }

        [Fact]
        public async Task Enrol_CategoryFromAnotherEvent_Returns400()
        {
            var (db, ev, cat, participant) = Arrange();
            using (db)
            {
                var otherEvent = AddEvent(db, ev.OrganiserId);
                var otherCat = AddCategory(db, otherEvent.EventId, "Elsewhere");
                var controller = WithSession(new EnrolmentsController(db), participant.UserId, Roles.Participant);

                var result = await controller.Enrol(ev.EventId, new EnrolRequest { CategoryId = otherCat.CategoryId });

                Assert.IsType<BadRequestObjectResult>(result);
            }
        }

        [Fact]
        public async Task Enrol_EventAlreadyHappened_Returns400()
        {
            var (db, ev, cat, participant) = Arrange(daysFromNow: -5);
            using (db)
            {
                var controller = WithSession(new EnrolmentsController(db), participant.UserId, Roles.Participant);

                var result = await controller.Enrol(ev.EventId, new EnrolRequest { CategoryId = cat.CategoryId });

                Assert.IsType<BadRequestObjectResult>(result);
            }
        }

        [Fact]
        public async Task Enrol_AgeOutsideCategoryRange_Returns400()
        {
            /* Category is for 10-17 year olds; participant was born in 1990 */
            var (db, ev, cat, participant) = Arrange(dob: new DateOnly(1990, 1, 1), minAge: 10, maxAge: 17);
            using (db)
            {
                var controller = WithSession(new EnrolmentsController(db), participant.UserId, Roles.Participant);

                var result = await controller.Enrol(ev.EventId, new EnrolRequest { CategoryId = cat.CategoryId });

                Assert.IsType<BadRequestObjectResult>(result);
            }
        }
    }
}