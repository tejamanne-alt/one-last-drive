using System;
using System.Collections.Generic;

namespace OneLastDrive.Core
{
    public enum PartKind { Battery, Tire, FuelLine }

    [Serializable]
    public sealed class StoredVehicle
    {
        public string VehicleId;
        public CarDamage Damage = new CarDamage();
        public float Fuel;
        public List<string> Upgrades = new List<string>();
        public string StoredAt;
    }

    /// <summary>
    /// Everything that carries from one stretch of road to the next: the car, its damage, fuel,
    /// scrap, parts, upgrades and the hidden Bond. Public fields and lists only, so Unity's
    /// JsonUtility can save it.
    /// </summary>
    [Serializable]
    public sealed class RunState
    {
        public string VehicleId = VehicleCatalog.Stallion;
        public CarDamage Damage = new CarDamage();
        public float Fuel = 70f;
        public int Scrap = 40;
        public int Batteries, SpareTires, FuelLines;
        public List<string> Upgrades = new List<string>();      // installed on the current car
        public List<string> OwnedGear = new List<string>();     // universal gear owned (travels with you)
        public List<StoredVehicle> Stored = new List<StoredVehicle>();
        public float Bond = 12f;
        public List<string> Flags = new List<string>();
        public List<string> Photos = new List<string>();
        public string RadioStation = "";
        public int LastLevel;
        public int ZombiesHit, GangsWrecked, Detours;

        public VehicleSpec Spec => VehicleCatalog.Get(VehicleId);

        public bool HasFlag(string f) => Flags.Contains(f);
        public void SetFlag(string f) { if (!Flags.Contains(f)) Flags.Add(f); }

        public int PartCount(PartKind k) => k == PartKind.Battery ? Batteries : (k == PartKind.Tire ? SpareTires : FuelLines);

        public void AddPart(PartKind k, int n)
        {
            if (k == PartKind.Battery) Batteries += n;
            else if (k == PartKind.Tire) SpareTires += n;
            else FuelLines += n;
        }

        /// <summary>Upgrade ids active on the current car: installed body upgrades plus all owned gear.</summary>
        public List<string> ActiveUpgrades()
        {
            var list = new List<string>(Upgrades);
            foreach (var g in OwnedGear) if (!list.Contains(g)) list.Add(g);
            return list;
        }

        public bool Owns(string upgradeId) => Upgrades.Contains(upgradeId) || OwnedGear.Contains(upgradeId);

        public RunState Clone()
        {
            var r = (RunState)MemberwiseClone();
            r.Damage = Damage.Clone();
            r.Upgrades = new List<string>(Upgrades);
            r.OwnedGear = new List<string>(OwnedGear);
            r.Stored = new List<StoredVehicle>(Stored);
            r.Flags = new List<string>(Flags);
            r.Photos = new List<string>(Photos);
            return r;
        }

        public static string PartName(PartKind k) => k == PartKind.Battery ? "battery" : (k == PartKind.Tire ? "spare tire" : "fuel line");
    }

    /// <summary>Spending scrap at a safe stop: repairs and upgrades.</summary>
    public static class Garage
    {
        public static int RepairAllCost(RunState run)
        {
            int c = 0;
            foreach (var p in CarDamage.AllParts) c += DamageModel.RepairCost(run.Damage, p);
            return c;
        }

        public static bool Repair(RunState run, CarPart part)
        {
            int cost = DamageModel.RepairCost(run.Damage, part);
            if (cost <= 0 || run.Scrap < cost) return false;
            run.Scrap -= cost;
            run.Damage.Repair(part, 1f);
            if (part == CarPart.Armor) { run.Damage.DentLeft = run.Damage.DentRight = run.Damage.DentRear = 0f; }
            if (part == CarPart.Engine) run.Damage.DentFront = 0f;
            return true;
        }

        public static string CanBuy(RunState run, UpgradeDef u)
        {
            if (u == null) return "Unknown upgrade";
            if (run.Owns(u.Id)) return "Installed";
            if (u.Requires != null && !run.Owns(u.Requires)) return "Needs " + UpgradeCatalog.Get(u.Requires).Name;
            if (u.Mount == UpgradeMount.Body && run.Upgrades.Count >= run.Spec.UpgradeSlots) return "No free slots";
            if (run.Scrap < u.Cost) return "Need " + u.Cost + " scrap";
            return null;
        }

        public static bool Buy(RunState run, string id)
        {
            var u = UpgradeCatalog.Get(id);
            if (CanBuy(run, u) != null) return false;
            run.Scrap -= u.Cost;
            if (u.Mount == UpgradeMount.Universal) run.OwnedGear.Add(u.Id);
            else run.Upgrades.Add(u.Id);
            return true;
        }

        /// <summary>
        /// Switches to another car. Body upgrades stay with the old chassis unless the new car is the
        /// same chassis family; universal gear always comes along. Returns the upgrades left behind.
        /// </summary>
        public static List<string> SwitchVehicle(RunState run, string newVehicleId, CarDamage newDamage, float newFuel, bool storeOld, string storedAt)
        {
            var oldSpec = run.Spec;
            var newSpec = VehicleCatalog.Get(newVehicleId);
            var kept = new List<string>();
            var left = new List<string>();
            foreach (var id in run.Upgrades)
            {
                if (oldSpec.Family == newSpec.Family && kept.Count < newSpec.UpgradeSlots) kept.Add(id);
                else left.Add(id);
            }
            if (storeOld)
            {
                run.Stored.Add(new StoredVehicle { VehicleId = run.VehicleId, Damage = run.Damage.Clone(), Fuel = 0f, Upgrades = left, StoredAt = storedAt });
            }
            run.VehicleId = newVehicleId;
            run.Damage = newDamage ?? new CarDamage();
            run.Fuel = MathX.Clamp(newFuel, 0f, newSpec.FuelCapacity);
            run.Upgrades = kept;
            return left;
        }
    }
}
