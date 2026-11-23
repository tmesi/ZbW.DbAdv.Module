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

        [Required]
        public string Description { get; set; }

        public CourseLevel Level { get; set; }

        [Column(TypeName = "decimal(7,2)")]
        public decimal FullPrice { get; set; }

        // Kein AuthorId und kein CategoryId: EF legt die Fremdschlüssel als Shadow Properties an.
        // virtual: nötig für Lazy Loading (Proxies), ohne Proxies wirkungslos
        public virtual Author Author { get; set; }

        public virtual Category Category { get; set; }

        public virtual ICollection<CourseTag> CourseTags { get; set; }
    }
}
