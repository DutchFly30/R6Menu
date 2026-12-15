using System.Globalization;
using SiegeThrowback.Offsets;

namespace SiegeThrowback.Engine;

public sealed class ResolvedOffsets
{
    public uint GameManager { get; set; }
    public uint FovManager { get; set; }
    public uint StatusManager { get; set; }
    public uint NetworkManager { get; set; }
    public uint RoundManager { get; set; }
    public uint GlowManager { get; set; }
    public uint SkinManager { get; set; }
    public uint CameraManager { get; set; }
    public uint GameProfile { get; set; }
    public uint SpoofManager { get; set; }
    public uint GameModeManager { get; set; }
    public uint SettingsManager { get; set; }
    public uint FovSetting { get; set; }

    // Glow struct offsets
    public uint GlowBase { get; set; }
    public uint GlowRed { get; set; }
    public uint GlowGreen { get; set; }
    public uint GlowBlue { get; set; }
    public uint GlowAlpha { get; set; }
    public uint GlowDistance { get; set; }

    // Entity chain offsets
    public uint EntityChain1 { get; set; }
    public uint EntityChain2 { get; set; }
    public uint EntityChain3 { get; set; }
    public uint EntityList { get; set; }
    public uint EntityCount { get; set; }
    public uint EntityObject { get; set; }
    public uint EntityPawn { get; set; }
    public uint SpottedChain1 { get; set; }
    public uint SpottedChain2 { get; set; }

    public int SignaturesMatchedCount { get; set; }

    // Gadget chain offsets
    public uint GadgetManager { get; set; }
    public uint GadgetList { get; set; }
    public uint GadgetCount { get; set; }
    public uint GadgetTransformChain1 { get; set; }
    public uint GadgetWorldPos { get; set; }
    public uint GadgetTypeHash { get; set; }
}

public static class AobScanner
{
    public static ResolvedOffsets ResolveAll(ProcessMemory memory, LegacyOffsetDatabase db)
    {
        var entries = db.AllEntries.ToDictionary(e => e.Name, e => e, StringComparer.OrdinalIgnoreCase);
        byte[]? moduleBytes = memory.IsAttached ? memory.ReadBytes(memory.BaseAddress, memory.ModuleSize) : null;

        int matched = 0;

        uint ResolveRva(string name)
        {
            if (!entries.TryGetValue(name, out var entry))
                return 0;

            if (moduleBytes is not null && !string.IsNullOrWhiteSpace(entry.Signature) && entry.Signature != "N/A")
            {
                uint scannedRva = FindRipRelativeRva(moduleBytes, entry.Signature);
                if (scannedRva != 0)
                {
                    ulong candidatePtr = memory.Ptr(memory.BaseAddress + scannedRva);
                    if (candidatePtr > 0x10000 && candidatePtr < 0x7FFFFFFFFFFF)
                    {
                        matched++;
                        return scannedRva;
                    }
                }
            }
            return entry.LegacyValue;
        }

        uint GetStatic(string name) =>
            entries.TryGetValue(name, out var entry) ? entry.LegacyValue : 0;

        return new ResolvedOffsets
        {
            GameManager = ResolveRva("game_manager"),
            FovManager = ResolveRva("fov_manager"),
            StatusManager = ResolveRva("status_manager"),
            NetworkManager = ResolveRva("network_manager"),
            RoundManager = ResolveRva("round_manager"),
            GlowManager = ResolveRva("glow_manager"),
            SkinManager = ResolveRva("skin_manager"),
            CameraManager = ResolveRva("camrea_manager"),
            GameProfile = ResolveRva("game_profile"),
            SpoofManager = ResolveRva("spoof_manager"),
            GameModeManager = ResolveRva("gamemode_manager"),
            SettingsManager = ResolveRva("settings_manager"),
            FovSetting = GetStatic("fov_setting"),

            GlowBase = GetStatic("glow_base"),
            GlowRed = GetStatic("glow_red"),
            GlowGreen = GetStatic("glow_green"),
            GlowBlue = GetStatic("glow_blue"),
            GlowAlpha = GetStatic("glow_alpha"),
            GlowDistance = GetStatic("glow_distance"),

            EntityChain1 = GetStatic("entity_container_chain1"),
            EntityChain2 = GetStatic("entity_container_chain2"),
            EntityChain3 = GetStatic("entity_container_chain3"),
            EntityList = GetStatic("entity_list"),
            EntityCount = GetStatic("entity_count"),
            EntityObject = GetStatic("entity_object"),
            EntityPawn = GetStatic("entity_pawn"),
            SpottedChain1 = GetStatic("spotted_chain1"),
            SpottedChain2 = GetStatic("spotted_chain2"),

            GadgetManager = ResolveRva("gadget_manager"),
            GadgetList = GetStatic("gadget_list"),
            GadgetCount = GetStatic("gadget_count"),
            GadgetTransformChain1 = GetStatic("gadget_transform_chain1"),
            GadgetWorldPos = GetStatic("gadget_world_pos"),
            GadgetTypeHash = GetStatic("gadget_type_hash"),

            SignaturesMatchedCount = matched
        };
    }

    private static uint FindRipRelativeRva(byte[] moduleBytes, string pattern)
    {
        if (!TryParsePattern(pattern, out byte[] bytes, out bool[] mask))
            return 0;

        int limit = moduleBytes.Length - bytes.Length;
        for (int i = 0; i <= limit; i++)
        {
            bool found = true;
            for (int j = 0; j < bytes.Length; j++)
            {
                if (mask[j] && moduleBytes[i + j] != bytes[j])
                {
                    found = false;
                    break;
                }
            }

            if (found)
            {
                // Standard x64 RIP-relative instruction: [3-byte opcode] [4-byte rel32]
                int dispOffset = i + 3;
                if (dispOffset + 4 <= moduleBytes.Length)
                {
                    int rel32 = BitConverter.ToInt32(moduleBytes, dispOffset);
                    long rva = (long)i + 7 + rel32;
                    if (rva > 0 && rva < moduleBytes.Length)
                        return (uint)rva;
                }
            }
        }
        return 0;
    }

    private static bool TryParsePattern(string pattern, out byte[] bytes, out bool[] mask)
    {
        string[] tokens = pattern.Split(' ', StringSplitOptions.RemoveEmptyEntries);
        bytes = new byte[tokens.Length];
        mask = new bool[tokens.Length];

        for (int i = 0; i < tokens.Length; i++)
        {
            if (tokens[i] is "?" or "??")
            {
                bytes[i] = 0;
                mask[i] = false;
            }
            else if (byte.TryParse(tokens[i], NumberStyles.HexNumber, CultureInfo.InvariantCulture, out byte b))
            {
                bytes[i] = b;
                mask[i] = true;
            }
            else
            {
                return false;
            }
        }
        return tokens.Length > 0;
    }
}