namespace SiegeThrowback.Offsets;

public static class EntityOffsets
{
    public const string EntityNamespace = "entity";
    public const string EntitySpottedNamespace = "entity_spotted";

    public static IReadOnlyList<OffsetReferenceEntry> GetEntries() => new List<OffsetReferenceEntry>
    {
        new() { Name = "entity_container_chain1", LegacyValue = 0x68, Signature = "4C 8B 49 ? 4D 85 C9 74 2F 65 48 8B", Namespace = EntityNamespace, ExtractionMetadata = "Legacy pointer chain step 1", VerificationStatus = VerificationStatus.OutdatedHistorical, DocumentedGameVersion = "Legacy Throwback Archive", DocumentationNotes = "Historical reference offset only." },
        new() { Name = "entity_container_chain2", LegacyValue = 0x00, Signature = "N/A", Namespace = EntityNamespace, ExtractionMetadata = "Legacy pointer chain step 2", VerificationStatus = VerificationStatus.OutdatedHistorical, DocumentedGameVersion = "Legacy Throwback Archive", DocumentationNotes = "Direct 0x00 dereference." },
        new() { Name = "entity_container_chain3", LegacyValue = 0x28, Signature = "48 83 78 ? 00 0F 84 ? ? ? ? 4C 8B 47 ? 33", Namespace = EntityNamespace, ExtractionMetadata = "Legacy pointer chain step 3", VerificationStatus = VerificationStatus.OutdatedHistorical, DocumentedGameVersion = "Legacy Throwback Archive", DocumentationNotes = "Historical reference offset only." },
        new() { Name = "entity_list", LegacyValue = 0x1C8, Signature = "48 8B 9E ? ? ? ? C1 E0 ? 8B E8 48 03 C3 48 83 C5 ? 48 C1 ED ? 48 3B D8 49 0F 47 EE 48 85 ED 74 ? 48 8B 0B 45 33 C0", Namespace = EntityNamespace, ExtractionMetadata = "Legacy entity list offset", VerificationStatus = VerificationStatus.OutdatedHistorical, DocumentedGameVersion = "Legacy Throwback Archive", DocumentationNotes = "Historical reference offset only." },
        new() { Name = "entity_count", LegacyValue = 0x1D0, Signature = "8B 86 ? ? ? ? 49 8B FE 48 8B 9E ? ? ? ? C1 E0 ? 8B E8 48 03 C3 48 83 C5 ? 48 C1 ED ? 48 3B D8 49 0F 47 EE 48 85 ED 74 ? 48 8B 0B 45 33 C0", Namespace = EntityNamespace, ExtractionMetadata = "Legacy entity count offset", VerificationStatus = VerificationStatus.OutdatedHistorical, DocumentedGameVersion = "Legacy Throwback Archive", DocumentationNotes = "Historical reference offset only." },
        new() { Name = "entity_object", LegacyValue = 0x08, Signature = "48 8D 5B ? 48 3B FD 75 ? 48 8B 8E", Namespace = EntityNamespace, ExtractionMetadata = "Legacy entity object offset", VerificationStatus = VerificationStatus.OutdatedHistorical, DocumentedGameVersion = "Legacy Throwback Archive", DocumentationNotes = "Historical reference offset only." },
        new() { Name = "entity_pawn", LegacyValue = 0x28, Signature = "48 89 5F ? FF 90 ? ? ? ? 48", Namespace = EntityNamespace, ExtractionMetadata = "Legacy entity pawn offset", VerificationStatus = VerificationStatus.OutdatedHistorical, DocumentedGameVersion = "Legacy Throwback Archive", DocumentationNotes = "Historical reference offset only." },
        new() { Name = "spotted_chain1", LegacyValue = 0x18, Signature = "48 89 5F ? 85 F6 75 ? 48 8B 95", Namespace = EntitySpottedNamespace, ExtractionMetadata = "Legacy spotted chain 1", VerificationStatus = VerificationStatus.UnverifiedLegacy, DocumentedGameVersion = "Legacy Throwback Archive", DocumentationNotes = "Original comment: These might be broken." },
        new() { Name = "spotted_chain2", LegacyValue = 0xD8, Signature = "48 8B 87 ? ? ? ? 48 8D 04 C8 48 83 C4 ? 5F C3 CC CC 48 89 5C 24 ? 48 89 74 24", Namespace = EntitySpottedNamespace, ExtractionMetadata = "Legacy spotted chain 2", VerificationStatus = VerificationStatus.UnverifiedLegacy, DocumentedGameVersion = "Legacy Throwback Archive", DocumentationNotes = "Original comment: These might be broken." }
    };
}
