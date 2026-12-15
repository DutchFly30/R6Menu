namespace SiegeThrowback.Offsets;

public enum VerificationStatus
{
    UnverifiedLegacy,
    OutdatedHistorical,
    VerifiedOfflineDump
}

public sealed class OffsetReferenceEntry
{
    public required string Name { get; init; }
    public required uint LegacyValue { get; init; }
    public required string Signature { get; init; }
    public required string Namespace { get; init; }
    public required string ExtractionMetadata { get; init; }
    public required VerificationStatus VerificationStatus { get; init; }
    public required string DocumentedGameVersion { get; init; }
    public required string DocumentationNotes { get; init; }

    public string HexValue => $"0x{LegacyValue:X}";
    public bool IsVerified => VerificationStatus == VerificationStatus.VerifiedOfflineDump;
}
