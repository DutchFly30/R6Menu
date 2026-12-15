using System.Collections.Concurrent;

namespace SiegeThrowback.Offsets;

public sealed class ResolvedOffsetTable
{
    private readonly ConcurrentDictionary<string, uint> _offsets = new(StringComparer.OrdinalIgnoreCase);

    public ResolvedOffsetTable(LegacyOffsetDatabase database)
    {
        foreach (var entry in database.AllEntries)
        {
            _offsets[entry.Name] = entry.LegacyValue;
        }
    }

    public uint Get(string name, uint fallback = 0) =>
        _offsets.TryGetValue(name, out uint value) ? value : fallback;

    public void Override(string name, uint value) =>
        _offsets[name] = value;

    // Base Managers
    public uint GameManager => Get("game_manager", 0x51CB748);
    public uint CameraManager => Get("camrea_manager", 0x51B8960);
    public uint GadgetManager => Get("gadget_manager", 0x51CB788);
    public uint RoundManager => Get("round_manager", 0x51B8820);
    public uint GameProfile => Get("game_profile", 0x51B87B0);

    // Entity List & Pawn Chain (uit EntityOffsets.cs)
    public uint EntityList => Get("entity_list", 0x1C8);
    public uint EntityCount => Get("entity_count", 0x1D0);
    public uint EntityObject => Get("entity_object", 0x08);
    public uint EntityPawn => Get("entity_pawn", 0x28);
    public uint SpottedChain1 => Get("spotted_chain1", 0x18);
    public uint SpottedChain2 => Get("spotted_chain2", 0xD8);

    // Pawn & Replication Struct (v: 13632147)
    public uint EntityHealthChain1 => Get("entity_health_chain1", 0x28);
    public uint EntityHealthChain2 => Get("entity_health_chain2", 0xD8);
    public uint EntityHealthChain3 => Get("entity_health_chain3", 0x08);
    public uint EntityHealthValue => Get("entity_health_value", 0x148);

    public uint EntityInfoPtr => Get("entity_info", 0xA8);
    public uint EntityTeamId => Get("entity_team_id", 0x19E);
    public uint EntityPlayerNamePtr => Get("entity_player_name", 0x1C8);

    public uint EntitySkeletonChain => Get("entity_skeleton_chain", 0x20);
    public uint EntityFeetPos => Get("entity_feet_pos", 0x700);
    public uint EntityHeadPos => Get("entity_head_pos", 0x6A0);
    public uint EntityNeckPos => Get("entity_neck_pos", 0x6B0);
    public uint EntityChestPos => Get("entity_chest_pos", 0x6C0);
    public uint EntityPelvisPos => Get("entity_pelvis_pos", 0x6D0);

    // Gadget Struct
    public uint GadgetList => Get("gadget_list", 0x40);
    public uint GadgetCount => Get("gadget_count", 0x48);
    public uint GadgetTransformChain1 => Get("gadget_transform_chain1", 0x20);
    public uint GadgetWorldPos => Get("gadget_world_pos", 0x50);
    public uint GadgetTypeHash => Get("gadget_type_hash", 0x88);
    public uint GadgetStateFlags => Get("gadget_state_flags", 0x94);
    public uint GadgetFuseRemaining => Get("gadget_fuse_remaining", 0xA8);
    public uint GadgetTeamId => Get("gadget_team_id", 0xB4);

    // Camera Struct
    public uint CameraEngineChain1 => Get("camera_engine_chain1", 0x40);
    public uint CameraEngineChain2 => Get("camera_engine_chain2", 0x00);
    public uint CameraViewRight => Get("camera_view_right", 0x1C0);
    public uint CameraViewUp => Get("camera_view_up", 0x1D0);
    public uint CameraViewForward => Get("camera_view_forward", 0x1E0);
    public uint CameraViewTranslation => Get("camera_view_translation", 0x1F0);
    public uint CameraFovX => Get("camera_fov_x", 0x370);
    public uint CameraFovY => Get("camera_fov_y", 0x384);
}