using System.Text;
using labASP.Filters;
using labASP.Models;
using Microsoft.AspNetCore.Mvc;

namespace labASP.Controllers;

[ServiceFilter(typeof(LogActionFilter), Order = 1)][MeasureTime(Order = 2)]
public class BookController : Controller
{
    private readonly IBookService _books;
    public BookController(IBookService books)  => _books = books;  
    
    [HttpGet]
    public async Task<IActionResult> Index(
        int page = 1,
        int pageSize = 5,
        string? search = null,
        string sort = "title",
        string dir = "asc")
    {
        var result = await _books.GetPageAsync(page, pageSize, search, sort, dir);
        ViewBag.Search = search;
        ViewBag.PageSize = pageSize;
        ViewBag.Sort = sort;
        ViewBag.Dir = dir;
        return View(result);
    }
    
    // GET /Book/Details/3 → widok
    [HttpGet("Book/Details/{id:int}")]
    public async Task<IActionResult> Details(int id)
    {
        // update żeby działało z service
        var book = await _books.GetByIdAsync(id);
        if (book is null)
            return NotFound();
        ViewBag.Id = id;
        return View(book);
    }
    
    [HttpGet]
    public IActionResult Create () => View(new BookFormViewModel());
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(BookFormViewModel vm)
    {
        if (await _books.IsbnExistsAsync(vm.Isbn))
        {
            ModelState.AddModelError(nameof(vm.Isbn), "Książka o podanym numerze ISBN już istnieje.");
        }

        if (!ModelState.IsValid)
            return View(vm);

        var entity = new Book
        {
            Title = vm.Title,
            Author = vm.Author,
            Isbn = vm.Isbn,
            PublicationDate = vm.PublicationDate,
            NumPages = vm.NumPages,
            Price = vm.Price
        };

        await _books.AddAsync(entity);
        TempData["Success"] = $"Dodano książkę \"{entity.Title}\".";
        return RedirectToAction(nameof(Index));
    }
    
    // GET: /Book/Edit/1
    [HttpGet]
    public async Task<IActionResult> Edit(int id)
    {
        var book = await _books.GetByIdAsync(id);
        if (book is null)
            return NotFound();

        var vm = new BookFormViewModel
        {
            Id = book.Id,
            Title = book.Title,
            Author = book.Author,
            Isbn = book.Isbn,
            PublicationDate = book.PublicationDate,
            NumPages = book.NumPages,
            Price = book.Price
        };

        return View(vm);
    }
    
    // POST: /Book/Edit/1
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(int id, BookFormViewModel vm)
    {
        if (id != vm.Id)
            return BadRequest();

        if (await _books.IsbnExistsAsync(vm.Isbn, excludeId: id))
        {
            ModelState.AddModelError(nameof(vm.Isbn), "Inna książka posiada już ten numer ISBN.");
        }

        if (!ModelState.IsValid)
            return View(vm);

        var entity = new Book
        {
            Id = vm.Id,
            Title = vm.Title,
            Author = vm.Author,
            Isbn = vm.Isbn,
            PublicationDate = vm.PublicationDate,
            NumPages = vm.NumPages,
            Price = vm.Price
        };

        var updated = await _books.UpdateAsync(entity);
        if (!updated)
            return NotFound();

        TempData["Success"] = $"Zaktualizowano książkę \"{entity.Title}\".";
        return RedirectToAction(nameof(Index));
    }

    [HttpGet]
    public async Task<IActionResult> Delete(int id)
    {
        var book = await _books.GetByIdAsync(id);
        if (book is null)
            return NotFound();

        return View(book);
    }
    [HttpPost, ActionName("Delete")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> DeleteConfirmed(int id)
    {
        var deleted = await _books.DeleteAsync(id);
        if (!deleted)
            return NotFound();

        TempData["Success"] = "Książka została usunięta.";
        return RedirectToAction(nameof(Index));
    }
    
    // GET /Book/Hello  → zwykły tekst
    public IActionResult Hello() => Content("Witaj w BookStore!", "text/plain; charset=utf-8");

    // GET /Book/Status?code=418 → dowolny kod statusu
    public IActionResult Status(int code = 200) => StatusCode(code);

    
    
    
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
        var items = await _books.GetByYearAsync(year);
        ViewBag.FilterDescription = $"Książki z roku {year}";
        return View("Index", new PagedResult<Book>(items, 1, Math.Max(1, items.Count), items.Count));
    }

    public async Task<IActionResult> ByIsbn(string isbn)
    {
        var book = await _books.GetByIsbnAsync(isbn);
        if (book is null)
            return NotFound();

        return RedirectToAction(nameof(Details), new { id = book.Id });
    }
    
    public IActionResult Docs(string? path)
    {
        ViewBag.CapturedPath = path ?? "(brak ścieżki)";
        return View();
    }
    
    public async Task<IActionResult> Archive(int year, int month)
    {
        var items = await _books.GetByYearAsync(year);
        ViewBag.FilterDescription = $"Archiwum dla roku {year}";
        return View("Index", new PagedResult<Book>(items, 1, Math.Max(1, items.Count), items.Count));
    }


}