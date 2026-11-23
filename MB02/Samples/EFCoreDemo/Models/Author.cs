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

        // virtual: nötig für Lazy Loading (Proxies), ohne Proxies wirkungslos
        public virtual ICollection<Course> Courses { get; set; }
    }
}
