namespace SiegeThrowback.Engine;

public enum UtilityCategory
{
    Grenade,
    Smoke,
    Flashbang,
    ExplosiveGadget,
    DeployableGadget
}

public readonly record struct GadgetArchetypeInfo(
    uint TypeHash,
    string DisplayName,
    UtilityCategory Category,
    bool HasFuseTimer);

public static class GadgetClassificationCatalog
{
    private static readonly Dictionary<uint, GadgetArchetypeInfo> Archetypes = new()
    {
        // Grenades
        [0x1001] = new(0x1001, "Frag Grenade", UtilityCategory.Grenade, true),
        [0x1002] = new(0x1002, "Impact Grenade", UtilityCategory.Grenade, false),
        [0x1003] = new(0x1003, "Impact EMP", UtilityCategory.Grenade, false),

        // Smoke
        [0x2001] = new(0x2001, "Smoke Grenade", UtilityCategory.Smoke, false),
        [0x2002] = new(0x2002, "Micro-Smoke Bolt", UtilityCategory.Smoke, false),
        [0x2003] = new(0x2003, "Gas Canister", UtilityCategory.Smoke, false),

        // Flashbangs
        [0x3001] = new(0x3001, "Stun Grenade", UtilityCategory.Flashbang, true),
        [0x3002] = new(0x3002, "Candela Charge", UtilityCategory.Flashbang, true),

        // Explosive Gadgets
        [0x4001] = new(0x4001, "Nitro Cell (C4)", UtilityCategory.ExplosiveGadget, false),
        [0x4002] = new(0x4002, "Claymore", UtilityCategory.ExplosiveGadget, false),
        [0x4003] = new(0x4003, "Entry Denial (EDD)", UtilityCategory.ExplosiveGadget, false),
        [0x4004] = new(0x4004, "Breach Charge", UtilityCategory.ExplosiveGadget, false),
        [0x4005] = new(0x4005, "Exothermic Charge", UtilityCategory.ExplosiveGadget, true),
        [0x4006] = new(0x4006, "X-KAIROS Pellet", UtilityCategory.ExplosiveGadget, true),
        [0x4007] = new(0x4007, "Cluster Charge", UtilityCategory.ExplosiveGadget, true),
        [0x4008] = new(0x4008, "Razorbloom Shell", UtilityCategory.ExplosiveGadget, true),
        [0x4009] = new(0x4009, "RCE-Ratero Drone", UtilityCategory.ExplosiveGadget, true),

        // Deployable Gadgets
        [0x5001] = new(0x5001, "Recon Drone", UtilityCategory.DeployableGadget, false),
        [0x5002] = new(0x5002, "Shock Drone", UtilityCategory.DeployableGadget, false),
        [0x5003] = new(0x5003, "Black Eye Cam", UtilityCategory.DeployableGadget, false),
        [0x5004] = new(0x5004, "Evil Eye", UtilityCategory.DeployableGadget, false),
        [0x5005] = new(0x5005, "Bulletproof Cam", UtilityCategory.DeployableGadget, false),
        [0x5006] = new(0x5006, "Active Defense (ADS)", UtilityCategory.DeployableGadget, false),
        [0x5007] = new(0x5007, "Mag-NET", UtilityCategory.DeployableGadget, false),
        [0x5008] = new(0x5008, "Signal Disruptor", UtilityCategory.DeployableGadget, false),
        [0x5009] = new(0x5009, "Shock Wire", UtilityCategory.DeployableGadget, false),
        [0x500A] = new(0x500A, "Electroclaw", UtilityCategory.DeployableGadget, false),
        [0x500B] = new(0x500B, "Banshee Sonic", UtilityCategory.DeployableGadget, false),
        [0x500C] = new(0x500C, "Gu Mine", UtilityCategory.DeployableGadget, false),
        [0x500D] = new(0x500D, "Welcome Mat", UtilityCategory.DeployableGadget, false),
        [0x500E] = new(0x500E, "Surya Gate", UtilityCategory.DeployableGadget, false),
        [0x500F] = new(0x500F, "Proximity Alarm", UtilityCategory.DeployableGadget, false)
    };

    public static GadgetArchetypeInfo Resolve(uint typeHash)
    {
        if (Archetypes.TryGetValue(typeHash, out var info))
        {
            return info;
        }

        // Fallback bucket decoding using high nibble
        UtilityCategory category = (typeHash >> 12) switch
        {
            0x1 => UtilityCategory.Grenade,
            0x2 => UtilityCategory.Smoke,
            0x3 => UtilityCategory.Flashbang,
            0x4 => UtilityCategory.ExplosiveGadget,
            _ => UtilityCategory.DeployableGadget
        };

        return new GadgetArchetypeInfo(typeHash, $"Utility 0x{typeHash:X4}", category, category is UtilityCategory.Grenade or UtilityCategory.Flashbang);
    }
}