using System.Collections.Concurrent;

public interface IDocumentRepository
{
    Task<Document?> GetByIdAsync(int id);
    Task DeleteAsync(int id);
}

// Sample data. Chapter 10 shows how to read this from a database.
public class DocumentRepository : IDocumentRepository
{
    private static readonly ConcurrentDictionary<int, Document> Documents = new()
    {
        [1] = new Document { Id = 1, Title = "Alice's plan", Content = "Draft", OwnerId = "alice" },
        [2] = new Document { Id = 2, Title = "Bob's notes", Content = "Draft", OwnerId = "bob" }
    };

    public Task<Document?> GetByIdAsync(int id)
    {
        return Task.FromResult(Documents.GetValueOrDefault(id));
    }

    public Task DeleteAsync(int id)
    {
        Documents.TryRemove(id, out _);
        return Task.CompletedTask;
    }
}
