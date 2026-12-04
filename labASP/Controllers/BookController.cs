using System.Text;
using labASP.Filters;
using labASP.Models;
using Microsoft.AspNetCore.Mvc;

namespace labASP.Controllers;

[ServiceFilter(typeof(LogActionFilter), Order = 1)][MeasureTime(Order = 2)]
public class BookController(IBookService service) : Controller
{
    public IActionResult Index() => View(service.findAll());
    
    [HttpGet]
    public IActionResult Create () => View(new BookFormViewModel());
    [HttpPost]
    public IActionResult Create(BookFormViewModel vm)
    {
        if (!ModelState.IsValid) return View(vm);                // pokaż formularz ponownie z błędami
        
        service.Add(new Book
        {
            Title = vm.Title, Isbn = vm.Isbn, PublicationDate = vm.PublicationDate,
            NumPages = vm.NumPages, Price = vm.Price, Author = vm.Author
        });

        TempData["Success"] = $"Dodano książkę „{vm.Title}”.";   // przetrwa jedno przekierowanie
        return RedirectToAction(nameof(Index));                   // PRG: F5 nie wyśle formularza drugi raz
    }

    [HttpGet]
    public async IActionResult Delete(int id)
    {
        var book = await _books.GetByIdAsync(id);
        if (book is null)
            return NotFound();

        return View(book);
    }
    public IActionResult ConfirmDelete(BookDeleteViewModel vm)
    {
        // service.Delete(vm.Id);
        var deleted = await _books.DeleteAsync(id);
        if (!deleted)
            return NotFound();

        TempData["Success"] = "Książka została usunięta.";
        return RedirectToAction(nameof(Index));
        //return RedirectToPage(); To DO
    }
    
    // GET /Book/Hello  → zwykły tekst
    public IActionResult Hello() => Content("Witaj w BookStore!", "text/plain; charset=utf-8");

    // GET /Book/Status?code=418 → dowolny kod statusu
    public IActionResult Status(int code = 200) => StatusCode(code);

    // GET /Book/Details/3 → widok
    [HttpGet("Book/Details/{id:int}")]
    public async Task<IActionResult> Details(int id)
    {
        // update żeby działało z service
        var book = await Task.FromResult(_books.FirstOrDefault(b => b.Id == id));
    if (book is null)
        return NotFound();
        ViewBag.Id = id;
        return View(book);
    }
    
    
    // (1) query string:  /Book/Echo?name=Ala&count=3
    public IActionResult Echo([FromQuery] string name = "nieznajomy", [FromQuery] int count = 1) =>
        Content(string.Join("\n", Enumerable.Repeat($"Cześć, {name}!", Math.Clamp(count, 1, 20))));

    // (2) zmienna ścieżki:  /Book/Square/7   (segment {id} z domyślnej trasy)
    public IActionResult Square(int id) => Content($"{id}^2 = {id * id}");

    // (3) ciało żądania JSON:  POST /Book/Import
    [HttpPost]
    public IActionResult Import([FromBody] BookDto dto) =>
        Json(new { received = dto.Title, dto.Isbn, dto.Price });

    // (4) surowy obiekt Request
    public IActionResult Inspect()
    {
        var sb = new StringBuilder();
        sb.AppendLine($"Method: {Request.Method}");
        sb.AppendLine($"Path:   {Request.Path}{Request.QueryString}");
        foreach (var h in Request.Headers) sb.AppendLine($"{h.Key}: {h.Value}");
        return Content(sb.ToString(), "text/plain; charset=utf-8");
    }

    public IActionResult Sum(int a, int b)
    {
        return Content($"{a} + {b} = {a + b}", "text/plain; charset=utf-8");
    }

    public IActionResult UserAgent() =>
        Content($"User-Agent: {Request.Headers.UserAgent}", "text/plain; charset=utf-8");
    
    public IActionResult Health() => Json(new { status = "ok", time = DateTime.Now } );

    public IActionResult Boom() => throw new InvalidOperationException("wyjątek z BookController");
    
    public async Task<IActionResult> ByYear(int year)
    {
         /* filtruj listę po roku, zwróć widok Index */
         var filtered = BookStoreMemory.Books.Where(b => b.PublicationDate?.Year == year).ToList();
         return View("Index", filtered);
    }

    public async Task<IActionResult> ByIsbn(string isbn)
    {
         /* znajdź książkę, przekieruj na Details lub NotFound() */
         // tymczasowe rozw, metoda musi być w serwisie
         var book = service.findAll().FirstOrDefault(b => b.Isbn.Replace("-","") == isbn);
         if (book == null) return NotFound();
         return RedirectToAction(nameof(Details), new { id = book.Id });
    }
    
    public IActionResult Docs(string? path)
    {
        ViewBag.CapturedPath = path ?? "(brak ścieżki)";
        return View();
    }
    
    public async Task<IActionResult> Archive(int year, int month)
    {
        var filtered = await Task.FromResult(
            BookStoreMemory.Books.Where(b => b.PublicationDate?.Year == year).ToList()
        );

        ViewBag.FilterDescription = $"Archiwum dla roku {year} (miesiąc {month} pominięty w filtrze)";
        return View("Index", filtered);
    }


}