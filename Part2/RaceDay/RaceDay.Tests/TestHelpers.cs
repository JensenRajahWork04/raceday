using System.Diagnostics.CodeAnalysis;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using RaceDay.Auth;
using RaceDay.Data;
using RaceDay.Models;

namespace RaceDay.Tests
{
    /* A tiny in-memory stand-in for the server-side session, so controllers can be tested without a web server */
    public class FakeSession : ISession
    {
        private readonly Dictionary<string, byte[]> _store = new();
        public bool IsAvailable => true;
        public string Id { get; } = Guid.NewGuid().ToString();
        public IEnumerable<string> Keys => _store.Keys;
        public void Clear() => _store.Clear();
        public Task CommitAsync(CancellationToken cancellationToken = default) => Task.CompletedTask;
        public Task LoadAsync(CancellationToken cancellationToken = default) => Task.CompletedTask;
        public void Remove(string key) => _store.Remove(key);
        public void Set(string key, byte[] value) => _store[key] = value;
        public bool TryGetValue(string key, [NotNullWhen(true)] out byte[]? value) => _store.TryGetValue(key, out value);
    }

    public static class TestHelpers
    {
        /* A fresh, empty in-memory database for each test (Run/Walk/Cycle are seeded by EnsureCreated) */
        public static AppDbContext CreateDb()
        {
            var options = new DbContextOptionsBuilder<AppDbContext>()
                .UseInMemoryDatabase(Guid.NewGuid().ToString())
                .Options;
            var db = new AppDbContext(options);
            db.Database.EnsureCreated();
            return db;
        }

        /* Gives a controller a session, optionally "logged in" as the given user and role */
        public static T WithSession<T>(T controller, int? userId = null, string? role = null) where T : ControllerBase
        {
            var session = new FakeSession();
            if (userId != null) session.SetInt32(SessionKeys.UserId, userId.Value);
            if (role != null) session.SetString(SessionKeys.Role, role);
            controller.ControllerContext = new ControllerContext
            {
                HttpContext = new DefaultHttpContext { Session = session }
            };
            return controller;
        }

        public static AppUser AddUser(AppDbContext db, string role, string email, DateOnly? dob = null)
        {
            var user = new AppUser { FullName = "Test " + role, Email = email, PasswordHash = "x", Role = role, DateOfBirth = dob };
            db.Users.Add(user);
            db.SaveChanges();
            return user;
        }

        public static Event AddEvent(AppDbContext db, int organiserId, int daysFromNow = 30)
        {
            var ev = new Event
            {
                OrganiserId = organiserId,
                EventTypeId = 1,
                Name = "Test Event",
                Location = "Durban",
                DistanceKm = 10,
                EventDate = DateTime.Now.AddDays(daysFromNow)
            };
            db.Events.Add(ev);
            db.SaveChanges();
            return ev;
        }

        public static Category AddCategory(AppDbContext db, int eventId, string name = "Open", int? minAge = null, int? maxAge = null)
        {
            var cat = new Category { EventId = eventId, Name = name, MinAge = minAge, MaxAge = maxAge };
            db.Categories.Add(cat);
            db.SaveChanges();
            return cat;
        }
    }
}