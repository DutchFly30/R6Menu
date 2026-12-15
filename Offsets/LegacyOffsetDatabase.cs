using System.IO;
using System.Text.Json;

namespace SiegeThrowback.Offsets;

public sealed class LegacyOffsetDatabase
{
    public IReadOnlyList<OffsetReferenceEntry> AllEntries { get; }

    public LegacyOffsetDatabase()
    {
        var combined = new List<OffsetReferenceEntry>();
        combined.AddRange(BaseOffsets.GetEntries());
        combined.AddRange(GlowOffsets.GetEntries());
        combined.AddRange(EntityOffsets.GetEntries());
        combined.AddRange(GadgetOffsets.GetEntries());
        AllEntries = combined;
    }

    public IReadOnlyList<string> GetNamespaces() =>
        AllEntries.Select(e => e.Namespace).Distinct().ToList();

    public IEnumerable<OffsetReferenceEntry> Search(string? nameFilter, string? namespaceFilter = null)
    {
        IEnumerable<OffsetReferenceEntry> query = AllEntries;

        if (!string.IsNullOrWhiteSpace(namespaceFilter) && namespaceFilter != "All")
        {
            query = query.Where(e => string.Equals(e.Namespace, namespaceFilter, StringComparison.OrdinalIgnoreCase));
        }

        if (!string.IsNullOrWhiteSpace(nameFilter))
        {
            query = query.Where(e =>
                e.Name.Contains(nameFilter, StringComparison.OrdinalIgnoreCase) ||
                e.HexValue.Contains(nameFilter, StringComparison.OrdinalIgnoreCase) ||
                e.Signature.Contains(nameFilter, StringComparison.OrdinalIgnoreCase));
        }

        return query.ToList();
    }

    public string ExportToJson()
    {
        var payload = new
        {
            Disclaimer = "Historical reference data only. Addresses are version-dependent and unverified for current live game versions.",
            TotalCount = AllEntries.Count,
            Namespaces = GetNamespaces(),
            References = AllEntries.Select(e => new
            {
                e.Name,
                HexOffset = e.HexValue,
                RawDecimal = e.LegacyValue,
                e.Signature,
                e.Namespace,
                e.ExtractionMetadata,
                VerificationStatus = e.VerificationStatus.ToString(),
                e.IsVerified,
                e.DocumentedGameVersion,
                e.DocumentationNotes
            })
        };

        return JsonSerializer.Serialize(payload, new JsonSerializerOptions { WriteIndented = true });
    }

    public void ExportToJsonFile(string filePath)
    {
        File.WriteAllText(filePath, ExportToJson());
    }
}

public sealed class LegacyOffsetReference
{
    public LegacyOffsetDatabase Database { get; } = new();

    public IReadOnlyList<OffsetReferenceEntry> Entries => Database.AllEntries;
    public IReadOnlyList<string> Namespaces => Database.GetNamespaces();
    public IEnumerable<OffsetReferenceEntry> FindByName(string query, string? ns = null) => Database.Search(query, ns);
    public string ToJson() => Database.ExportToJson();
    public void SaveJson(string path) => Database.ExportToJsonFile(path);
}