# MB02 EF Core – Code First und Migrationen Schritt für Schritt

Dieses Projekt ist absichtlich leer. In 20 Schritten wird daraus eine Kursdatenbank: zuerst Pakete, dann Models und Context, dann mehrere Migrationen und am Schluss eine View, die EF nicht selbst erzeugen kann. Nach jeder Migration lohnt sich ein Blick in die Datenbank, denn dort sieht man, was EF aus dem Code gemacht hat.

Der fertige Stand (mit Repositories und Beispielabfragen) liegt nebenan in `MB02/Samples/EFCoreDemo`. Er ist zum Nachschlagen gedacht, nicht zum Kopieren: Dort ist alles in einer einzigen Migration, und einige Details unterscheiden sich bewusst (siehe Schritt 8).

## Voraussetzungen

- .NET 9 SDK (`dotnet --list-sdks`)
- SQL Server lokal, unter Windows z. B. SQL Server Express oder Developer Edition
- Ein Werkzeug, um in die Datenbank zu schauen: SSMS unter Windows, sonst VS Code mit der Erweiterung «SQL Server (mssql)»
- Das EF-Tool für die Kommandozeile:

```powershell
dotnet tool list -g
dotnet tool install --global dotnet-ef --version 9.0.11
```

**macOS/Linux:** SQL Server läuft dort als Docker-Container. Im Connection String (Schritt 3) dann statt `Server=.;…;Trusted_Connection=True` z. B. `Server=localhost,1433;User Id=sa;Password=<Ihr Passwort>;TrustServerCertificate=True` verwenden. SSMS gibt es nur für Windows, das Diagramm in Schritt 14 entfällt dann.

## Kommandos: CLI und Package Manager Console

Die Anleitung verwendet die CLI, ausgeführt im Ordner `MB02/Samples/EFCoreDemo.Start`. Wer in Visual Studio bleiben will, nimmt die Package Manager Console und stellt dort oben «Default project» auf `EFCoreDemo.Start`.

| CLI (im Projektordner)                        | Package Manager Console                   |
| --------------------------------------------- | ----------------------------------------- |
| `dotnet add package <Paket> --version 9.0.11` | `Install-Package <Paket> -Version 9.0.11` |
| `dotnet ef migrations add <Name>`             | `Add-Migration <Name>`                    |
| `dotnet ef migrations remove`                 | `Remove-Migration`                        |
| `dotnet ef database update [<Migration>]`     | `Update-Database [<Migration>]`           |
| `dotnet ef database drop -f`                  | `Drop-Database`                           |
| `dotnet ef dbcontext scaffold …`              | `Scaffold-DbContext …`                    |

## Grundregel

**Klasse → DbSet/Konfiguration → Build → Migration erstellen → Migration lesen → Datenbank aktualisieren.**

Der Code ist die Wahrheit, die Migration übersetzt ihn, die Datenbank folgt. Die Datenbank wird nie von Hand geändert. Schritt 6 und Schritt 15 tun es trotzdem, um zu zeigen, warum.

## Teil 1: Setup (Schritte 1–3)

**Schritt 1: Pakete installieren.** Die Version unbedingt angeben. Ohne Versionsangabe holt NuGet EF Core 10, das nur auf .NET 10 läuft. Dieses Projekt zielt auf `net9.0`.

```powershell
dotnet add package Microsoft.EntityFrameworkCore.SqlServer --version 9.0.11
dotnet add package Microsoft.EntityFrameworkCore.Tools --version 9.0.11
dotnet add package Microsoft.EntityFrameworkCore.Design --version 9.0.11   # optional, kommt mit Tools
```

**Schritt 2: Models anlegen.** Ordner `Models` anlegen. In diesem Schritt kommen nur fünf Klassen dazu: `Author`, `Course`, `CourseLevel`, `CourseTag`, `Tag`. **`Category` noch nicht**, die folgt in Teil 3.

Zwei Dinge sind bewusst so gewählt:

- **`Course` hat keine Property `AuthorId`.** EF legt den Fremdschlüssel trotzdem an, als sogenannte Shadow Property.
- **`Description` ist nullable (`string?`).** In Schritt 11 wird daraus ein Pflichtfeld.

```csharp
namespace EFCoreDemo.Models
{
    public enum CourseLevel
    {
        Beginner = 1,
        Intermediate = 2,
        Advanced = 3
    }
}
```

```csharp
namespace EFCoreDemo.Models
{
    public class Author
    {
        public int Id { get; set; }
        public string Name { get; set; }
        public string? PostalCode { get; set; }
        public string? City { get; set; }
        public string? Phone { get; set; }
        public string? Mail { get; set; }
        public string? MobilePhone { get; set; }
        public ICollection<Course> Courses { get; set; }
    }
}
```

```csharp
namespace EFCoreDemo.Models
{
    using System.ComponentModel.DataAnnotations;
    using System.ComponentModel.DataAnnotations.Schema;

    public class Course
    {
        // Id oder CourseId wird per Konvention zum Primärschlüssel
        public int Id { get; set; }

        [Required]
        public string Title { get; set; }

        public string? Description { get; set; }

        public CourseLevel Level { get; set; }

        [Column(TypeName = "decimal(7,2)")]
        public decimal FullPrice { get; set; }

        // Kein AuthorId: EF legt den Fremdschlüssel als Shadow Property an
        public Author Author { get; set; }

        public ICollection<CourseTag> CourseTags { get; set; }
    }
}
```

```csharp
namespace EFCoreDemo.Models
{
    public class Tag
    {
        public int Id { get; set; }
        public string Name { get; set; }
        public ICollection<CourseTag> CourseTags { get; set; }
    }
}
```

```csharp
namespace EFCoreDemo.Models
{
    public class CourseTag
    {
        public int CourseId { get; set; }
        public Course Course { get; set; }

        public int TagId { get; set; }
        public Tag Tag { get; set; }
    }
}
```

Die Warnungen CS8618 bei `string Name` und den Navigationen dürfen hier stehen bleiben. Wichtiger ist, was `Nullable` mit der Spalte macht: `string` wird zu `NOT NULL`, `string?` zu `NULL`.

**Schritt 3: CourseContext anlegen.** Im Projektordner die Klasse `CourseContext` erstellen. Sie erbt von `DbContext`, setzt in `OnConfiguring` den Connection String und konfiguriert in `OnModelCreating` die n:m-Beziehung. Noch **ohne** `DbSet<Category>` und **ohne** Seed-Daten (`HasData`).

Als Datenbank `EFCoreDemoStart` verwenden. Das fertige Demo nebenan verwendet `EFCoreDemo`, so kommen sich die beiden nicht in die Quere.

```csharp
namespace EFCoreDemo
{
    using EFCoreDemo.Models;
    using Microsoft.EntityFrameworkCore;

    public class CourseContext : DbContext
    {
        public DbSet<Course> Courses { get; set; }
        public DbSet<Author> Authors { get; set; }
        public DbSet<Tag> Tags { get; set; }
        public DbSet<CourseTag> CourseTags { get; set; }

        protected override void OnConfiguring(DbContextOptionsBuilder optionsBuilder)
        {
            optionsBuilder.UseSqlServer("Server=.;Database=EFCoreDemoStart;Trusted_Connection=True;TrustServerCertificate=True");
        }

        protected override void OnModelCreating(ModelBuilder modelBuilder)
        {
            // n:m über explizite Join-Entity: zusammengesetzter Schlüssel und zwei 1:n-Beziehungen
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

            // Dasselbe wie [Required] am Model: Fluent API und Data Annotation im Vergleich
            modelBuilder.Entity<Course>().Property(c => c.Title).IsRequired();
        }
    }
}
```

Danach `dotnet build`. Bricht der Build ab, scheitert jedes `dotnet ef`-Kommando nur mit «Build failed.» ohne Details.

## Teil 2: Erste Migration (Schritte 4–6)

**Schritt 4: Migration erstellen.**

```powershell
dotnet ef migrations add AddInitialCreate
```

Im neuen Ordner `Migrations` liegen drei Dateien:

- `…_AddInitialCreate.cs` mit `Up()` (vorwärts) und `Down()` (rückwärts)
- `…_AddInitialCreate.Designer.cs`, das Modell zu diesem Zeitpunkt
- `CourseContextModelSnapshot.cs`, mit dem EF beim nächsten `migrations add` vergleicht

**Beobachten:** Die Spalte `Courses.AuthorId` existiert, obwohl das Model keine solche Property hat. `Description` ist `nullable: true`. Die Ids haben `SqlServer:Identity`.

**Schritt 5: Datenbank aktualisieren.**

```powershell
dotnet ef database update
```

**Schritt 6: Datenbank anschauen.** In SSMS die Datenbank `EFCoreDemoStart` öffnen: vier Tabellen und `__EFMigrationsHistory` mit genau einer Zeile.

Für Teil 3 jetzt **von Hand einen Autor und einen Kurs einfügen**:

```sql
INSERT INTO Authors (Name) VALUES ('Demo Author');
INSERT INTO Courses (Title, Description, Level, FullPrice, AuthorId)
VALUES ('Handmade Course', NULL, 1, 10, 1);
```

## Teil 3: Schema ändern bei bestehenden Daten (Schritte 7–10)

**Schritt 7: Category einführen.** Neue Klasse `Category`, dazu eine Navigation in `Course` und ein `DbSet` im Context:

```csharp
namespace EFCoreDemo.Models
{
    using System.ComponentModel.DataAnnotations.Schema;

    public class Category
    {
        // Keine Identity-Spalte: die Ids werden in der Migration explizit gesetzt
        [DatabaseGenerated(DatabaseGeneratedOption.None)]
        public int Id { get; set; }

        public string Name { get; set; }
    }
}
```

```csharp
// in Course
public Category Category { get; set; }

// in CourseContext
public DbSet<Category> Categories { get; set; }
```

```powershell
dotnet ef migrations add AddCategories
```

**Migration lesen:** Zuerst kommt `AddColumn CategoryId` mit `defaultValue: 0`, dann `CreateTable Categories`, dann `CreateIndex` und `AddForeignKey`.

**Frage:** Welchen Wert bekommt der Kurs aus Schritt 6 in der neuen Spalte, und was passiert dann beim `AddForeignKey`?

**Schritt 8: Eigenes SQL in die Migration schreiben.** In `Up()` **nach** `CreateTable("Categories")` und **vor** `CreateIndex`/`AddForeignKey` einfügen:

```csharp
migrationBuilder.Sql("INSERT INTO Categories VALUES (1, 'Web Development')");
migrationBuilder.Sql("INSERT INTO Categories VALUES (2, 'Programming Languages')");

migrationBuilder.Sql("UPDATE Courses SET CategoryId = 1");
```

Zwei Bedingungen müssen stimmen:

- **Kein `HasData` für Category.** Sonst erzeugt EF selbst ein `InsertData` für Id 1 und 2, und die eigenen Inserts scheitern am Primärschlüssel. Das fertige `EFCoreDemo` nebenan seedet Category per `HasData`, das hier also nicht übernehmen.
- **`[DatabaseGenerated(None)]` muss bleiben.** Ohne das Attribut ist `Categories.Id` eine Identity-Spalte, und `INSERT … VALUES (1, …)` scheitert.

> **Experiment:** Zuerst nur die beiden `INSERT` einfügen, das `UPDATE` weglassen und `dotnet ef database update` ausführen. Das Update scheitert an `FK_Courses_Categories_CategoryId`. In SSMS fehlen danach sowohl die Tabelle `Categories` als auch die Spalte `CategoryId`: EF führt eine Migration in einer Transaktion aus, und alles wurde zurückgerollt. Dann das `UPDATE` ergänzen und erneut aktualisieren. Ein `migrations remove` ist nicht nötig, weil die Migration nie angewendet wurde.

**Schritt 9:** `dotnet ef database update`

**Schritt 10: Datenbank anschauen.** Der Kurs aus Schritt 6 hat `CategoryId = 1`, und der Fremdschlüssel existiert. In `__EFMigrationsHistory` stehen zwei Zeilen.

## Teil 4: Constraint und Seed-Daten (Schritte 11–13)

**Schritt 11: Description als Pflichtfeld.** In `Course` über `Description` das Attribut `[Required]` setzen.

```powershell
dotnet ef migrations add DescriptionRequired
```

Die Migration enthält ein `AlterColumn` von `nullable: true` auf `nullable: false`. Der Kurs aus Schritt 6 hat aber `Description = NULL`. Prüfen, ob EF in der Migration ein `defaultValue: ""` gesetzt hat, mit dem bestehende NULL-Werte gefüllt werden. Fehlt es, vor dem `AlterColumn` ergänzen:

```csharp
migrationBuilder.Sql("UPDATE Courses SET Description = '' WHERE Description IS NULL");
```

Das ist dasselbe Muster wie in Schritt 8. Danach `dotnet ef database update`.

**Schritt 12: Seed-Daten.** Aus `MB02/Samples/EFCoreDemo/CourseContext.cs` die vier Regionen `Add Tags`, `Add Authors`, `Add Courses` und `Add CourseTags` ans Ende von `OnModelCreating` kopieren. Die Region `Categories` **nicht** übernehmen (siehe Schritt 8).

Die Kurse werden als anonyme Objekte (`new { Id = 1, AuthorId = 1, … }`) geseedet, weil `AuthorId` und `CategoryId` im Model nicht existieren. Mit einem `new Course { … }` liessen sich die beiden Shadow Properties gar nicht setzen.

```powershell
dotnet ef migrations add AddData
```

In der Migration stehen nur `InsertData`-Aufrufe. EF bringt sie selbst in die richtige Reihenfolge: zuerst Authors und Tags, dann Courses, dann CourseTags.

**Konflikt mit dem Kurs aus Schritt 6:** Der Insert von Hand hat Author 1 und Course 1 belegt, die Seed-Daten wollen genau diese Ids. Darum die Datenbank vor dem Update neu aufsetzen:

```powershell
dotnet ef database drop -f
```

**Schritt 13:** `dotnet ef database update`

Alle vier Migrationen laufen von null durch. Der Kurs von Hand ist weg, denn er stand in keiner Migration.

## Teil 5: Jenseits des Modells (Schritte 14–20)

**Schritt 14: Datenbankdiagramm.** In SSMS: Database Diagrams → New Database Diagram, alle fünf Tabellen hinzufügen. Gut sichtbar sind die n:m-Beziehung über `CourseTags` und die beiden 1:n-Beziehungen von `Courses`.

**Schritt 15: View von Hand anlegen.** In SSMS dasselbe SQL wie in Schritt 18 ausführen, aber als `CREATE VIEW`. Die View existiert jetzt in der Datenbank, aber nicht im Code.

> **Experiment:** `dotnet ef database drop -f` und `dotnet ef database update` ausführen. Die View ist weg, die Tabellen und Daten sind wieder da. Danach die View für Schritt 16 nochmals anlegen.

**Schritt 16: Database First zum Vergleich (optional).** Hier geht EF den umgekehrten Weg und erzeugt Code aus einer bestehenden Datenbank. **Nicht ins selbe Projekt scaffolden.** Das würde `Course`, `Author` usw. ein zweites Mal im selben Namespace erzeugen, dazu einen zweiten DbContext. Danach baut das Projekt nicht mehr, oder `migrations add` meldet «More than one DbContext was found». Darum ein Wegwerf-Projekt verwenden:

```powershell
dotnet new console -o $env:TEMP\ScaffoldDemo
cd $env:TEMP\ScaffoldDemo
dotnet add package Microsoft.EntityFrameworkCore.SqlServer --version 9.0.11
dotnet add package Microsoft.EntityFrameworkCore.Design --version 9.0.11
dotnet ef dbcontext scaffold "Server=.;Database=EFCoreDemoStart;Trusted_Connection=True;TrustServerCertificate=True" Microsoft.EntityFrameworkCore.SqlServer -o Models
```

**Beobachten** im Ordner `Models` und im generierten Context:

- Die View wird zu einer Entity ohne Schlüssel: `HasNoKey()` und `ToView("CoursesWithAuthorsAndCategories")`.
- `AuthorId` und `CategoryId` sind jetzt echte Properties.
- `CourseTags` hat je nach Version keine eigene Klasse mehr, sondern wird zur direkten n:m-Navigation zwischen `Course` und `Tag`.
- Der Connection String steht mit einer Warnung direkt im Code.

Danach ins Projekt zurückwechseln und das Wegwerf-Projekt löschen:

```powershell
cd <Pfad zu>\MB02\Samples\EFCoreDemo.Start
Remove-Item -Recurse -Force $env:TEMP\ScaffoldDemo
```

**Schritt 17: Leere Migration erstellen.**

```powershell
dotnet ef migrations add CoursesWithAuthorsAndCategoriesView
```

Die Migration ist leer, weil sich das Modell nicht geändert hat. Genau so soll es sein: `Up()` und `Down()` werden im nächsten Schritt von Hand gefüllt.

**Schritt 18: View in die Migration schreiben.** `CREATE OR ALTER` statt `CREATE`, weil die View aus Schritt 15 schon existiert. Mit `CREATE VIEW` scheitert das Update an «There is already an object named …».

```csharp
namespace EFCoreDemo.Migrations
{
    using Microsoft.EntityFrameworkCore.Migrations;

    /// <inheritdoc />
    public partial class CoursesWithAuthorsAndCategoriesView : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql(@"
                CREATE OR ALTER VIEW dbo.CoursesWithAuthorsAndCategories
                AS
                SELECT  Courses_Title       = c.Title,
                        Courses_Description = c.[Description],
                        Courses_Level       = c.[Level],
                        Courses_FullPrice   = c.FullPrice,
                        Authors_Name        = a.[Name],
                        Categories_Name     = cat.[Name]
                FROM    Courses AS c
                        INNER JOIN Authors AS a
                            ON a.Id = c.AuthorId
                        INNER JOIN Categories AS cat
                            ON cat.Id = c.CategoryId");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql("DROP VIEW IF EXISTS dbo.CoursesWithAuthorsAndCategories");
        }
    }
}
```

Bei `migrationBuilder.Sql` erzeugt EF kein `Down()`. Das gehört deshalb immer von Hand dazu.

**Schritt 19:** `dotnet ef database update`

**Schritt 20: Prüfen.** In SSMS die View abfragen (`SELECT * FROM dbo.CoursesWithAuthorsAndCategories`). Dann:

```powershell
dotnet ef database drop -f
dotnet ef database update
```

Diesmal ist die View wieder da, weil sie jetzt in einer Migration steht.

> **Experiment: rückwärts migrieren.** `dotnet ef database update DescriptionRequired` führt die `Down()`-Methoden der späteren Migrationen aus: View und Seed-Daten verschwinden. `dotnet ef migrations list` zeigt die übrigen Migrationen als `(Pending)`. `dotnet ef database update` bringt alles zurück.

## Stolpersteine

| Symptom                                                                              | Ursache                                                                  | Lösung                                                                                       |
| ------------------------------------------------------------------------------------ | ------------------------------------------------------------------------ | -------------------------------------------------------------------------------------------- |
| `INSERT … conflicted with the FOREIGN KEY constraint "FK_Courses_Categories_…"`      | Kurse verweisen auf eine Category, die (noch) nicht existiert            | Category vor dem Fremdschlüssel einfügen (Schritt 8), bestehende Kurse per `UPDATE` zuordnen |
| `Violation of PRIMARY KEY constraint 'PK_Categories'`                                | `HasData` für Category **und** eigene `INSERT`s                          | Eines von beiden entfernen                                                                   |
| `Cannot insert explicit value for identity column in table 'Categories'`             | `[DatabaseGenerated(None)]` fehlt                                        | Attribut ergänzen, Migration neu erzeugen                                                    |
| `The migration '…' has already been applied to the database` bei `migrations remove` | Die Migration ist schon angewendet                                       | Zuerst `database update <Vorgänger>` (oder `0`), dann `migrations remove`                    |
| `Build failed.` ohne Details                                                         | Compilerfehler im Projekt                                                | `dotnet build` zeigt die Fehler                                                              |
| `More than one DbContext was found`                                                  | Gescaffoldeter Context im selben Projekt                                 | Scaffold-Ordner löschen oder `-c CourseContext` mitgeben                                     |
| `Package … is not compatible with net9.0`                                            | `Install-Package` ohne Version holt EF Core 10                           | `--version 9.0.11` angeben                                                                   |
| `No project was found` oder Migrationen landen im falschen Projekt                   | `dotnet ef` im falschen Ordner bzw. PMC auf dem falschen Default-Projekt | In `MB02\Samples\EFCoreDemo.Start` wechseln bzw. «Default project» umstellen                 |
| `A network-related or instance-specific error …`                                     | SQL Server läuft nicht oder `Server=.` stimmt nicht                      | Dienst prüfen; bei SQL Express `Server=.\SQLEXPRESS`                                         |

## Kontrollfragen

1. Woher weiss EF beim `migrations add`, was sich seit der letzten Migration geändert hat?
2. Warum hat die Tabelle `Courses` eine Spalte `AuthorId`, obwohl `Course` keine solche Property hat?
3. Warum musste in Schritt 8 das `UPDATE` vor dem `AddForeignKey` stehen?
4. Was ist der Unterschied zwischen Seed-Daten per `HasData` und eigenen `INSERT`s per `migrationBuilder.Sql`? Wann nimmt man was?
5. Warum ist die Migration in Schritt 17 leer, und warum ist das in Ordnung?
6. Was passiert mit Änderungen, die man in SSMS von Hand macht, wenn die Datenbank neu aufgesetzt wird?
7. Wann darf man `migrations remove` verwenden, und was macht man stattdessen, wenn eine Migration schon auf einem anderen Rechner angewendet wurde?

## Aufräumen

```powershell
dotnet ef database drop -f
```

## Weiterlesen

- [EF Core: Migrations Overview](https://learn.microsoft.com/en-us/ef/core/managing-schemas/migrations/)
- [EF Core: Managing Migrations (eigenes SQL, `migrationBuilder.Sql`)](https://learn.microsoft.com/en-us/ef/core/managing-schemas/migrations/managing)
- [EF Core: Data Seeding (`HasData`, anonyme Typen für Shadow-FKs)](https://learn.microsoft.com/en-us/ef/core/modeling/data-seeding)
- [EF Core: Keyless Entity Types (Views)](https://learn.microsoft.com/en-us/ef/core/modeling/keyless-entity-types)
- [EF Core: Reverse Engineering (Scaffolding)](https://learn.microsoft.com/en-us/ef/core/managing-schemas/scaffolding/)
- [EF Core tools reference (.NET CLI)](https://learn.microsoft.com/en-us/ef/core/cli/dotnet)
