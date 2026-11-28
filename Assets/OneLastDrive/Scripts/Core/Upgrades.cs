using System.Collections.Generic;

namespace OneLastDrive.Core
{
    public enum UpgradeTree { Ram, Armor, Engine, Gear }

    /// <summary>Body upgrades belong to the chassis; universal gear moves to any car you switch to.</summary>
    public enum UpgradeMount { Body, Universal }

    public enum GearKind { None, OilSlick, Caltrops, SmokeScreen, Harpoon }

    /// <summary>All the numbers that upgrades change, summed over what is installed.</summary>
    public struct VehicleMods
    {
        public float AccelMul, TopSpeedMul, FuelUseMul, BoostMul, RushGainMul;
        public float RamDealtMul, RamTakenMul, FrontDamageMul, SideDamageMul, TireDamageMul, WindshieldDamageMul;
        public float ArmorBonus, MinTireHealth, CrowdResistBonus, GumMul, BruteBreakMul, ZombieKillSpeedMul;
        public float HeadlightRangeMul, HeadlightConeMul;
        public bool CageWindows;

        public static VehicleMods Default => new VehicleMods
        {
            AccelMul = 1, TopSpeedMul = 1, FuelUseMul = 1, BoostMul = 1, RushGainMul = 1,
            RamDealtMul = 1, RamTakenMul = 1, FrontDamageMul = 1, SideDamageMul = 1, TireDamageMul = 1, WindshieldDamageMul = 1,
            ArmorBonus = 0, MinTireHealth = 0, CrowdResistBonus = 0, GumMul = 1, BruteBreakMul = 1, ZombieKillSpeedMul = 1,
            HeadlightRangeMul = 1, HeadlightConeMul = 1,
        };
    }

    public sealed class UpgradeDef
    {
        public string Id;
        public string Name;
        public UpgradeTree Tree;
        public UpgradeMount Mount;
        public int Cost;
        public string Description;
        public string Model;       // Resources/Models/upgrades/<Model>, null for invisible upgrades
        public string AttachNode;  // Attach.* node on the car
        public GearKind Gear;      // for gear upgrades
        public int GearCharges;
        public string Requires;    // id of an earlier upgrade in the same tree
        public System.Action<VehicleMods[]> Apply; // mods[0] is modified in place

        public void ApplyTo(ref VehicleMods m)
        {
            var box = new[] { m };
            Apply?.Invoke(box);
            m = box[0];
        }
    }

    public static class UpgradeCatalog
    {
        public static readonly List<UpgradeDef> All = new List<UpgradeDef>();
        private static readonly Dictionary<string, UpgradeDef> _byId = new Dictionary<string, UpgradeDef>();

        static UpgradeCatalog()
        {
            // Ram tree
            Add(new UpgradeDef { Id = "reinforced_grille", Name = "Reinforced grille", Tree = UpgradeTree.Ram, Mount = UpgradeMount.Body, Cost = 35,
                Model = "reinforced_grille", AttachNode = "Attach.Grille",
                Description = "Front hits hurt the engine less. Crowds gum up the grille half as much.",
                Apply = m => { m[0].FrontDamageMul *= 0.7f; m[0].GumMul *= 0.5f; } });
            Add(new UpgradeDef { Id = "spiked_bumper", Name = "Spiked bumper", Tree = UpgradeTree.Ram, Mount = UpgradeMount.Body, Cost = 55, Requires = "reinforced_grille",
                Model = "spiked_bumper", AttachNode = "Attach.Ram",
                Description = "Rams deal 40% more damage. Zombies go down at lower speed.",
                Apply = m => { m[0].RamDealtMul *= 1.4f; m[0].ZombieKillSpeedMul *= 0.7f; m[0].RushGainMul *= 1.1f; } });
            Add(new UpgradeDef { Id = "plow_blade", Name = "Plow blade", Tree = UpgradeTree.Ram, Mount = UpgradeMount.Body, Cost = 90, Requires = "spiked_bumper",
                Model = "plow_blade", AttachNode = "Attach.Ram",
                Description = "Crowds barely slow you. Barricades break at lower speed and every ram hits a brute harder. A little heavier.",
                Apply = m => { m[0].CrowdResistBonus += 0.35f; m[0].BruteBreakMul *= 0.7f; m[0].TopSpeedMul *= 0.97f; m[0].FrontDamageMul *= 0.85f; m[0].GumMul *= 0.4f; } });

            // Armor tree
            Add(new UpgradeDef { Id = "armor_plates", Name = "Side plating", Tree = UpgradeTree.Armor, Mount = UpgradeMount.Body, Cost = 45,
                Model = "armor_plate_l", AttachNode = "Attach.ArmorL",
                Description = "Bolted steel on both doors. Side-swipes and gang rams hurt far less.",
                Apply = m => { m[0].SideDamageMul *= 0.6f; m[0].ArmorBonus += 0.12f; m[0].RamTakenMul *= 0.85f; } });
            Add(new UpgradeDef { Id = "cage_windows", Name = "Cage windows", Tree = UpgradeTree.Armor, Mount = UpgradeMount.Body, Cost = 40,
                Model = "cage_windows", AttachNode = "Attach.Cabin",
                Description = "Runners can't claw through the glass. Protects June.",
                Apply = m => { m[0].CageWindows = true; m[0].WindshieldDamageMul *= 0.25f; } });
            Add(new UpgradeDef { Id = "run_flat_tires", Name = "Run-flat tires", Tree = UpgradeTree.Armor, Mount = UpgradeMount.Body, Cost = 50,
                Description = "Tires take half damage and never drop below 40%.",
                Apply = m => { m[0].TireDamageMul *= 0.5f; m[0].MinTireHealth = 0.4f; } });

            // Engine tree
            Add(new UpgradeDef { Id = "turbo", Name = "Turbo", Tree = UpgradeTree.Engine, Mount = UpgradeMount.Body, Cost = 60,
                Model = "turbo_scoop", AttachNode = "Attach.Hood",
                Description = "20% more acceleration, a little more top speed.",
                Apply = m => { m[0].AccelMul *= 1.2f; m[0].TopSpeedMul *= 1.04f; } });
            Add(new UpgradeDef { Id = "nitrous", Name = "Nitrous", Tree = UpgradeTree.Engine, Mount = UpgradeMount.Body, Cost = 70, Requires = "turbo",
                Model = "nitrous_tanks", AttachNode = "Attach.Rear",
                Description = "Boost hits 40% harder and Rush fills faster.",
                Apply = m => { m[0].BoostMul *= 1.4f; m[0].RushGainMul *= 1.2f; } });
            Add(new UpgradeDef { Id = "fuel_efficiency", Name = "Lean tune", Tree = UpgradeTree.Engine, Mount = UpgradeMount.Body, Cost = 40,
                Description = "Burns 25% less fuel.",
                Apply = m => { m[0].FuelUseMul *= 0.75f; } });

            // Gear tree (universal)
            Add(new UpgradeDef { Id = "roof_spotlight", Name = "Roof spotlight", Tree = UpgradeTree.Gear, Mount = UpgradeMount.Universal, Cost = 30,
                Model = "roof_spotlight", AttachNode = "Attach.Roof",
                Description = "Throws light further at night. Zombies in the beam slow down.",
                Apply = m => { m[0].HeadlightRangeMul *= 1.8f; m[0].HeadlightConeMul *= 1.4f; } });
            Add(new UpgradeDef { Id = "oil_dropper", Name = "Oil slick dropper", Tree = UpgradeTree.Gear, Mount = UpgradeMount.Universal, Cost = 35,
                Model = "oil_dropper", AttachNode = "Attach.Rear", Gear = GearKind.OilSlick, GearCharges = 3,
                Description = "Drop a slick behind you. Pursuers spin out.", Apply = m => { } });
            Add(new UpgradeDef { Id = "caltrop_dropper", Name = "Caltrop dropper", Tree = UpgradeTree.Gear, Mount = UpgradeMount.Universal, Cost = 35,
                Model = "caltrop_dropper", AttachNode = "Attach.Rear", Gear = GearKind.Caltrops, GearCharges = 3,
                Description = "Scatter spikes. Pursuers' tires blow and they fall back.", Apply = m => { } });
            Add(new UpgradeDef { Id = "smoke_screen", Name = "Smoke screen", Tree = UpgradeTree.Gear, Mount = UpgradeMount.Universal, Cost = 30,
                Model = "smoke_canister", AttachNode = "Attach.Rear", Gear = GearKind.SmokeScreen, GearCharges = 2,
                Description = "Blind everything behind you for a few seconds.", Apply = m => { } });
            Add(new UpgradeDef { Id = "harpoon", Name = "Harpoon tether", Tree = UpgradeTree.Gear, Mount = UpgradeMount.Universal, Cost = 65,
                Model = "harpoon_launcher", AttachNode = "Attach.Roof", Gear = GearKind.Harpoon, GearCharges = 99,
                Description = "Hook a gang bike beside you and yank it off the road. Rips armor off cars.", Apply = m => { } });
        }

        private static void Add(UpgradeDef d) { All.Add(d); _byId[d.Id] = d; }

        public static UpgradeDef Get(string id) => id != null && _byId.TryGetValue(id, out var d) ? d : null;

        public static VehicleMods Compute(IEnumerable<string> installed)
        {
            var m = VehicleMods.Default;
            if (installed == null) return m;
            foreach (var id in installed)
            {
                var d = Get(id);
                if (d != null) d.ApplyTo(ref m);
            }
            return m;
        }
    }
}
