using Microsoft.EntityFrameworkCore;

namespace labASP.Models.Ef;

public class EfBookService : IBookService
{
    private readonly BookDbContext _db;
    public EfBookService(BookDbContext db) => _db = db;
    
    public async Task<PagedResult<Book>> GetPageAsync(
        int page,
        int pageSize,
        string? search = null,
        string sort = "title",
        string dir = "asc")
    {
        page = Math.Max(1, page);
        pageSize = Math.Clamp(pageSize, 1, 100);

        IQueryable<Book> q = _db.Books.AsNoTracking();

        if (!string.IsNullOrWhiteSpace(search))
        {
            q = q.Where(b => b.Title.Contains(search) || b.Isbn.Contains(search));
        }

        var total = await q.CountAsync();

        bool desc = string.Equals(dir, "desc", StringComparison.OrdinalIgnoreCase);
        IOrderedQueryable<Book> ordered = (sort.ToLowerInvariant(), desc) switch
        {
            ("price", false) => q.OrderBy(b => (double)b.Price),
            ("price", true)  => q.OrderByDescending(b => (double)b.Price),
            ("date", false)  => q.OrderBy(b => b.PublicationDate),
            ("date", true)   => q.OrderByDescending(b => b.PublicationDate),
            (_, true)        => q.OrderByDescending(b => b.Title),
            _                => q.OrderBy(b => b.Title)
        };

        var items = await ordered
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .ToListAsync();

        return new PagedResult<Book>(items, page, pageSize, total);
    }
    
    public async Task<Book?> GetByIdAsync(int id)
    {
        return await _db.Books.AsNoTracking().FirstOrDefaultAsync(b => b.Id == id);
    }
    
    public async Task<Book> AddAsync(Book book)
    {
        _db.Books.Add(book);
        await _db.SaveChangesAsync();
        return book;
    }
    
    public async Task<bool> UpdateAsync(Book book)
    {
        var existing = await _db.Books.FindAsync(book.Id);
        if (existing is null)
            return false;

        existing.Title = book.Title;
        existing.Author = book.Author;
        existing.Isbn = book.Isbn;
        existing.PublicationDate = book.PublicationDate;
        existing.NumPages = book.NumPages;
        existing.Price = book.Price;

        await _db.SaveChangesAsync();
        return true;
    }
    
    public async Task<bool> DeleteAsync(int id)
    {
        var existing = await _db.Books.FindAsync(id);
        if (existing is null)
            return false;

        _db.Books.Remove(existing);
        await _db.SaveChangesAsync();
        return true;
    }
    
    public async Task<bool> IsbnExistsAsync(string isbn, int? excludeId = null)
    {
        return await _db.Books
            .AsNoTracking()
            .AnyAsync(b => b.Isbn == isbn && (!excludeId.HasValue || b.Id != excludeId.Value));
    }

    public async Task<IReadOnlyList<Book>> GetByYearAsync(int year)
    {
        return await _db.Books
            .AsNoTracking()
            .Where(b => b.PublicationDate.HasValue && b.PublicationDate.Value.Year == year)
            .OrderBy(b => b.Title)
            .ToListAsync();
    }

    public async Task<Book?> GetByIsbnAsync(string isbn)
    {
        return await _db.Books
            .AsNoTracking()
            .FirstOrDefaultAsync(b => b.Isbn.Replace("-", "") == isbn || b.Isbn == isbn);
    }
    
}