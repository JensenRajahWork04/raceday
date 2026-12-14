using Microsoft.EntityFrameworkCore;
using RaceDay.Models;

namespace RaceDay.Data
{
    /* The EF Core "bridge" to SQL Server. Every table in the Part 1 SQL script is
       described here (names, lengths, constraints, relationships) so that the
       code-first migration produces the same schema as docs/RaceDay_Database_Script.sql. */
    public class AppDbContext : DbContext
    {
        public AppDbContext(DbContextOptions<AppDbContext> options) : base(options)
        {
        }

        public DbSet<AppUser> Users => Set<AppUser>();
        public DbSet<EventType> EventTypes => Set<EventType>();
        public DbSet<Event> Events => Set<Event>();
        public DbSet<Category> Categories => Set<Category>();
        public DbSet<Enrolment> Enrolments => Set<Enrolment>();
        public DbSet<Result> Results => Set<Result>();
        public DbSet<Sponsor> Sponsors => Set<Sponsor>();
        public DbSet<EventSponsor> EventSponsors => Set<EventSponsor>();

        protected override void OnModelCreating(ModelBuilder modelBuilder)
        {
            base.OnModelCreating(modelBuilder);

            /* NOTE ON DELETE BEHAVIOUR: by default EF makes every required foreign key
               cascade on delete. SQL Server rejects that when several cascade paths
               lead to one table (Users is referenced from three tables). The SQL script
               uses NO ACTION everywhere except Results -> Enrolments, so we say the same
               here with DeleteBehavior.Restrict (which SQL Server creates as NO ACTION). */

            /* Users */
            modelBuilder.Entity<AppUser>(entity =>
            {
                entity.ToTable("Users", t =>
                    t.HasCheckConstraint("CK_Users_Role", "[Role] IN ('Organiser', 'Participant')"));

                entity.HasKey(u => u.UserId);
                entity.Property(u => u.FullName).HasMaxLength(150).IsRequired();
                entity.Property(u => u.DateOfBirth).HasColumnType("date");
                entity.Property(u => u.Email).HasMaxLength(200).IsRequired();
                entity.Property(u => u.PasswordHash).HasMaxLength(500).IsRequired();
                entity.Property(u => u.Role).HasMaxLength(20).IsRequired();
                entity.Property(u => u.PhoneNumber).HasMaxLength(20);
                entity.Property(u => u.ProfilePictureUrl).HasMaxLength(500);
                entity.Property(u => u.CreatedAt).HasColumnType("datetime2").HasDefaultValueSql("SYSDATETIME()");

                entity.HasIndex(u => u.Email).IsUnique().HasDatabaseName("UQ_Users_Email");
            });

            /* EventTypes (lookup, seeded) */
            modelBuilder.Entity<EventType>(entity =>
            {
                entity.ToTable("EventTypes", t =>
                    t.HasCheckConstraint("CK_EventTypes_TypeName", "[TypeName] IN ('Run', 'Walk', 'Cycle')"));

                entity.HasKey(t => t.EventTypeId);
                entity.Property(t => t.TypeName).HasMaxLength(20).IsRequired();
                entity.HasIndex(t => t.TypeName).IsUnique().HasDatabaseName("UQ_EventTypes_TypeName");

                entity.HasData(
                    new EventType { EventTypeId = 1, TypeName = "Run" },
                    new EventType { EventTypeId = 2, TypeName = "Walk" },
                    new EventType { EventTypeId = 3, TypeName = "Cycle" });
            });

            /* Events */
            modelBuilder.Entity<Event>(entity =>
            {
                entity.ToTable("Events", t =>
                    t.HasCheckConstraint("CK_Events_DistanceKm", "[DistanceKm] > 0"));

                entity.HasKey(e => e.EventId);
                entity.Property(e => e.EventId).HasColumnName("EventID"); /* spelled this way in the SQL script */
                entity.Property(e => e.Name).HasMaxLength(150).IsRequired();
                entity.Property(e => e.Description); /* no max length = NVARCHAR(MAX) */
                entity.Property(e => e.EventDate).HasColumnType("datetime2");
                entity.Property(e => e.Location).HasMaxLength(200).IsRequired();
                entity.Property(e => e.DistanceKm).HasPrecision(6, 2);
                entity.Property(e => e.BannerImageUrl).HasMaxLength(500);

                entity.HasOne(e => e.Organiser)
                      .WithMany(u => u.OrganisedEvents)
                      .HasForeignKey(e => e.OrganiserId)
                      .OnDelete(DeleteBehavior.Restrict)
                      .HasConstraintName("FK_Events_Organiser");

                entity.HasOne(e => e.EventType)
                      .WithMany(t => t.Events)
                      .HasForeignKey(e => e.EventTypeId)
                      .OnDelete(DeleteBehavior.Restrict)
                      .HasConstraintName("FK_Events_EventType");
            });

            /* Categories */
            modelBuilder.Entity<Category>(entity =>
            {
                entity.ToTable("Categories", t =>
                    t.HasCheckConstraint("CK_Categories_AgeRange",
                        "[MinAge] IS NULL OR [MaxAge] IS NULL OR [MinAge] <= [MaxAge]"));

                entity.HasKey(c => c.CategoryId);
                entity.Property(c => c.Name).HasMaxLength(100).IsRequired();
                entity.Property(c => c.DistanceKm).HasPrecision(6, 2);

                entity.HasIndex(c => new { c.EventId, c.Name }).IsUnique().HasDatabaseName("UQ_Categories_EventName");

                entity.HasOne(c => c.Event)
                      .WithMany(e => e.Categories)
                      .HasForeignKey(c => c.EventId)
                      .OnDelete(DeleteBehavior.Restrict)
                      .HasConstraintName("FK_Categories_Event");
            });

            /* Enrolments */
            modelBuilder.Entity<Enrolment>(entity =>
            {
                entity.ToTable("Enrolments", t =>
                    t.HasCheckConstraint("CK_Enrolments_Status", "[Status] IN ('Pending', 'Confirmed', 'Cancelled')"));

                entity.HasKey(e => e.EnrolmentId);
                entity.Property(e => e.EnrolmentDate).HasColumnType("datetime2").HasDefaultValueSql("SYSDATETIME()");
                entity.Property(e => e.Status).HasMaxLength(20).IsRequired().HasDefaultValue(EnrolmentStatuses.Pending);

                entity.HasIndex(e => new { e.ParticipantId, e.EventId }).IsUnique().HasDatabaseName("UQ_Enrolments_ParticipantEvent");

                entity.HasOne(e => e.Participant)
                      .WithMany(u => u.Enrolments)
                      .HasForeignKey(e => e.ParticipantId)
                      .OnDelete(DeleteBehavior.Restrict)
                      .HasConstraintName("FK_Enrolments_Participant");

                entity.HasOne(e => e.Event)
                      .WithMany(ev => ev.Enrolments)
                      .HasForeignKey(e => e.EventId)
                      .OnDelete(DeleteBehavior.Restrict)
                      .HasConstraintName("FK_Enrolments_Event");

                entity.HasOne(e => e.Category)
                      .WithMany(c => c.Enrolments)
                      .HasForeignKey(e => e.CategoryId)
                      .OnDelete(DeleteBehavior.Restrict)
                      .HasConstraintName("FK_Enrolments_Category");
            });

            /* Results */
            modelBuilder.Entity<Result>(entity =>
            {
                entity.ToTable("Results", t =>
                {
                    t.HasCheckConstraint("CK_Results_FinishTime", "[FinishTimeSeconds] IS NULL OR [FinishTimeSeconds] >= 0");
                    t.HasCheckConstraint("CK_Results_FinishPosition", "[FinishPosition] IS NULL OR [FinishPosition] > 0");
                });

                entity.HasKey(r => r.ResultId);
                entity.Property(r => r.CapturedAt).HasColumnType("datetime2").HasDefaultValueSql("SYSDATETIME()");

                /* One enrolment has at most one result (the 1 to 0..1 on the ERD). */
                entity.HasIndex(r => r.EnrolmentId).IsUnique().HasDatabaseName("UQ_Results_Enrolment");

                /* The ONE cascade in the whole schema: delete an enrolment and its result goes too. */
                entity.HasOne(r => r.Enrolment)
                      .WithOne(e => e.Result)
                      .HasForeignKey<Result>(r => r.EnrolmentId)
                      .OnDelete(DeleteBehavior.Cascade)
                      .HasConstraintName("FK_Results_Enrolment");

                entity.HasOne(r => r.CapturedBy)
                      .WithMany(u => u.CapturedResults)
                      .HasForeignKey(r => r.CapturedByUserId)
                      .OnDelete(DeleteBehavior.Restrict)
                      .HasConstraintName("FK_Results_CapturedBy");
            });

            /* Sponsors */
            modelBuilder.Entity<Sponsor>(entity =>
            {
                entity.ToTable("Sponsors");

                entity.HasKey(s => s.SponsorId);
                entity.Property(s => s.Name).HasMaxLength(150).IsRequired();
                entity.Property(s => s.Email).HasMaxLength(200);
                entity.Property(s => s.PhoneNumber).HasMaxLength(20);
                entity.Property(s => s.LogoUrl).HasMaxLength(500);
                entity.Property(s => s.TaxNumber).HasMaxLength(50);

                entity.HasIndex(s => s.Name).IsUnique().HasDatabaseName("UQ_Sponsors_Name");
            });

            /* EventSponsors */
            modelBuilder.Entity<EventSponsor>(entity =>
            {
                entity.ToTable("EventSponsors", t =>
                    t.HasCheckConstraint("CK_EventSponsors_Amount", "[Amount] IS NULL OR [Amount] >= 0"));

                entity.HasKey(es => es.EventSponsorshipId);
                entity.Property(es => es.Amount).HasPrecision(12, 2);
                entity.Property(es => es.GearProvided).HasMaxLength(300);

                entity.HasIndex(es => new { es.EventId, es.SponsorId }).IsUnique().HasDatabaseName("UQ_EventSponsors_EventSponsor");

                entity.HasOne(es => es.Event)
                      .WithMany(e => e.EventSponsors)
                      .HasForeignKey(es => es.EventId)
                      .OnDelete(DeleteBehavior.Restrict)
                      .HasConstraintName("FK_EventSponsors_Event");

                entity.HasOne(es => es.Sponsor)
                      .WithMany(s => s.EventSponsors)
                      .HasForeignKey(es => es.SponsorId)
                      .OnDelete(DeleteBehavior.Restrict)
                      .HasConstraintName("FK_EventSponsors_Sponsor");
            });
        }
    }
}
