using System.ComponentModel.DataAnnotations;

namespace labASP.Models;


public class Book
{
    public int Id { get; set; }
    
    [Required(ErrorMessage = "Tytuł jest wymagany.")]
    [StringLength(200)]
    public string Title { get; set; } = "";
    
    [Required(ErrorMessage = "ISBN jest wymagany.")]
    [StringLength(20)]
    public string Isbn { get; set; } = "";
    
    [DataType(DataType.Date)]
    public DateTime? PublicationDate { get; set; }   // gravity.db: publication_date
    
    [Range(1, 10000)]
    public int NumPages { get; set; }                // gravity.db: num_pages
   
    [Range(0, 10000)]
    public decimal Price { get; set; }
    
    [Required(ErrorMessage = "Autor jest wymagany.")]
    [StringLength(150)]
    public string Author { get; set; } = "";          // tymczasowo tekst; w Lab 5 zamienimy na relację N:M (model wzorowany na bazie gravity.db)
}

public static class BookStoreMemory
{
    public static readonly List<Book> Books = new()
    {
        new() { Id = 1, Title = "Solaris",   Isbn = "978-83-08-06534-1", PublicationDate = new(1961, 1, 1), NumPages = 204, Price = 39.90m, Author = "Stanisław Lem" },
        new() { Id = 2, Title = "Cyberiada", Isbn = "978-83-08-06535-8", PublicationDate = new(1965, 1, 1), NumPages = 296, Price = 44.00m, Author = "Stanisław Lem" },
        new() { Id = 3, Title = "Lalka",     Isbn = "978-83-7327-000-8", PublicationDate = new(1890, 1, 1), NumPages = 720, Price = 29.50m, Author = "Bolesław Prus" },
    };
}