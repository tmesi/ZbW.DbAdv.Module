namespace EFCoreDemo
{
    using EFCoreDemo.Models;
    using Microsoft.EntityFrameworkCore;
    using Microsoft.EntityFrameworkCore.Diagnostics;

    public class CourseContext : DbContext
    {
        private const string ConnectionString = "Server=.;Database=EFCoreDemo;Trusted_Connection=True;TrustServerCertificate=True";

        private readonly bool useLazyLoading;

        // Parameterloser Konstruktor: wird von dotnet ef (Migrationen) verwendet, ohne Lazy Loading
        public CourseContext()
            : this(false)
        {
        }

        // useLazyLoading = true: Navigationen werden beim ersten Zugriff nachgeladen (Proxies)
        public CourseContext(bool useLazyLoading)
        {
            this.useLazyLoading = useLazyLoading;
        }

        // SQL-Logging für die Demo ein- und ausschalten (gilt für neu erzeugte Contexts)
        public static bool LogSql { get; set; } = true;

        // Anzahl der ausgeführten SQL-Befehle seit dem letzten ResetSqlCount()
        public static int SqlCount { get; private set; }

        public DbSet<Course> Courses { get; set; }

        public DbSet<Author> Authors { get; set; }

        public DbSet<Tag> Tags { get; set; }

        public DbSet<CourseTag> CourseTags { get; set; }

        public DbSet<Category> Categories { get; set; }

        public static void ResetSqlCount()
        {
            SqlCount = 0;
        }

        protected override void OnConfiguring(DbContextOptionsBuilder optionsBuilder)
        {
            if (useLazyLoading)
            {
                optionsBuilder.UseLazyLoadingProxies();
            }

            optionsBuilder.UseSqlServer(ConnectionString);

            // Daten in Log und Fehlermeldungen zeigen (z. B. Schlüsselwerte) – nur für Demos, nie in Produktion
            optionsBuilder.EnableSensitiveDataLogging();

            if (LogSql)
            {
                // Nur erfolgreich ausgeführte SQL-Befehle an WriteSql weitergeben
                optionsBuilder.LogTo(
                    (eventId, logLevel) => eventId.Id == RelationalEventId.CommandExecuted.Id,
                    WriteSql);
            }
        }

        protected override void OnModelCreating(ModelBuilder modelBuilder)
        {
            // n:m Course – Tag über die Verbindungstabelle CourseTags
            modelBuilder.Entity<CourseTag>()
                .HasKey(ct => new { ct.CourseId, ct.TagId });

            modelBuilder.Entity<CourseTag>()
                .HasOne(ct => ct.Course)
                .WithMany(c => c.CourseTags)
                .HasForeignKey(ct => ct.CourseId);

            modelBuilder.Entity<CourseTag>()
                .HasOne(ct => ct.Tag)
                .WithMany(t => t.CourseTags)
                .HasForeignKey(ct => ct.TagId);

            // Seed-Daten: anonyme Objekte, weil AuthorId und CategoryId Shadow Properties sind
            modelBuilder.Entity<Category>().HasData(
                new { Id = 1, Name = "Web Development" },
                new { Id = 2, Name = "Programming Languages" },
                new { Id = 3, Name = "Science" });

            modelBuilder.Entity<Tag>().HasData(
                new { Id = 1, Name = "c#" },
                new { Id = 2, Name = "angularjs" },
                new { Id = 3, Name = "javascript" },
                new { Id = 4, Name = "nodejs" },
                new { Id = 5, Name = "oop" },
                new { Id = 6, Name = "linq" });

            modelBuilder.Entity<Author>().HasData(
                new { Id = 1, Name = "Bill Gates" },
                new { Id = 2, Name = "Anthony Alicea" },
                new { Id = 3, Name = "Eric Wise" },
                new { Id = 4, Name = "Tom Owsiak" },
                new { Id = 5, Name = "John Smith" });

            modelBuilder.Entity<Course>().HasData(
                new
                {
                    Id = 1,
                    Title = "C# Basics",
                    AuthorId = 1,
                    FullPrice = 49.2m,
                    Description = "Description for C# Basics",
                    Level = CourseLevel.Beginner,
                    CategoryId = 1
                },
                new
                {
                    Id = 2,
                    Title = "C# Intermediate",
                    AuthorId = 1,
                    FullPrice = 49.2m,
                    Description = "Description for C# Intermediate",
                    Level = CourseLevel.Beginner,
                    CategoryId = 1
                },
                new
                {
                    Id = 3,
                    Title = "C# Advanced",
                    AuthorId = 1,
                    FullPrice = 69.9m,
                    Description = "Description for C# Advanced",
                    Level = CourseLevel.Advanced,
                    CategoryId = 1
                },
                new
                {
                    Id = 4,
                    Title = "Javascript: Understanding the Weird Parts",
                    AuthorId = 2,
                    FullPrice = 149.0m,
                    Description = "Description for Javascript",
                    Level = CourseLevel.Intermediate,
                    CategoryId = 1
                },
                new
                {
                    Id = 5,
                    Title = "Learn and Understand AngularJS",
                    AuthorId = 2,
                    FullPrice = 99m,
                    Description = "Description for AngularJS",
                    Level = CourseLevel.Intermediate,
                    CategoryId = 1
                },
                new
                {
                    Id = 6,
                    Title = "Learn and Understand NodeJS",
                    AuthorId = 2,
                    FullPrice = 149m,
                    Description = "Description for NodeJS",
                    Level = CourseLevel.Advanced,
                    CategoryId = 1
                },
                new
                {
                    Id = 7,
                    Title = "Programming for Complete Beginners",
                    AuthorId = 3,
                    FullPrice = 45m,
                    Description = "Description for Programming for Beginners",
                    Level = CourseLevel.Advanced,
                    CategoryId = 1
                },
                new
                {
                    Id = 8,
                    Title = "A 16 Hour C# Course with Visual Studio 2013",
                    AuthorId = 4,
                    FullPrice = 150.9m,
                    Description = "Description 16 Hour Course",
                    Level = CourseLevel.Beginner,
                    CategoryId = 1
                },
                new
                {
                    Id = 9,
                    Title = "Learn JavaScript Through Visual Studio 2013",
                    AuthorId = 4,
                    FullPrice = 20m,
                    Description = "Description Learn Javascript",
                    Level = CourseLevel.Intermediate,
                    CategoryId = 1
                });

            // Tags: 1 c#, 2 angularjs, 3 javascript, 4 nodejs, 5 oop, 6 linq
            modelBuilder.Entity<CourseTag>().HasData(
                new { CourseId = 1, TagId = 1 },
                new { CourseId = 7, TagId = 1 },
                new { CourseId = 8, TagId = 1 },
                new { CourseId = 3, TagId = 1 },
                new { CourseId = 2, TagId = 1 },
                new { CourseId = 2, TagId = 5 },
                new { CourseId = 4, TagId = 3 },
                new { CourseId = 9, TagId = 3 },
                new { CourseId = 5, TagId = 2 },
                new { CourseId = 6, TagId = 4 });
        }

        // Zählt den Befehl und gibt ihn aus (Format siehe DemoRunner.WriteSql)
        private static void WriteSql(EventData eventData)
        {
            var commandData = eventData as CommandExecutedEventData;
            if (commandData == null)
            {
                return;
            }

            SqlCount++;
            DemoRunner.WriteSql(SqlCount, commandData.Command, commandData.Duration);
        }
    }
}
