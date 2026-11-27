namespace OneLastDrive.Core
{
    public enum SalvageCondition { Ready, NeedsPart, NeedsFuel, Dead }

    /// <summary>
    /// An abandoned vehicle by the road. Walk up, pop the hood, and the Salvage Check reveals whether
    /// it runs. Each find is a gamble: ready, needs a part you might carry, needs fuel, or a wreck
    /// that is only good for scrap.
    /// </summary>
    public sealed class SalvageFind
    {
        public string Id;
        public string VehicleId;
        public SalvageCondition Condition;
        public PartKind NeededPart;
        public float FuelInside;      // what is left in its tank
        public float FuelNeeded;      // to start it when NeedsFuel
        public CarDamage Damage = new CarDamage();
        public bool Checked;          // hood popped
        public bool Taken, Stripped;
        public int ScrapValue;

        public VehicleSpec Spec => VehicleCatalog.Get(VehicleId);

        public SalvageFind Clone()
        {
            var c = (SalvageFind)MemberwiseClone();
            c.Damage = Damage.Clone();
            return c;
        }

        /// <summary>Rolls the condition. Rare vehicles are more often wrecks; a forced roll is used for story finds.</summary>
        public static SalvageFind Roll(string id, string vehicleId, Rng rng, SalvageCondition? forced, PartKind neededPart)
        {
            var spec = VehicleCatalog.Get(vehicleId);
            var f = new SalvageFind { Id = id, VehicleId = vehicleId };
            if (forced.HasValue) f.Condition = forced.Value;
            else
            {
                // Odds by rarity: common finds run more often, top-tier ones rarely.
                float ready = spec.Rarity >= 3 ? 0.12f : (spec.Rarity == 2 ? 0.22f : 0.3f);
                float part = 0.3f, fuel = 0.25f;
                float r = rng.Value();
                if (r < ready) f.Condition = SalvageCondition.Ready;
                else if (r < ready + part) f.Condition = SalvageCondition.NeedsPart;
                else if (r < ready + part + fuel) f.Condition = SalvageCondition.NeedsFuel;
                else f.Condition = SalvageCondition.Dead;
            }
            f.NeededPart = forced.HasValue ? neededPart : (PartKind)rng.Range(0, 3);
            f.FuelInside = f.Condition == SalvageCondition.NeedsFuel ? 0f : rng.Range(0.15f, 0.45f) * spec.FuelCapacity;
            f.FuelNeeded = 15f;
            // Abandoned cars are a bit battered.
            f.Damage.Engine = rng.Range(0.7f, 0.95f);
            f.Damage.Tires = rng.Range(0.6f, 0.95f);
            f.Damage.Armor = rng.Range(0.6f, 0.9f);
            f.Damage.FuelTank = rng.Range(0.75f, 1f);
            f.Damage.Lights = rng.Range(0.5f, 0.95f);
            f.ScrapValue = 20 + spec.Rarity * 10 + (f.Condition == SalvageCondition.Dead ? 15 : 0);
            return f;
        }

        public string Verdict()
        {
            switch (Condition)
            {
                case SalvageCondition.Ready: return "Ready to roll";
                case SalvageCondition.NeedsPart: return "Needs a " + RunState.PartName(NeededPart);
                case SalvageCondition.NeedsFuel: return "Tank's bone dry";
                default: return "Dead. Engine's seized";
            }
        }

        /// <summary>Why this car can't be taken right now, or null if it can.</summary>
        public string CanTake(RunState run)
        {
            if (Taken || Stripped) return "Gone";
            if (!Checked) return "Pop the hood first";
            switch (Condition)
            {
                case SalvageCondition.Dead: return "It won't start";
                case SalvageCondition.NeedsPart: return run.PartCount(NeededPart) > 0 ? null : "No " + RunState.PartName(NeededPart) + " on hand";
                case SalvageCondition.NeedsFuel: return run.Fuel >= FuelNeeded ? null : "Not enough fuel to siphon";
                default: return null;
            }
        }

        /// <summary>
        /// Takes the car. Fuel from the old tank is siphoned across, a needed part is used up, and
        /// body upgrades that don't fit the new chassis stay on the old car.
        /// </summary>
        public bool Take(RunState run, bool storeOld, string where)
        {
            if (CanTake(run) != null) return false;
            if (Condition == SalvageCondition.NeedsPart) run.AddPart(NeededPart, -1);
            float carried = run.Fuel;
            Garage.SwitchVehicle(run, VehicleId, Damage.Clone(), FuelInside + carried, storeOld, where);
            Taken = true;
            return true;
        }

        public int Strip(RunState run)
        {
            if (Taken || Stripped) return 0;
            Stripped = true;
            run.Scrap += ScrapValue;
            if (Condition != SalvageCondition.NeedsFuel) run.Fuel = MathX.Min(run.Spec.FuelCapacity, run.Fuel + FuelInside);
            return ScrapValue;
        }
    }
}
