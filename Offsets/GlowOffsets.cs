namespace SiegeThrowback.Offsets;

public static class GlowOffsets
{
    public const string CategoryNamespace = "glow_offsets";

    public static IReadOnlyList<OffsetReferenceEntry> GetEntries() => new List<OffsetReferenceEntry>
    {
        new() { Name = "glow_base", LegacyValue = 0xB8, Signature = "48 8B AA ? ? ? ? 48 3B F5", Namespace = CategoryNamespace, ExtractionMetadata = "Legacy glow offset", VerificationStatus = VerificationStatus.OutdatedHistorical, DocumentedGameVersion = "Legacy Throwback Archive", DocumentationNotes = "Historical reference offset only." },
        new() { Name = "glow_red", LegacyValue = 0x110, Signature = "F3 0F 10 9F ? ? ? ? 0F 14 D8 0F 14 D1 0F 14 DA 0F 11 9B ? ? ? ? EB", Namespace = CategoryNamespace, ExtractionMetadata = "Legacy float offset", VerificationStatus = VerificationStatus.OutdatedHistorical, DocumentedGameVersion = "Legacy Throwback Archive", DocumentationNotes = "Historical reference offset only." },
        new() { Name = "glow_green", LegacyValue = 0x114, Signature = "F3 0F 10 97 ? ? ? ? F3 0F 10 9F ? ? ? ? 0F 14 D8 0F 14 D1 0F 14 DA 0F 11 9B ? ? ? ? EB", Namespace = CategoryNamespace, ExtractionMetadata = "Legacy float offset", VerificationStatus = VerificationStatus.OutdatedHistorical, DocumentedGameVersion = "Legacy Throwback Archive", DocumentationNotes = "Historical reference offset only." },
        new() { Name = "glow_blue", LegacyValue = 0x118, Signature = "F3 0F 10 87 ? ? ? ? F3 0F 10 97 ? ? ? ? F3 0F 10 9F ? ? ? ? 0F 14 D8 0F 14 D1 0F 14 DA 0F 11 9B ? ? ? ? EB", Namespace = CategoryNamespace, ExtractionMetadata = "Legacy float offset", VerificationStatus = VerificationStatus.OutdatedHistorical, DocumentedGameVersion = "Legacy Throwback Archive", DocumentationNotes = "Historical reference offset only." },
        new() { Name = "glow_alpha", LegacyValue = 0x138, Signature = "F3 0F 10 87 ? ? ? ? F3 0F 10 97 ? ? ? ? F3 0F 10 9F ? ? ? ? 0F 14 D8 0F 14 D1 0F 14 DA 0F 11 9B ? ? ? ? F3 0F 10 8F", Namespace = CategoryNamespace, ExtractionMetadata = "Legacy float offset", VerificationStatus = VerificationStatus.OutdatedHistorical, DocumentedGameVersion = "Legacy Throwback Archive", DocumentationNotes = "Historical reference offset only." },
        new() { Name = "glow_distance", LegacyValue = 0x130, Signature = "F3 0F 10 9F ? ? ? ? 0F 14 D8 0F 14 D1 0F 14 DA 0F 11 9B ? ? ? ? F3 0F 10 8F", Namespace = CategoryNamespace, ExtractionMetadata = "Legacy float offset", VerificationStatus = VerificationStatus.OutdatedHistorical, DocumentedGameVersion = "Legacy Throwback Archive", DocumentationNotes = "Historical reference offset only." }
    };
}
