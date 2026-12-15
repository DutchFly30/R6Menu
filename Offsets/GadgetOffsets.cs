namespace SiegeThrowback.Offsets;

public static class GadgetOffsets
{
    public const string GadgetNamespace = "gadget_offsets";
    public const string CameraNamespace = "camera_offsets";

    public static IReadOnlyList<OffsetReferenceEntry> GetEntries() => new List<OffsetReferenceEntry>
    {
        // Gadget Manager & List Traversal
        new()
        {
            Name = "gadget_manager",
            LegacyValue = 0x51CB788,
            Signature = "48 8B 0D ? ? ? ? 48 85 C9 74 ? 48 8B 41 40 48 85 C0 74 ? 8B 41 48",
            Namespace = GadgetNamespace,
            ExtractionMetadata = "Legacy RVA dump",
            VerificationStatus = VerificationStatus.OutdatedHistorical,
            DocumentedGameVersion = "Legacy Throwback Archive",
            DocumentationNotes = "Root pointer to active utility/gadget pool."
        },
        new()
        {
            Name = "gadget_list",
            LegacyValue = 0x40,
            Signature = "48 8B 59 ? 8B 71 ? 48 8D 3C F3",
            Namespace = GadgetNamespace,
            ExtractionMetadata = "Legacy struct offset",
            VerificationStatus = VerificationStatus.OutdatedHistorical,
            DocumentedGameVersion = "Legacy Throwback Archive",
            DocumentationNotes = "Contiguous array of gadget entity pointers."
        },
        new()
        {
            Name = "gadget_count",
            LegacyValue = 0x48,
            Signature = "8B 71 ? 48 8D 3C F3 48 3B DF",
            Namespace = GadgetNamespace,
            ExtractionMetadata = "Legacy struct offset",
            VerificationStatus = VerificationStatus.OutdatedHistorical,
            DocumentedGameVersion = "Legacy Throwback Archive",
            DocumentationNotes = "Active gadget count (uint32)."
        },
        new()
        {
            Name = "gadget_transform_chain1",
            LegacyValue = 0x20,
            Signature = "48 8B 41 ? 48 85 C0 74 ? F3 0F 10 80",
            Namespace = GadgetNamespace,
            ExtractionMetadata = "Legacy pointer chain step 1",
            VerificationStatus = VerificationStatus.OutdatedHistorical,
            DocumentedGameVersion = "Legacy Throwback Archive",
            DocumentationNotes = "Pointer to gadget physics/transform component."
        },
        new()
        {
            Name = "gadget_world_pos",
            LegacyValue = 0x50,
            Signature = "F3 0F 10 40 ? F3 0F 10 48 ? F3 0F 10 50",
            Namespace = GadgetNamespace,
            ExtractionMetadata = "Legacy Vector3 offset",
            VerificationStatus = VerificationStatus.OutdatedHistorical,
            DocumentedGameVersion = "Legacy Throwback Archive",
            DocumentationNotes = "World-space XYZ float3 coordinates."
        },
        new()
        {
            Name = "gadget_type_hash",
            LegacyValue = 0x88,
            Signature = "8B 81 ? ? ? ? 3D ? ? ? ? 74",
            Namespace = GadgetNamespace,
            ExtractionMetadata = "Legacy archetype hash",
            VerificationStatus = VerificationStatus.OutdatedHistorical,
            DocumentedGameVersion = "Legacy Throwback Archive",
            DocumentationNotes = "32-bit gadget archetype identifier."
        },
        new()
        {
            Name = "gadget_state_flags",
            LegacyValue = 0x94,
            Signature = "0F B6 81 ? ? ? ? A8 01",
            Namespace = GadgetNamespace,
            ExtractionMetadata = "Legacy bitfield",
            VerificationStatus = VerificationStatus.OutdatedHistorical,
            DocumentedGameVersion = "Legacy Throwback Archive",
            DocumentationNotes = "Bit 0: active/armed, Bit 1: detonated/expired, Bit 2: spotted/LOS."
        },
        new()
        {
            Name = "gadget_fuse_remaining",
            LegacyValue = 0xA8,
            Signature = "F3 0F 10 81 ? ? ? ? 0F 2F C6",
            Namespace = GadgetNamespace,
            ExtractionMetadata = "Legacy float offset",
            VerificationStatus = VerificationStatus.OutdatedHistorical,
            DocumentedGameVersion = "Legacy Throwback Archive",
            DocumentationNotes = "Remaining fuse seconds for timed throwables."
        },
        new()
        {
            Name = "gadget_team_id",
            LegacyValue = 0xB4,
            Signature = "0F B6 81 ? ? ? ? 3B C2",
            Namespace = GadgetNamespace,
            ExtractionMetadata = "Legacy byte offset",
            VerificationStatus = VerificationStatus.OutdatedHistorical,
            DocumentedGameVersion = "Legacy Throwback Archive",
            DocumentationNotes = "Owner team identifier (0 = Attackers, 1 = Defenders)."
        },

        // Camera View Basis for World-to-Screen Projection
        new()
        {
            Name = "camera_engine_chain1",
            LegacyValue = 0x40,
            Signature = "48 8B 48 ? 48 85 C9 74 ? 48 8B 09",
            Namespace = CameraNamespace,
            ExtractionMetadata = "Legacy camera pointer step 1",
            VerificationStatus = VerificationStatus.OutdatedHistorical,
            DocumentedGameVersion = "Legacy Throwback Archive",
            DocumentationNotes = "Dereference from camrea_manager (0x51B8960)."
        },
        new()
        {
            Name = "camera_engine_chain2",
            LegacyValue = 0x00,
            Signature = "N/A",
            Namespace = CameraNamespace,
            ExtractionMetadata = "Legacy camera pointer step 2",
            VerificationStatus = VerificationStatus.OutdatedHistorical,
            DocumentedGameVersion = "Legacy Throwback Archive",
            DocumentationNotes = "Direct 0x00 dereference to active render camera."
        },
        new()
        {
            Name = "camera_view_right",
            LegacyValue = 0x1C0,
            Signature = "0F 28 81 ? ? ? ? 0F 29 02",
            Namespace = CameraNamespace,
            ExtractionMetadata = "Legacy Vector3 offset",
            VerificationStatus = VerificationStatus.OutdatedHistorical,
            DocumentedGameVersion = "Legacy Throwback Archive",
            DocumentationNotes = "Camera right basis vector."
        },
        new()
        {
            Name = "camera_view_up",
            LegacyValue = 0x1D0,
            Signature = "0F 28 81 ? ? ? ? 0F 29 42 ? 0F 28 81",
            Namespace = CameraNamespace,
            ExtractionMetadata = "Legacy Vector3 offset",
            VerificationStatus = VerificationStatus.OutdatedHistorical,
            DocumentedGameVersion = "Legacy Throwback Archive",
            DocumentationNotes = "Camera up basis vector."
        },
        new()
        {
            Name = "camera_view_forward",
            LegacyValue = 0x1E0,
            Signature = "0F 28 81 ? ? ? ? 0F 29 42 ? 0F 28 89",
            Namespace = CameraNamespace,
            ExtractionMetadata = "Legacy Vector3 offset",
            VerificationStatus = VerificationStatus.OutdatedHistorical,
            DocumentedGameVersion = "Legacy Throwback Archive",
            DocumentationNotes = "Camera forward basis vector."
        },
        new()
        {
            Name = "camera_view_translation",
            LegacyValue = 0x1F0,
            Signature = "0F 28 89 ? ? ? ? 0F 29 4A",
            Namespace = CameraNamespace,
            ExtractionMetadata = "Legacy Vector3 offset",
            VerificationStatus = VerificationStatus.OutdatedHistorical,
            DocumentedGameVersion = "Legacy Throwback Archive",
            DocumentationNotes = "Camera world eye position."
        },
        new()
        {
            Name = "camera_fov_x",
            LegacyValue = 0x370,
            Signature = "F3 0F 10 81 ? ? ? ? F3 0F 10 89",
            Namespace = CameraNamespace,
            ExtractionMetadata = "Legacy float offset",
            VerificationStatus = VerificationStatus.OutdatedHistorical,
            DocumentedGameVersion = "Legacy Throwback Archive",
            DocumentationNotes = "Horizontal FOV tangent/radians."
        },
        new()
        {
            Name = "camera_fov_y",
            LegacyValue = 0x384,
            Signature = "F3 0F 10 89 ? ? ? ? 0F 57 D2",
            Namespace = CameraNamespace,
            ExtractionMetadata = "Legacy float offset",
            VerificationStatus = VerificationStatus.OutdatedHistorical,
            DocumentedGameVersion = "Legacy Throwback Archive",
            DocumentationNotes = "Vertical FOV tangent/radians."
        }
    };
}