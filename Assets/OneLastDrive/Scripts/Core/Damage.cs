using System;

namespace OneLastDrive.Core
{
    /// <summary>The five parts of the car from the design doc. The car is the character's body.</summary>
    public enum CarPart { Engine, Tires, Armor, FuelTank, Lights }

    /// <summary>Where a hit landed on the car, which decides which part takes it.</summary>
    public enum HitZone { Front, Left, Right, Rear, Under, Top }

    /// <summary>
    /// Health of each part from 0 (destroyed) to 1 (perfect), plus how dented each side looks.
    /// Plain public fields so Unity's JsonUtility can save it with the run.
    /// </summary>
    [Serializable]
    public sealed class CarDamage
    {
        public float Engine = 1f;
        public float Tires = 1f;
        public float Armor = 1f;
        public float FuelTank = 1f;
        public float Lights = 1f;

        // Visual dents per side (0 clean, 1 crumpled), shown as swap-in damaged panels.
        public float DentFront, DentLeft, DentRight, DentRear;

        public static readonly CarPart[] AllParts = { CarPart.Engine, CarPart.Tires, CarPart.Armor, CarPart.FuelTank, CarPart.Lights };

        public float Get(CarPart p)
        {
            switch (p)
            {
                case CarPart.Engine: return Engine;
                case CarPart.Tires: return Tires;
                case CarPart.Armor: return Armor;
                case CarPart.FuelTank: return FuelTank;
                default: return Lights;
            }
        }

        public void Set(CarPart p, float v)
        {
            v = MathX.Clamp01(v);
            switch (p)
            {
                case CarPart.Engine: Engine = v; break;
                case CarPart.Tires: Tires = v; break;
                case CarPart.Armor: Armor = v; break;
                case CarPart.FuelTank: FuelTank = v; break;
                default: Lights = v; break;
            }
        }

        public bool Wrecked => Engine <= 0.001f;

        /// <summary>One number for the HUD: the engine matters most, it is the car's heart.</summary>
        public float Integrity => MathX.Clamp01(Engine * 0.4f + Armor * 0.2f + Tires * 0.15f + FuelTank * 0.15f + Lights * 0.1f);

        public CarPart MostDamaged(bool criticalFirst = true)
        {
            CarPart worst = CarPart.Engine;
            float worstV = float.MaxValue;
            foreach (var p in AllParts)
            {
                float v = Get(p);
                if (criticalFirst && p == CarPart.Engine) v -= 0.15f; // prefer saving the engine
                if (v < worstV) { worstV = v; worst = p; }
            }
            return worst;
        }

        public CarDamage Clone()
        {
            return (CarDamage)MemberwiseClone();
        }

        public void CopyFrom(CarDamage o)
        {
            Engine = o.Engine; Tires = o.Tires; Armor = o.Armor; FuelTank = o.FuelTank; Lights = o.Lights;
            DentFront = o.DentFront; DentLeft = o.DentLeft; DentRight = o.DentRight; DentRear = o.DentRear;
        }

        public void RepairAll()
        {
            Engine = Tires = Armor = FuelTank = Lights = 1f;
            DentFront = DentLeft = DentRight = DentRear = 0f;
        }

        public void Repair(CarPart p, float amount)
        {
            Set(p, Get(p) + amount);
            // Fixing panels hides the dents that belong to them.
            if (p == CarPart.Armor) { DentLeft *= 0.3f; DentRight *= 0.3f; DentRear *= 0.3f; }
            if (p == CarPart.Engine) DentFront *= 0.3f;
        }

        // ---- What damage does to handling ----

        public float AccelMultiplier => MathX.Lerp(0.45f, 1f, MathX.SmoothStep(0f, 0.7f, Engine));
        public float TopSpeedMultiplier => MathX.Lerp(0.6f, 1f, MathX.SmoothStep(0f, 0.6f, Engine));
        public float GripMultiplier(float minTireGrip) => MathX.Lerp(MathX.Max(0.55f, minTireGrip), 1f, MathX.SmoothStep(0f, 0.7f, Tires));
        /// <summary>A flat tyre pulls the wheel; returns a steering wobble amplitude.</summary>
        public float SteerWobble => Tires < 0.4f ? (0.4f - Tires) * 0.35f : 0f;
        /// <summary>Fuel lost per second through a holed tank.</summary>
        public float FuelLeakPerSecond => FuelTank < 0.5f ? (0.5f - FuelTank) * 1.1f : 0f;
        /// <summary>How far the headlights reach as a fraction (cracked windshield, smashed lamps).</summary>
        public float LightReach => MathX.Lerp(0.25f, 1f, Lights);
        public bool EngineSmoking => Engine < 0.4f;
        public bool EngineOnFire => Engine < 0.15f;
    }

    /// <summary>Routes a hit to parts, with armour soaking part of it first.</summary>
    public static class DamageModel
    {
        /// <summary>
        /// Applies a hit. <paramref name="amount"/> is in part-health units (0.1 = a tenth of a part).
        /// Returns the part that took the most damage, for the HUD flash.
        /// </summary>
        public static CarPart Apply(CarDamage dmg, float amount, HitZone zone, float armorRating, VehicleMods mods)
        {
            if (amount <= 0f) return CarPart.Armor;
            float zoneMul = 1f;
            if (zone == HitZone.Left || zone == HitZone.Right) zoneMul = mods.SideDamageMul;
            if (zone == HitZone.Front) zoneMul = mods.FrontDamageMul;
            amount *= zoneMul;

            float soak = MathX.Clamp((armorRating + mods.ArmorBonus) * (0.35f + 0.65f * dmg.Armor), 0f, 0.85f);
            float toArmor = amount * 0.6f;
            float rest = amount * (1f - soak);
            dmg.Armor = MathX.Clamp01(dmg.Armor - toArmor * (zone == HitZone.Under ? 0.2f : 1f));

            CarPart main = CarPart.Armor;
            switch (zone)
            {
                case HitZone.Front:
                    dmg.Engine -= rest * 0.75f; dmg.Lights -= rest * 0.35f; main = CarPart.Engine;
                    dmg.DentFront += amount * 2.2f; break;
                case HitZone.Left:
                case HitZone.Right:
                    dmg.Tires -= rest * 0.45f * mods.TireDamageMul; dmg.FuelTank -= rest * 0.35f; dmg.Engine -= rest * 0.15f; main = CarPart.Tires;
                    if (zone == HitZone.Left) dmg.DentLeft += amount * 2.2f; else dmg.DentRight += amount * 2.2f; break;
                case HitZone.Rear:
                    dmg.FuelTank -= rest * 0.7f; dmg.Tires -= rest * 0.25f * mods.TireDamageMul; dmg.Engine -= rest * 0.1f; main = CarPart.FuelTank;
                    dmg.DentRear += amount * 2.2f; break;
                case HitZone.Under:
                    dmg.Tires -= rest * 0.8f * mods.TireDamageMul; dmg.Engine -= rest * 0.45f; main = CarPart.Tires; break;
                case HitZone.Top:
                    dmg.Lights -= rest * 0.9f * mods.WindshieldDamageMul; dmg.Engine -= rest * 0.05f; main = CarPart.Lights; break;
            }
            Clamp(dmg);
            if (dmg.Tires < mods.MinTireHealth) dmg.Tires = mods.MinTireHealth;
            return main;
        }

        public static void Clamp(CarDamage d)
        {
            d.Engine = MathX.Clamp01(d.Engine); d.Tires = MathX.Clamp01(d.Tires); d.Armor = MathX.Clamp01(d.Armor);
            d.FuelTank = MathX.Clamp01(d.FuelTank); d.Lights = MathX.Clamp01(d.Lights);
            d.DentFront = MathX.Clamp01(d.DentFront); d.DentLeft = MathX.Clamp01(d.DentLeft);
            d.DentRight = MathX.Clamp01(d.DentRight); d.DentRear = MathX.Clamp01(d.DentRear);
        }

        /// <summary>Scrap needed to bring a part back to full at a safe stop.</summary>
        public static int RepairCost(CarDamage d, CarPart p)
        {
            float missing = 1f - d.Get(p);
            if (missing <= 0.005f) return 0;
            int perPart;
            switch (p)
            {
                case CarPart.Engine: perPart = 60; break;
                case CarPart.Tires: perPart = 30; break;
                case CarPart.Armor: perPart = 40; break;
                case CarPart.FuelTank: perPart = 35; break;
                default: perPart = 20; break;
            }
            return Math.Max(1, (int)Math.Ceiling(missing * perPart));
        }

        public static string PartName(CarPart p)
        {
            switch (p)
            {
                case CarPart.Engine: return "Engine";
                case CarPart.Tires: return "Tires";
                case CarPart.Armor: return "Armor";
                case CarPart.FuelTank: return "Fuel tank";
                default: return "Windshield & lights";
            }
        }
    }
}
