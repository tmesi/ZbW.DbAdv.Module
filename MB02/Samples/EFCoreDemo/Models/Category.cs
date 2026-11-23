namespace EFCoreDemo.Models
{
    using System.ComponentModel.DataAnnotations.Schema;

    public class Category
    {
        // Id wird per Konvention zum Primärschlüssel, die Werte vergeben wir selbst
        [DatabaseGenerated(DatabaseGeneratedOption.None)]
        public int Id { get; set; }

        public string Name { get; set; }
    }
}
