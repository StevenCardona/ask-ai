namespace AskAI.Infrastructure.Documents;

/// <summary>Stores the original PDFs on disk as "{uploadsDirectory}/{documentId}.pdf".</summary>
public sealed class DocumentFileStorage(string uploadsDirectory)
{
    public string GetFilePath(Guid documentId)
    {
        return Path.Combine(uploadsDirectory, $"{documentId}.pdf");
    }

    public async Task SaveAsync(Guid documentId, Stream content, CancellationToken cancellationToken)
    {
        Directory.CreateDirectory(uploadsDirectory);

        await using var fileStream = new FileStream(GetFilePath(documentId), FileMode.CreateNew, FileAccess.Write);
        await content.CopyToAsync(fileStream, cancellationToken);
    }

    /// <summary>Deletes the file. A missing file is not an error, so a failed delete can be repeated.</summary>
    public void Delete(Guid documentId)
    {
        File.Delete(GetFilePath(documentId));
    }

    /// <summary>Ids of every stored PDF, read from the file names.</summary>
    public IReadOnlyList<Guid> GetStoredDocumentIds()
    {
        if (!Directory.Exists(uploadsDirectory))
        {
            return [];
        }

        var storedDocumentIds = new List<Guid>();
        foreach (var filePath in Directory.EnumerateFiles(uploadsDirectory, "*.pdf"))
        {
            if (Guid.TryParse(Path.GetFileNameWithoutExtension(filePath), out var documentId))
            {
                storedDocumentIds.Add(documentId);
            }
        }

        return storedDocumentIds;
    }
}
