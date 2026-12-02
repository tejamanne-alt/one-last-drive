using System.Collections.Generic;

namespace OneLastDrive.Core
{
    public enum VehicleClass { Muscle, Race, Semi, Pickup, Armored, Cruiser, Coach, Electric, GangBike, GangRaider, BossTowRig, Compact }

    /// <summary>
    /// Body upgrades bolt onto a chassis family, so they carry over to another car of the same
    /// family and stay behind otherwise. Universal gear (spotlight, droppers, harpoon) always moves.
    /// </summary>
    public enum ChassisFamily { Light, Medium, Heavy, Gang }

    /// <summary>Handling and survival numbers for one vehicle. Speeds in m/s, masses in kg.</summary>
    public sealed class VehicleSpec
    {
        public string Id;
        public string DisplayName;
        public string Brand;
        public VehicleClass Class;
        public ChassisFamily Family;
        public string Model;            // Resources/Models/cars/<Model>
        public string PaintHex = "#8C1C13";

        public float Mass = 1500f;
        public float Width = 1.9f, Length = 4.7f, Height = 1.3f;
        public float Wheelbase = 2.8f;

        public float TopSpeed = 60f;
        public float Accel = 9f;
        public float Brake = 18f;
        public float ReverseSpeed = 12f;
        public float SteerMaxDeg = 34f;
        public float SteerRate = 3.2f;        // steer units per second
        public float HighSpeedSteer = 0.32f;  // steer fraction left at top speed
        public float Grip = 7f;               // lateral velocity decay per second
        public float DriftGrip = 1.6f;
        public float DriftYawBoost = 1.5f;
        public float OffroadDrag = 0.35f;     // extra speed loss per second on dirt (fraction)
        public float OffroadTopSpeed = 0.7f;  // fraction of top speed on dirt
        public float RoughPenalty = 0f;       // race cars bottom out: extra loss and damage on dirt
        public float BoostAccel = 9f;
        public float BoostTopSpeed = 1.22f;

        public float FuelCapacity = 100f;     // game units (one tank is "the clock" for about one level)
        public float FuelPerKm = 14f;
        public bool Electric;

        public float ArmorRating = 0.3f;      // fraction of hit damage the armour soaks when intact
        public float RamPower = 1f;
        public float CrowdResistance = 0.5f;  // 0 = crowds stop it cold, 1 = unstoppable
        public int UpgradeSlots = 4;
        public bool NarrowDetours = true;     // false for trucks: can't fit the tight detours
        public bool RoofRemovable;
        public float LeisureBondBonus = 1f;
        public bool MobileRepair;             // the RV: slow repair while driving
        public bool Silent;                   // the EV: zombies notice it later at night
        public int Rarity = 1;                // 1 common .. 3 rare (salvage odds)

        public string Strengths = "";
        public string Weaknesses = "";

        public float HalfWidth => Width * 0.5f;
        public float HalfLength => Length * 0.5f;
        public bool IsGang => Family == ChassisFamily.Gang;
    }

    public static class VehicleCatalog
    {
        private static readonly Dictionary<string, VehicleSpec> _byId = new Dictionary<string, VehicleSpec>();
        public static readonly List<VehicleSpec> PlayerVehicles = new List<VehicleSpec>();

        public const string Kite = "hoshi_kite";
        public const string Stallion = "vance_stallion_gt";
        public const string Stratos = "stratos_r9";
        public const string Titan = "halvorsen_titan18";
        public const string Ridgeback = "ridgeback_outlaw";
        public const string Bulwark = "bulwark_m7";
        public const string Coronet = "coronet_skyliner";
        public const string Wanderer = "pioneer_wanderer";
        public const string Volta = "volta_arc";
        public const string SaintsBike = "rust_saints_bike";
        public const string SaintsRaider = "rust_saints_raider";
        public const string SaintsTowRig = "rust_saints_towrig";
        public const string Kestrel = "meridian_kestrel";
        public const string Thoroughbred = "vance_thoroughbred";
        // The Dust Kings, the Panhandle's gang (page 5). Their own models aren't made yet: the Rust Saints' bike, raider
        // and war-rig stand in for their bikes, buggies and road grader (docs/MODELS_NEEDED.md).
        public const string KingsBike = "dust_kings_bike";
        public const string KingsBuggy = "dust_kings_buggy";
        public const string KingsGrader = "dust_kings_grader";
        public const string BishopPrelate = "dominion_prelate";

        static VehicleCatalog()
        {
            // A plain compact four-door, sun-faded burgundy, armoured by a previous owner: a find on the road.
            AddPlayer(new VehicleSpec
            {
                Id = Kite, DisplayName = "Hoshi Kite", Brand = "Hoshi Motors", Class = VehicleClass.Compact,
                Family = ChassisFamily.Medium, Model = Kite, PaintHex = "#93545D",
                Mass = 1380, Width = 1.76f, Length = 4.45f, Height = 1.42f, Wheelbase = 2.62f,
                TopSpeed = 52f, Accel = 8.8f, Brake = 18f, Grip = 7.6f, DriftGrip = 1.7f, SteerMaxDeg = 36f, SteerRate = 3.5f,
                OffroadDrag = 0.3f, OffroadTopSpeed = 0.72f,
                FuelCapacity = 80, FuelPerKm = 10.5f, ArmorRating = 0.42f, RamPower = 1.0f, CrowdResistance = 0.5f,
                UpgradeSlots = 5, Strengths = "Thrifty, nimble, and better armored than it looks",
                Weaknesses = "Light for ramming: brutes and big rigs shove it around",
            });
            // Cal's own car and the one every run starts in: a classic late-60s muscle coupe, sun-faded
            // cherry red with no stripes, steel window grilles on all four sides and the rest of the armour he
            // welded on himself. The roof is bare: his tent, duffel bag and two diesel cans ride in the trunk.
            AddPlayer(new VehicleSpec
            {
                Id = Stallion, DisplayName = "Vance Stallion GT", Brand = "Vance Motor Co.", Class = VehicleClass.Muscle,
                Family = ChassisFamily.Medium, Model = Stallion, PaintHex = "#8C1C13",
                Mass = 1620, Width = 1.9f, Length = 4.7f, Height = 1.3f, Wheelbase = 2.8f,
                TopSpeed = 60f, Accel = 9.5f, Brake = 19f, Grip = 7.2f, DriftGrip = 1.5f,
                FuelCapacity = 100, FuelPerKm = 13.5f, ArmorRating = 0.42f, RamPower = 1.15f, CrowdResistance = 0.55f,
                UpgradeSlots = 6, Strengths = "Balanced speed and ramming, many upgrade slots", Weaknesses = "Thirsty on fuel",
            });
            // The rare fast find: a modern mid-engine V12 supercar, bright yellow over black, with
            // scissor doors. Its model is a stand-in until the reference images arrive.
            AddPlayer(new VehicleSpec
            {
                Id = Stratos, DisplayName = "Stratos R9", Brand = "Stratos Racing", Class = VehicleClass.Race,
                Family = ChassisFamily.Light, Model = Stratos, PaintHex = "#F2B705",
                Mass = 1180, Width = 2.03f, Length = 4.78f, Height = 1.14f, Wheelbase = 2.78f,
                TopSpeed = 74f, Accel = 11.5f, Brake = 23f, Grip = 9.5f, DriftGrip = 2.0f, SteerMaxDeg = 32f,
                OffroadDrag = 0.6f, OffroadTopSpeed = 0.5f, RoughPenalty = 1f,
                FuelCapacity = 80, FuelPerKm = 12.5f, ArmorRating = 0.1f, RamPower = 0.8f, CrowdResistance = 0.15f,
                UpgradeSlots = 3, Rarity = 3, Strengths = "Top speed, best handling", Weaknesses = "Low armor, bottoms out on rough roads, crowds stop it cold",
            });
            // The storm chasers' coupe (pages 4 and 5): a late-60s pony car in bright orange with black stripes. Light,
            // quick off the line and nervous: it lets go sooner in a slide than the Stallion and turns in faster.
            AddPlayer(new VehicleSpec
            {
                Id = Kestrel, DisplayName = "Meridian Kestrel", Brand = "Meridian", Class = VehicleClass.Muscle,
                Family = ChassisFamily.Light, Model = Kestrel, PaintHex = "#E2711D",
                Mass = 1340, Width = 2.02f, Length = 4.72f, Height = 1.47f, Wheelbase = 2.74f,
                TopSpeed = 63f, Accel = 10.8f, Brake = 20f, Grip = 7.4f, DriftGrip = 1.35f, SteerRate = 3.8f,
                FuelCapacity = 70, FuelPerKm = 12f, ArmorRating = 0.25f, RamPower = 0.95f, CrowdResistance = 0.4f,
                UpgradeSlots = 4, Rarity = 2, Strengths = "Quick off the line, nimble, slides easily", Weaknesses = "Light armour",
            });
            // The last car (page 9): a late-60s fastback in bright blue with black louvres and stripes.
            AddPlayer(new VehicleSpec
            {
                Id = Thoroughbred, DisplayName = "Vance Thoroughbred", Brand = "Vance Motor Co.", Class = VehicleClass.Muscle,
                Family = ChassisFamily.Medium, Model = Thoroughbred, PaintHex = "#1F5FA8",
                Mass = 1580, Width = 1.92f, Length = 4.75f, Height = 1.3f, Wheelbase = 2.74f,
                TopSpeed = 64f, Accel = 10.2f, Brake = 20f, Grip = 7.6f, DriftGrip = 1.5f,
                FuelCapacity = 90, FuelPerKm = 13f, ArmorRating = 0.35f, RamPower = 1.1f, CrowdResistance = 0.5f,
                UpgradeSlots = 5, Rarity = 2, Strengths = "Fast, balanced, the Stallion's younger brother", Weaknesses = "Thirsty, lightly armoured",
            });
            AddPlayer(new VehicleSpec
            {
                Id = Titan, DisplayName = "Halvorsen Titan 18", Brand = "Halvorsen Freight", Class = VehicleClass.Semi,
                Family = ChassisFamily.Heavy, Model = Titan, PaintHex = "#2E5E8C",
                Mass = 9000, Width = 2.6f, Length = 8.6f, Height = 4.0f, Wheelbase = 6.17f,
                TopSpeed = 40f, Accel = 4.2f, Brake = 11f, Grip = 5.2f, DriftGrip = 2.4f, SteerMaxDeg = 28f, SteerRate = 2.2f,
                FuelCapacity = 220, FuelPerKm = 22f, ArmorRating = 0.5f, RamPower = 2.4f, CrowdResistance = 1f,
                NarrowDetours = false, UpgradeSlots = 4, Rarity = 2, Strengths = "Plows anything, huge fuel tank", Weaknesses = "Slow, wide turns, can't take narrow detours",
            });
            AddPlayer(new VehicleSpec
            {
                Id = Ridgeback, DisplayName = "Ridgeback Outlaw 4x4", Brand = "Ridgeback", Class = VehicleClass.Pickup,
                Family = ChassisFamily.Medium, Model = Ridgeback, PaintHex = "#4F6D3A",
                Mass = 2200, Width = 2.05f, Length = 5.0f, Height = 2.1f, Wheelbase = 2.92f,
                TopSpeed = 52f, Accel = 8f, Brake = 16f, Grip = 6.4f, DriftGrip = 1.8f,
                OffroadDrag = 0.08f, OffroadTopSpeed = 0.95f,
                FuelCapacity = 130, FuelPerKm = 14f, ArmorRating = 0.3f, RamPower = 1.3f, CrowdResistance = 0.65f,
                UpgradeSlots = 5, Strengths = "Off-road detours, bed storage for extra fuel", Weaknesses = "Average at everything on asphalt",
            });
            AddPlayer(new VehicleSpec
            {
                Id = Bulwark, DisplayName = "Bulwark M7", Brand = "Bulwark Defense", Class = VehicleClass.Armored,
                Family = ChassisFamily.Heavy, Model = Bulwark, PaintHex = "#5B6150",
                Mass = 7000, Width = 2.5f, Length = 6.2f, Height = 2.6f, Wheelbase = 3.8f,
                TopSpeed = 36f, Accel = 4.6f, Brake = 12f, Grip = 5.6f, DriftGrip = 2.6f, SteerMaxDeg = 30f, SteerRate = 2.4f,
                FuelCapacity = 150, FuelPerKm = 20f, ArmorRating = 0.78f, RamPower = 2.1f, CrowdResistance = 1f,
                NarrowDetours = false, UpgradeSlots = 4, Rarity = 3, Strengths = "Near-indestructible, beats brutes", Weaknesses = "Slowest vehicle, rarely runs when found",
            });
            // The leisure-drive car: a sky-blue late-1940s convertible with ivory seats, roof down for
            // the stars. Its model is a stand-in until the reference images arrive.
            AddPlayer(new VehicleSpec
            {
                Id = Coronet, DisplayName = "Coronet Skyliner", Brand = "Coronet", Class = VehicleClass.Cruiser,
                Family = ChassisFamily.Medium, Model = Coronet, PaintHex = "#8EC5E8",
                Mass = 1750, Width = 2.03f, Length = 5.3f, Height = 1.45f, Wheelbase = 3.23f,
                TopSpeed = 50f, Accel = 6.6f, Brake = 15f, Grip = 6.0f, DriftGrip = 1.7f, SteerRate = 2.8f,
                FuelCapacity = 90, FuelPerKm = 12.5f, ArmorRating = 0.1f, RamPower = 0.85f, CrowdResistance = 0.4f,
                RoofRemovable = true, LeisureBondBonus = 1.5f, UpgradeSlots = 3, Rarity = 2,
                Strengths = "Best for leisure drives, open roof for the stars, Bond bonus", Weaknesses = "Fragile in combat",
            });
            AddPlayer(new VehicleSpec
            {
                Id = Wanderer, DisplayName = "Pioneer Wanderer RV", Brand = "Pioneer Coach", Class = VehicleClass.Coach,
                Family = ChassisFamily.Heavy, Model = Wanderer, PaintHex = "#E8DCC0",
                Mass = 5200, Width = 2.4f, Length = 7.4f, Height = 3.1f, Wheelbase = 3.97f,
                TopSpeed = 34f, Accel = 3.6f, Brake = 10f, Grip = 4.6f, DriftGrip = 2.2f, SteerMaxDeg = 28f, SteerRate = 2.0f,
                FuelCapacity = 200, FuelPerKm = 24f, ArmorRating = 0.3f, RamPower = 1.6f, CrowdResistance = 0.85f,
                NarrowDetours = false, MobileRepair = true, UpgradeSlots = 4,
                Strengths = "Mobile safe stop: repair on the move", Weaknesses = "Clumsy, a giant target",
            });
            AddPlayer(new VehicleSpec
            {
                Id = Volta, DisplayName = "Volta Arc", Brand = "Volta", Class = VehicleClass.Electric,
                Family = ChassisFamily.Light, Model = Volta, PaintHex = "#DDE3E8",
                Mass = 1650, Width = 1.81f, Length = 4.26f, Height = 1.55f, Wheelbase = 2.71f,
                TopSpeed = 58f, Accel = 10.5f, Brake = 19f, Grip = 7.6f, DriftGrip = 1.6f,
                FuelCapacity = 100, FuelPerKm = 10f, Electric = true, Silent = true,
                ArmorRating = 0.2f, RamPower = 0.9f, CrowdResistance = 0.35f, UpgradeSlots = 3, Rarity = 2,
                Strengths = "Silent at night, no fuel needed", Weaknesses = "Needs charging stations that mostly don't work",
            });

            Add(new VehicleSpec
            {
                Id = SaintsBike, DisplayName = "Rust Saints chopper", Brand = "Rust Saints", Class = VehicleClass.GangBike,
                Family = ChassisFamily.Gang, Model = SaintsBike, PaintHex = "#B5651D",
                Mass = 300, Width = 0.9f, Length = 2.5f, Height = 1.3f, Wheelbase = 1.64f,
                TopSpeed = 58f, Accel = 10f, Grip = 8.5f, SteerMaxDeg = 30f, SteerRate = 4f, ArmorRating = 0f, RamPower = 0.4f,
            });
            Add(new VehicleSpec
            {
                Id = SaintsRaider, DisplayName = "Rust Saints raider", Brand = "Rust Saints", Class = VehicleClass.GangRaider,
                Family = ChassisFamily.Gang, Model = SaintsRaider, PaintHex = "#7A4A2A",
                Mass = 1650, Width = 2.0f, Length = 5.4f, Height = 1.45f, Wheelbase = 2.89f,
                TopSpeed = 56f, Accel = 8.5f, Grip = 6.8f, ArmorRating = 0.25f, RamPower = 1.2f,
            });
            Add(new VehicleSpec
            {
                Id = SaintsTowRig, DisplayName = "Rust Saints war-rig", Brand = "Rust Saints", Class = VehicleClass.BossTowRig,
                Family = ChassisFamily.Gang, Model = SaintsTowRig, PaintHex = "#9C3B1B",
                Mass = 8000, Width = 2.7f, Length = 8.5f, Height = 3.6f, Wheelbase = 5.0f,
                TopSpeed = 47f, Accel = 5.8f, Grip = 5.5f, SteerMaxDeg = 28f, SteerRate = 2.2f, ArmorRating = 0.6f, RamPower = 2.2f,
            });
            Add(new VehicleSpec
            {
                Id = KingsBike, DisplayName = "Dust Kings bike", Brand = "Dust Kings", Class = VehicleClass.GangBike,
                Family = ChassisFamily.Gang, Model = SaintsBike, PaintHex = "#C9A15A",
                Mass = 280, Width = 0.9f, Length = 2.4f, Height = 1.3f, Wheelbase = 1.6f,
                TopSpeed = 58f, Accel = 10.5f, Grip = 8.5f, SteerMaxDeg = 30f, SteerRate = 4f, ArmorRating = 0f, RamPower = 0.4f,
            });
            Add(new VehicleSpec
            {
                Id = KingsBuggy, DisplayName = "Dust Kings buggy", Brand = "Dust Kings", Class = VehicleClass.GangRaider,
                Family = ChassisFamily.Gang, Model = SaintsRaider, PaintHex = "#8A6A3A",
                Mass = 1400, Width = 2.0f, Length = 4.6f, Height = 1.6f, Wheelbase = 2.7f,
                TopSpeed = 55f, Accel = 9f, Grip = 6.6f, ArmorRating = 0.2f, RamPower = 1.1f,
            });
            // A road grader with its blade across both lanes: heavy and slow to turn, but geared up for the highway.
            Add(new VehicleSpec
            {
                Id = KingsGrader, DisplayName = "Dust Kings grader", Brand = "Dust Kings", Class = VehicleClass.BossTowRig,
                Family = ChassisFamily.Gang, Model = KingsGrader, PaintHex = "#FFFFFF",   // the owner's Meshy grader (2 Dec 2026)
                // (3.6 m wide, its blade's width: at 2.8 the car sat inside the model alongside; Unity check, 2 Dec 2026.)
                Mass = 9000, Width = 3.6f, Length = 8.5f, Height = 3.4f, Wheelbase = 6.0f,
                TopSpeed = 44f, Accel = 5.2f, Grip = 5.2f, SteerMaxDeg = 26f, SteerRate = 2f, ArmorRating = 0.7f, RamPower = 2.4f,
            });
            // Bishop's Dominion Prelate (pages 8 and 9): a heavy armoured luxury car, black, fast on a straight and down a
            // grade, slow to turn. The Bulwark's model stands in until it has its own (docs/MODELS_NEEDED.md).
            Add(new VehicleSpec
            {
                Id = BishopPrelate, DisplayName = "Dominion Prelate", Brand = "Dominion", Class = VehicleClass.BossTowRig,
                Family = ChassisFamily.Gang, Model = Bulwark, PaintHex = "#1E1F24",
                Mass = 4200, Width = 2.2f, Length = 5.9f, Height = 1.7f, Wheelbase = 3.5f,
                TopSpeed = 50f, Accel = 6.4f, Grip = 5.6f, SteerMaxDeg = 28f, SteerRate = 2.2f, ArmorRating = 0.85f, RamPower = 2.2f,
            });
        }

        private static void AddPlayer(VehicleSpec s) { Add(s); PlayerVehicles.Add(s); }
        private static void Add(VehicleSpec s) { _byId[s.Id] = s; }

        public static VehicleSpec Get(string id)
        {
            if (id != null && _byId.TryGetValue(id, out var s)) return s;
            return _byId[Stallion];
        }

        public static bool Exists(string id) => id != null && _byId.ContainsKey(id);
    }
}
