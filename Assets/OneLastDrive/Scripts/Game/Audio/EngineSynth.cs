using System;

namespace OneLastDrive.Game.Audio
{
    /// <summary>How an engine is joined to the wheels.</summary>
    public enum Gearbox
    {
        Manual,      // a clutch: the revs fall through each upshift with the throttle lifted, and a blip on the way down
        Sequential,  // a robotised single clutch: the ignition cuts, the revs snap to the next gear and the exhaust cracks
        Automatic,   // a torque converter: it slips off the line and the revs slur from gear to gear
        Fluid,       // a fluid drive with no shifts at all, only slip (Buick's Dynaflow)
        Direct,      // an electric motor on one reduction gear
    }

    /// <summary>
    /// One real engine and the drivetrain behind it, one for each car (owner, 3 Dec 2026: "make sure the each car engine
    /// and vroom sound are 100% match in real time relevant cars"). Each car gets its real engine's firing angles and
    /// exhaust banks, idle and redline, gear ratios, shift style and starter. The sound knobs (pipe, muffler, lope...)
    /// are set to suit that engine.
    /// </summary>
    public sealed class EngineProfile
    {
        public EngineVoice Voice;
        public string Name;                    // the real engine and gearbox it stands for

        // The engine.
        public float[] Fire;                   // crank angle of each firing in one 720° cycle, in firing order
        public byte[] Bank;                    // the exhaust each firing leaves by: 0 left (driver's side), 1 right
        public float IdleRpm = 800f, RedlineRpm = 6000f;
        public bool Governor;                  // a diesel's governor flattens the top instead of a hard cut
        public float RevUp = 6000f, RevDown = 3000f;            // free revs, rpm per second
        public float CrankRpm = 200f, CrankTime = 0.8f, CatchRpm = 1400f, StarterHz = 700f;

        // The drivetrain.
        public Gearbox Box = Gearbox.Manual;
        public float[] Ratios = { 1f };        // gearbox ratios, first to top (the final drive is folded into TopRpm)
        public float TopRpm;                   // rpm at the car's plain top speed in top gear: boost runs on to the redline
        public float ShiftTime = 0.35f;
        public float ShiftLow = 2500f, ShiftHigh = 5500f;      // upshift rpm when cruising and flat out
        public float Launch = 2500f;           // clutch slip off the line flat out; for a converter, its stall speed

        // The sound.
        public float Pulse = 20f;              // crank degrees an exhaust pulse takes to rise: sharper is brighter
        public float PipeHz = 80f, PipeFb = 0.55f, Detune = 0.06f, Spread = 0.3f;   // exhaust pipes; Spread: true duals
        public float MuffleHz = 800f, OpenHz = 3500f;           // the muffler at idle, and open at full load and revs
        public float Body = 0.7f, Ring = 0.8f, Drive = 1.8f;    // low thump, pipe ring, saturation
        public float Intake = 0.2f, IntakeHz = 600f;
        public float Lope;                     // a big cam: uneven firings at idle that smooth out with revs
        public float Tick;                     // solid lifters' valve tick
        public float Clatter;                  // diesel knock
        public float Turbo;                    // turbo spool, whistle and the sigh when the throttle shuts
        public float Jake;                     // compression brake: the bark when lifting at speed
        public float Crackle;                  // overrun pops
        public float Blower;                   // a Roots blower's whine (the two-stroke Detroit)
        public float Gain = 0.5f;

        public bool Electric => Box == Gearbox.Direct;
        public int Firings => Fire.Length;

        public static readonly EngineProfile[] All = Build();

        public static EngineProfile For(EngineVoice v) => All[(int)v];

        // A cross-plane V8: a firing every 90° in the given order; the cylinders in `left` exhaust down the left side.
        private static void V8(EngineProfile p, string order, string left)
        {
            p.Fire = new float[8];
            p.Bank = new byte[8];
            for (int i = 0; i < 8; i++) { p.Fire[i] = i * 90f; p.Bank[i] = (byte)(left.IndexOf(order[i]) >= 0 ? 0 : 1); }
        }

        // Evenly spaced firings (inline engines, the flat four, the 60° V12, a two-stroke); `twoBanks` alternates them
        // between two exhausts (the V12's banks, a split six-cylinder manifold).
        private static void Even(EngineProfile p, int n, bool twoBanks)
        {
            p.Fire = new float[n];
            p.Bank = new byte[n];
            for (int i = 0; i < n; i++) { p.Fire[i] = i * 720f / n; p.Bank[i] = (byte)(twoBanks ? i % 2 : 0); }
        }

        private static EngineProfile[] Build()
        {
            var all = new EngineProfile[Enum.GetValues(typeof(EngineVoice)).Length];
            void Put(EngineVoice v, EngineProfile p) { p.Voice = v; all[(int)v] = p; }

            // Each Gain sets how loud the engine is flat out, measured A-weighted (as the ear hears it) against the
            // Stallion: the V12 +2 dB, the Kestrel and Boss +1, the trucks -1 to -2, the Kite -3, the 1949 straight-eight,
            // RV and hearse -4 to -5, the electric -9. The Kite had been louder than the Stallion's 390 (check, 3 Dec 2026).

            // ---- the player's cars

            // The Hoshi Kite, a 1990s Civic-style compact: a 1.6 SOHC four (firing 1-3-4-2), a light flywheel and a tired
            // aftermarket can, five-speed manual.
            var p = new EngineProfile
            {
                Name = "1.6 SOHC inline-four, 5-speed manual", IdleRpm = 750, RedlineRpm = 6800, RevUp = 7500, RevDown = 4800,
                CrankRpm = 260, CrankTime = 0.65f, CatchRpm = 1700, StarterHz = 820,
                Ratios = new[] { 3.250f, 1.894f, 1.259f, 0.937f, 0.771f }, ShiftTime = 0.35f, ShiftLow = 2600, ShiftHigh = 6500, Launch = 3000,
                Pulse = 18, PipeHz = 150, PipeFb = 0.55f, Detune = 0, Spread = 0, MuffleHz = 1300, OpenHz = 6500,
                Body = 0.45f, Ring = 0.9f, Drive = 2.6f, Intake = 0.35f, IntakeHz = 900, Lope = 0.05f, Tick = 0.08f, Crackle = 0.25f, Gain = 0.34f,
            };
            Even(p, 4, false);
            Put(EngineVoice.Kite, p);

            // Cal's Stallion, a 1968 fastback: the FE 390 four-barrel big-block (Ford order 1-5-4-2-6-3-7-8, cylinders 5-8 on
            // the left), true dual exhausts, the wide-ratio four-speed Toploader.
            p = new EngineProfile
            {
                Name = "390 FE big-block V8, 4-speed manual", IdleRpm = 700, RedlineRpm = 5800, RevUp = 5000, RevDown = 3000,
                CrankRpm = 190, CrankTime = 0.9f, CatchRpm = 1500, StarterHz = 650,
                Ratios = new[] { 2.78f, 1.93f, 1.36f, 1.00f }, ShiftTime = 0.45f, ShiftLow = 2300, ShiftHigh = 5500, Launch = 2600,
                Pulse = 22, PipeHz = 70, PipeFb = 0.6f, Detune = 0.08f, Spread = 0.35f, MuffleHz = 650, OpenHz = 3200,
                Body = 0.75f, Ring = 0.8f, Drive = 1.9f, Intake = 0.22f, IntakeHz = 450, Lope = 0.18f, Crackle = 0.6f, Gain = 0.63f,
            };
            V8(p, "15426378", "5678");
            Put(EngineVoice.Stallion, p);

            // The Kestrel, a 1969 Camaro-style coupe: the Z/28's high-revving 302 with solid lifters and its lumpy cam (GM
            // order 1-8-4-3-6-5-7-2, odd cylinders on the left), the close-ratio Muncie four-speed.
            p = new EngineProfile
            {
                Name = "302 small-block V8 (solid lifters), close-ratio 4-speed", IdleRpm = 950, RedlineRpm = 7000, RevUp = 7500, RevDown = 4500,
                CrankRpm = 210, CrankTime = 0.8f, CatchRpm = 1800, StarterHz = 700,
                Ratios = new[] { 2.20f, 1.64f, 1.27f, 1.00f }, ShiftTime = 0.3f, ShiftLow = 2800, ShiftHigh = 6800, Launch = 3500,
                Pulse = 18, PipeHz = 85, PipeFb = 0.6f, Detune = 0.06f, Spread = 0.35f, MuffleHz = 800, OpenHz = 4200,
                Body = 0.65f, Ring = 0.9f, Drive = 2.2f, Intake = 0.3f, IntakeHz = 550, Lope = 0.55f, Tick = 0.22f, Crackle = 0.7f, Gain = 0.42f,
            };
            V8(p, "18436572", "1357");
            Put(EngineVoice.Kestrel, p);

            // The Thoroughbred, a 1969 Boss-style fastback: the Boss 302 (order 1-3-7-2-6-5-4-8, solid lifters) with its
            // factory rev limiter at 6150, the close-ratio Toploader.
            p = new EngineProfile
            {
                Name = "Boss 302 V8 (solid lifters, 6150 limiter), close-ratio 4-speed", IdleRpm = 900, RedlineRpm = 6150, RevUp = 7000, RevDown = 4200,
                CrankRpm = 210, CrankTime = 0.8f, CatchRpm = 1700, StarterHz = 680,
                Ratios = new[] { 2.32f, 1.69f, 1.29f, 1.00f }, ShiftTime = 0.33f, ShiftLow = 2700, ShiftHigh = 6000, Launch = 3200,
                Pulse = 19, PipeHz = 80, PipeFb = 0.6f, Detune = 0.07f, Spread = 0.35f, MuffleHz = 750, OpenHz = 3900,
                Body = 0.7f, Ring = 0.85f, Drive = 2.1f, Intake = 0.28f, IntakeHz = 520, Lope = 0.45f, Tick = 0.2f, Crackle = 0.7f, Gain = 0.52f,
            };
            V8(p, "13726548", "5678");
            Put(EngineVoice.Thoroughbred, p);

            // The Stratos R9, a mid-engine V12 supercar of the Aventador kind: a 6.5 litre 60° V12 firing every 60° from
            // alternate banks, a seven-speed single-clutch robot (ISR) that cuts and cracks on every upshift.
            // Its intake is kept low so the scream leads: with more, its sound was 70% tone against 90% for the others
            // (check, 3 Dec 2026).
            p = new EngineProfile
            {
                Name = "6.5 V12, 7-speed single-clutch sequential", IdleRpm = 1000, RedlineRpm = 8500, RevUp = 13000, RevDown = 7000,
                CrankRpm = 250, CrankTime = 0.6f, CatchRpm = 3000, StarterHz = 900,
                Box = Gearbox.Sequential, Ratios = new[] { 3.91f, 2.44f, 1.81f, 1.46f, 1.19f, 0.97f, 0.84f },
                ShiftTime = 0.08f, ShiftLow = 3200, ShiftHigh = 8300, Launch = 4000,
                Pulse = 14, PipeHz = 160, PipeFb = 0.5f, Detune = 0.04f, Spread = 0.2f, MuffleHz = 1500, OpenHz = 8000,
                Body = 0.4f, Ring = 0.9f, Drive = 2.3f, Intake = 0.2f, IntakeHz = 1100, Crackle = 1.1f, Gain = 0.39f,
            };
            Even(p, 12, true);
            Put(EngineVoice.Stratos, p);

            // The Titan 18, a long-nose semi with twin stacks: a 15 litre turbodiesel six (1-5-3-6-2-4, the manifold split
            // front and rear), governed at 2100, a compression brake, and the upper gears of a ten-speed.
            p = new EngineProfile
            {
                Name = "15 litre turbodiesel inline-six with engine brake, 10-speed (top 7)", IdleRpm = 600, RedlineRpm = 2100, Governor = true,
                RevUp = 1500, RevDown = 700, CrankRpm = 140, CrankTime = 1.1f, CatchRpm = 1000, StarterHz = 520,
                Ratios = new[] { 4.57f, 3.40f, 2.46f, 1.83f, 1.34f, 1.00f, 0.74f }, ShiftTime = 0.7f, ShiftLow = 1300, ShiftHigh = 1800, Launch = 1100,
                Pulse = 9, PipeHz = 55, PipeFb = 0.55f, Detune = 0.02f, Spread = 0.15f, MuffleHz = 500, OpenHz = 2200,
                Body = 0.85f, Ring = 0.7f, Drive = 1.6f, Intake = 0.12f, IntakeHz = 300, Lope = 0.04f, Clatter = 0.9f, Turbo = 1f, Jake = 1f, Gain = 0.95f,
            };
            Even(p, 6, true);
            Put(EngineVoice.Titan, p);

            // The Ridgeback, a lifted pickup: a 350 small-block on glasspacks and a three-speed automatic (TH400).
            p = new EngineProfile
            {
                Name = "350 small-block V8, 3-speed automatic", IdleRpm = 700, RedlineRpm = 5000, RevUp = 5500, RevDown = 3200,
                CrankRpm = 200, CrankTime = 0.9f, CatchRpm = 1400, StarterHz = 650,
                Box = Gearbox.Automatic, Ratios = new[] { 2.48f, 1.48f, 1.00f }, ShiftTime = 0.45f, ShiftLow = 1900, ShiftHigh = 4600, Launch = 2000,
                Pulse = 22, PipeHz = 75, PipeFb = 0.62f, Detune = 0.07f, Spread = 0.3f, MuffleHz = 700, OpenHz = 3000,
                Body = 0.75f, Ring = 0.85f, Drive = 2.0f, Intake = 0.25f, IntakeHz = 480, Lope = 0.25f, Tick = 0.05f, Crackle = 0.4f, Gain = 0.46f,
            };
            V8(p, "18436572", "1357");
            Put(EngineVoice.Ridgeback, p);

            // The Bulwark M7, an armoured security truck: a 6.7 turbodiesel V8 (1-3-7-2-6-5-4-8) and a six-speed automatic.
            p = new EngineProfile
            {
                Name = "6.7 turbodiesel V8, 6-speed automatic", IdleRpm = 650, RedlineRpm = 3600, Governor = true, RevUp = 2500, RevDown = 1400,
                CrankRpm = 180, CrankTime = 1.0f, CatchRpm = 1100, StarterHz = 560,
                Box = Gearbox.Automatic, Ratios = new[] { 3.97f, 2.32f, 1.52f, 1.15f, 0.86f, 0.67f }, ShiftTime = 0.5f, ShiftLow = 1650, ShiftHigh = 3200, Launch = 1900,
                Pulse = 10, PipeHz = 60, PipeFb = 0.5f, Detune = 0.05f, Spread = 0, MuffleHz = 520, OpenHz = 2000,
                Body = 0.8f, Ring = 0.6f, Drive = 1.6f, Intake = 0.15f, IntakeHz = 350, Clatter = 0.6f, Turbo = 0.9f, Gain = 0.55f,
            };
            V8(p, "13726548", "5678");
            Put(EngineVoice.Bulwark, p);

            // The Coronet Skyliner, a 1949 Buick Super-style convertible: the 248 Fireball straight-eight (1-6-2-5-8-3-7-4)
            // on one quiet exhaust, Dynaflow (no shifts, only slip) and a slow six-volt starter.
            p = new EngineProfile
            {
                Name = "248 straight-eight, Dynaflow, 6-volt starter", IdleRpm = 450, RedlineRpm = 3800, RevUp = 2800, RevDown = 1600,
                CrankRpm = 110, CrankTime = 1.3f, CatchRpm = 900, StarterHz = 380,
                Box = Gearbox.Fluid, Ratios = new[] { 1f }, ShiftTime = 0, ShiftLow = 0, ShiftHigh = 0, Launch = 1800,
                Pulse = 26, PipeHz = 65, PipeFb = 0.45f, Detune = 0, Spread = 0, MuffleHz = 380, OpenHz = 1400,
                Body = 0.9f, Ring = 0.5f, Drive = 1.25f, Intake = 0.12f, IntakeHz = 350, Lope = 0.02f, Tick = 0.05f, Gain = 0.69f,
            };
            Even(p, 8, false);
            Put(EngineVoice.Coronet, p);

            // The Wanderer, a 1970s motorhome: a 440 big-block (Chrysler order 1-8-4-3-6-5-7-2) on one long exhaust, the
            // three-speed TorqueFlite, and Chrysler's whining gear-reduction starter.
            p = new EngineProfile
            {
                Name = "440 big-block V8, 3-speed automatic", IdleRpm = 650, RedlineRpm = 4400, RevUp = 3800, RevDown = 2200,
                CrankRpm = 180, CrankTime = 1.0f, CatchRpm = 1300, StarterHz = 1100,
                Box = Gearbox.Automatic, Ratios = new[] { 2.45f, 1.45f, 1.00f }, ShiftTime = 0.55f, ShiftLow = 1900, ShiftHigh = 4000, Launch = 2100,
                Pulse = 24, PipeHz = 58, PipeFb = 0.5f, Detune = 0, Spread = 0, MuffleHz = 520, OpenHz = 2000,
                Body = 0.85f, Ring = 0.6f, Drive = 1.5f, Intake = 0.2f, IntakeHz = 380, Lope = 0.08f, Crackle = 0.15f, Gain = 0.57f,
            };
            V8(p, "18436572", "1357");
            Put(EngineVoice.Wanderer, p);

            // The Volta Arc, an electric hatch: a permanent-magnet motor on one reduction gear, up to 12,000 rpm. Silent
            // at a standstill; the motor and gear whine rise with speed.
            p = new EngineProfile
            {
                Name = "electric motor, single reduction", IdleRpm = 0, RedlineRpm = 12000, TopRpm = 9800, CrankTime = 0.35f,
                Box = Gearbox.Direct, Ratios = new[] { 1f }, Gain = 0.15f,
            };
            p.Fire = new float[0];
            p.Bank = new byte[0];
            Put(EngineVoice.Volta, p);

            // ---- the road gangs and the bosses

            // The choppers: a 45° V-twin (firings 315° then 405° apart), drag pipes, five-speed.
            p = new EngineProfile
            {
                Name = "45° V-twin, 5-speed", IdleRpm = 950, RedlineRpm = 5500, RevUp = 7000, RevDown = 4000,
                CrankRpm = 250, CrankTime = 0.5f, CatchRpm = 1800, StarterHz = 800,
                Ratios = new[] { 3.21f, 2.21f, 1.57f, 1.23f, 1.00f }, ShiftTime = 0.3f, ShiftLow = 2500, ShiftHigh = 5000, Launch = 2500,
                Pulse = 20, PipeHz = 95, PipeFb = 0.6f, Detune = 0, Spread = 0, MuffleHz = 1200, OpenHz = 5000,
                Body = 0.8f, Ring = 0.9f, Drive = 2.4f, Intake = 0.25f, IntakeHz = 600, Lope = 0.15f, Crackle = 0.9f, Gain = 0.69f,
                Fire = new[] { 0f, 315f }, Bank = new byte[] { 0, 0 },
            };
            Put(EngineVoice.Chopper, p);

            // The Rust Saints' raider, a 1970s sedan: a small-block V8 out of one short side pipe, three-speed automatic.
            p = new EngineProfile
            {
                Name = "350 V8 through a side pipe, 3-speed automatic", IdleRpm = 750, RedlineRpm = 5200, RevUp = 5500, RevDown = 3200,
                CrankRpm = 200, CrankTime = 0.8f, CatchRpm = 1500, StarterHz = 650,
                Box = Gearbox.Automatic, Ratios = new[] { 2.52f, 1.52f, 1.00f }, ShiftTime = 0.45f, ShiftLow = 2000, ShiftHigh = 4800, Launch = 2200,
                Pulse = 21, PipeHz = 110, PipeFb = 0.6f, Detune = 0, Spread = 0, MuffleHz = 1000, OpenHz = 4500,
                Body = 0.7f, Ring = 0.9f, Drive = 2.4f, Intake = 0.25f, IntakeHz = 500, Lope = 0.4f, Crackle = 1.0f, Gain = 0.63f,
            };
            V8(p, "18436572", "1357");
            Put(EngineVoice.Raider, p);

            // The Dust Kings' sand rail: an air-cooled flat four (1-4-3-2) on a short stinger pipe, four-speed.
            p = new EngineProfile
            {
                Name = "air-cooled 1.6 flat-four, 4-speed", IdleRpm = 850, RedlineRpm = 4800, RevUp = 6000, RevDown = 3500,
                CrankRpm = 240, CrankTime = 0.7f, CatchRpm = 1600, StarterHz = 760,
                Ratios = new[] { 3.78f, 2.06f, 1.26f, 0.93f }, ShiftTime = 0.35f, ShiftLow = 2400, ShiftHigh = 4600, Launch = 2600,
                Pulse = 20, PipeHz = 130, PipeFb = 0.55f, Detune = 0, Spread = 0, MuffleHz = 1100, OpenHz = 5000,
                Body = 0.6f, Ring = 0.9f, Drive = 2.5f, Intake = 0.2f, IntakeHz = 700, Tick = 0.15f, Crackle = 0.6f, Gain = 0.59f,
            };
            Even(p, 4, false);
            Put(EngineVoice.Buggy, p);

            // The war-rig, a 1950s heavy wrecker with stacks: a two-stroke Detroit six (a firing every 60°, every turn)
            // with its Roots blower's scream, a compression brake, five-speed.
            p = new EngineProfile
            {
                Name = "two-stroke diesel six with Roots blower, 5-speed", IdleRpm = 500, RedlineRpm = 2100, Governor = true, RevUp = 1800, RevDown = 900,
                CrankRpm = 150, CrankTime = 1.0f, CatchRpm = 1000, StarterHz = 500,
                Ratios = new[] { 7.5f, 4.0f, 2.3f, 1.4f, 1.0f }, ShiftTime = 0.8f, ShiftLow = 1400, ShiftHigh = 2000, Launch = 1100,
                Pulse = 10, PipeHz = 60, PipeFb = 0.55f, Detune = 0, Spread = 0, MuffleHz = 900, OpenHz = 3800,
                Body = 0.8f, Ring = 0.8f, Drive = 2.2f, Intake = 0.1f, IntakeHz = 400, Clatter = 0.4f, Blower = 0.5f, Jake = 0.8f, Gain = 0.69f,
            };
            Even(p, 12, false);
            Put(EngineVoice.WarRig, p);

            // The Dust Kings' grader: a naturally aspirated diesel six (1-5-3-6-2-4) on a vertical stack, powershift.
            p = new EngineProfile
            {
                Name = "diesel inline-six, 6-speed powershift", IdleRpm = 650, RedlineRpm = 2200, Governor = true, RevUp = 1400, RevDown = 800,
                CrankRpm = 140, CrankTime = 1.2f, CatchRpm = 1000, StarterHz = 500,
                Ratios = new[] { 5.0f, 3.6f, 2.6f, 1.9f, 1.4f, 1.0f }, ShiftTime = 0.4f, ShiftLow = 1500, ShiftHigh = 2000, Launch = 1200,
                Pulse = 10, PipeHz = 70, PipeFb = 0.5f, Detune = 0, Spread = 0, MuffleHz = 700, OpenHz = 2800,
                Body = 0.8f, Ring = 0.7f, Drive = 1.8f, Intake = 0.12f, IntakeHz = 320, Clatter = 1.0f, Gain = 0.73f,
            };
            Even(p, 6, false);
            Put(EngineVoice.Grader, p);

            // Bishop's Prelate, an armoured 1970s luxury four-door: a 460 big-block (1-5-4-2-6-3-7-8), muffled duals,
            // three-speed automatic.
            p = new EngineProfile
            {
                Name = "460 big-block V8, 3-speed automatic", IdleRpm = 600, RedlineRpm = 4800, RevUp = 3800, RevDown = 2200,
                CrankRpm = 180, CrankTime = 0.9f, CatchRpm = 1300, StarterHz = 620,
                Box = Gearbox.Automatic, Ratios = new[] { 2.46f, 1.46f, 1.00f }, ShiftTime = 0.5f, ShiftLow = 1800, ShiftHigh = 4400, Launch = 2000,
                Pulse = 24, PipeHz = 60, PipeFb = 0.5f, Detune = 0.05f, Spread = 0.25f, MuffleHz = 450, OpenHz = 2200,
                Body = 0.9f, Ring = 0.6f, Drive = 1.6f, Intake = 0.2f, IntakeHz = 400, Lope = 0.05f, Crackle = 0.1f, Gain = 0.64f,
            };
            V8(p, "15426378", "5678");
            Put(EngineVoice.Prelate, p);

            return all;
        }
    }

    /// <summary>What the car is doing, for the engine.</summary>
    public struct EngineInput
    {
        public float Speed;       // forward speed, m/s (negative backing up)
        public float TopSpeed;    // the car's own top speed without boost, m/s: the gearing is set to it
        public float Throttle, Brake;
        public bool Boosting, Grounded, Drifting;
    }

    /// <summary>
    /// The engine and its drivetrain on the main thread. It works the revs out of the car's real speed through the real
    /// gear ratios, so every shift lands where it would in that car. It covers the clutch slip or converter stall off the
    /// line, the lift and fall through a manual upshift, the blip on a downshift, a sequential box's cut, an
    /// automatic's slur, free revs in the air, the rev limiter or governor, and the starter.
    /// </summary>
    public sealed class EngineModel
    {
        public enum Phase { Off, Cranking, Running }

        public EngineProfile Profile { get; private set; } = EngineProfile.For(EngineVoice.Stallion);
        public Phase State { get; private set; }
        public int Gear { get; private set; }          // 0 = first
        public float Rpm { get; private set; }         // electric: the motor's rpm
        public float Load { get; private set; }        // throttle as the engine feels it; electric regen is negative
        public bool Cut { get; private set; }          // ignition cut: the limiter, or a sequential upshift
        public bool Jake { get; private set; }         // compression brake on
        public int Upshifts { get; private set; }      // counted, so each sequential upshift cracks once
        public int Shifts { get; private set; }
        public bool Shifting => _shift > 0f;

        /// <summary>0 at idle .. 1 at the redline, for a tachometer.</summary>
        public float Rpm01 => Profile.Electric ? Dsp.Clamp01(Rpm / Profile.RedlineRpm)
            : Dsp.Clamp01((Rpm - Profile.IdleRpm) / Math.Max(1f, Profile.RedlineRpm - Profile.IdleRpm));

        private float _shift, _crankLeft, _since, _cutLeft, _lastSpeed, _accel;
        private int _from;
        private uint _seed = 0x9E3779B9u;

        private float Rand() { _seed = _seed * 1664525u + 1013904223u; return (_seed >> 8) * (1f / 16777216f); }

        /// <summary>Changes car. A running engine carries on in the new one at idle.</summary>
        public void SetProfile(EngineProfile p)
        {
            if (p == null || p == Profile) return;
            Profile = p;
            Gear = 0;
            _shift = 0f;
            if (State == Phase.Running) Rpm = p.IdleRpm;
        }

        /// <summary>Turns the key: the starter cranks for the engine's own time, then it catches and flares.</summary>
        public void Start()
        {
            if (State != Phase.Off) return;
            State = Phase.Cranking;
            _crankLeft = Profile.CrankTime * (0.85f + 0.3f * Rand());
            Rpm = Profile.Electric ? 0f : Profile.CrankRpm;
            Gear = 0;
        }

        public void Stop()
        {
            State = Phase.Off;
            Rpm = 0f; Load = 0f; Gear = 0; _shift = 0f;
            Cut = Jake = false;
        }

        public void Update(float dt, in EngineInput u)
        {
            var p = Profile;
            Cut = Jake = false;
            if (State == Phase.Off) { Rpm = 0f; Load = 0f; return; }
            if (State == Phase.Cranking)
            {
                Load = 0f;
                Rpm = p.Electric ? 0f : p.CrankRpm;
                if ((_crankLeft -= dt) <= 0f) { State = Phase.Running; _since = 0f; }
                return;
            }
            _since += dt;

            float av = Math.Abs(u.Speed);
            bool back = u.Speed < -0.3f;
            float pedal = Dsp.Clamp01(back ? u.Brake : u.Throttle);   // the brake pedal backs the car up when it is slow
            bool braking = !back && u.Brake > 0.05f && av > 0.8f;
            if (u.Boosting) pedal = 1f;
            int last = p.Ratios.Length - 1;
            float topRpm = p.TopRpm > 0f ? p.TopRpm : 0.82f * p.RedlineRpm;
            float k = topRpm / (Math.Max(5f, u.TopSpeed) * p.Ratios[last]);    // rpm per m/s per unit of gearbox ratio

            if (p.Electric)
            {
                Rpm = Math.Min(p.RedlineRpm, av * k);
                float regen = pedal < 0.05f && av > 2f ? (braking ? 0.9f : 0.35f) : 0f;
                Load = Approach(Load, pedal > 0.05f ? pedal : -regen, dt, 0.06f);
                return;
            }

            float Wheel(int g) => av * k * p.Ratios[g];
            _accel = Approach(_accel, (av - _lastSpeed) / Math.Max(1e-4f, dt), dt, 0.3f);
            _lastSpeed = av;

            // Gear changes, by the revs this gear turns at this speed.
            if (av < 1f && !Shifting) Gear = 0;                     // stopped: back into first, no shift heard
            if (_shift > 0f) _shift = Math.Max(0f, _shift - dt);
            else if (u.Grounded && !back && p.Box != Gearbox.Fluid && last > 0)
            {
                float up = Dsp.Lerp(p.ShiftLow, p.ShiftHigh, pedal);
                float down = braking ? p.ShiftLow * 0.6f
                    : Dsp.Lerp(Math.Max(p.IdleRpm * 1.4f, p.ShiftLow * 0.5f), p.ShiftHigh * 0.5f, pedal);
                // Near top speed flat out and no longer pulling, a driver takes the next gear anyway (the Kite topped out
                // in fourth, just short of its shift point; test, 3 Dec 2026).
                bool stalled = pedal > 0.9f && av > 0.85f * u.TopSpeed && _accel < 0.5f && Gear < last && Wheel(Gear + 1) > p.ShiftLow;
                if (Gear < last && (Wheel(Gear) > up || stalled)) Shift(Gear + 1);
                else if (Gear > 0 && Wheel(Gear) < down && Wheel(Gear - 1) < up * 0.9f) Shift(Gear - 1);
            }

            float wheel = Wheel(Gear);
            float n, load = pedal;
            bool locked = false;
            float tau = 0.04f;
            switch (p.Box)
            {
                case Gearbox.Automatic:
                case Gearbox.Fluid:
                {
                    // A converter slips: the engine turns faster than the wheels by more the harder it is pushed.
                    float stall = p.Launch * (float)Math.Pow(pedal, 0.75);
                    n = p.Box == Gearbox.Fluid ? (float)Math.Sqrt(wheel * wheel + stall * stall)
                        : (float)Math.Pow(wheel * wheel * wheel + stall * stall * stall, 1.0 / 3.0);
                    locked = true;
                    tau = Shifting ? p.ShiftTime * 0.45f : 0.12f;   // the revs slur between gears
                    if (Shifting && Gear > _from) load *= 0.75f;
                    break;
                }
                default:
                    if (Shifting)
                    {
                        bool upshift = Gear > _from;
                        n = wheel;
                        if (upshift) { load = 0f; if (p.Box == Gearbox.Sequential) Cut = true; }   // throttle lifted / ignition cut
                        else load = 0.45f;                                                            // the blip
                    }
                    else if (Gear == 0 && wheel < p.IdleRpm + (p.Launch - p.IdleRpm) * pedal)
                        n = p.IdleRpm + (p.Launch - p.IdleRpm) * pedal;   // first gear: the clutch slips until the wheels catch up
                    else { n = wheel; locked = true; }
                    break;
            }
            if (back) { n = Math.Max(wheel * 1.1f, p.IdleRpm + (p.Launch - p.IdleRpm) * pedal * 0.6f); locked = false; }
            if (n < p.IdleRpm) { n = p.IdleRpm; locked = false; }

            // Wheels off the ground or spinning: the engine runs free of the road.
            if (!u.Grounded) { n = Math.Max(p.IdleRpm, p.IdleRpm + (p.RedlineRpm - p.IdleRpm) * pedal * 0.92f); locked = false; }
            else if (u.Drifting && pedal > 0.1f) { n += pedal * 0.12f * p.RedlineRpm; locked = false; }

            // Just caught: the flare to the catch revs, settling to idle.
            bool flaring = false;
            if (_since < 2.5f)
            {
                float flare = p.IdleRpm + (p.CatchRpm - p.IdleRpm) * (float)Math.Exp(-Math.Max(0f, _since - 0.18f) / 0.45f);
                if (flare > n) { n = flare; locked = false; flaring = true; }
            }

            // The top: a diesel's governor holds it; a petrol engine bounces off the limiter.
            if (n >= p.RedlineRpm)
            {
                n = p.RedlineRpm;
                if (p.Governor) load *= 0.35f;
                else if (Rpm >= p.RedlineRpm - 30f && _cutLeft <= 0f) _cutLeft = 0.05f;
            }
            if (_cutLeft > 0f) { _cutLeft -= dt; Cut = true; load = 0f; n = p.RedlineRpm - 250f; locked = false; }

            if (locked) Rpm = Approach(Rpm, n, dt, tau);
            else
            {
                float rate = n > Rpm ? p.RevUp * (flaring ? 1f : 0.3f + 0.7f * Math.Max(load, 0.25f)) : p.RevDown;
                if (p.Box == Gearbox.Sequential && Shifting) rate *= 3f;   // the robot snaps the revs down
                Rpm = MoveTowards(Rpm, n, rate * dt);
            }
            Rpm = Math.Min(Rpm, p.RedlineRpm * 1.02f);
            Load = Approach(Load, load, dt, 0.05f);
            Jake = p.Jake > 0f && pedal < 0.05f && av > 4f && Rpm > p.IdleRpm * 1.5f && u.Grounded && !Shifting;
        }

        private void Shift(int g)
        {
            var p = Profile;
            _from = Gear;
            Gear = g;
            Shifts++;
            bool upshift = g > _from;
            _shift = p.ShiftTime * (upshift || p.Box != Gearbox.Manual ? 1f : 0.7f);
            if (upshift && p.Box == Gearbox.Sequential) Upshifts++;
        }

        private static float Approach(float x, float target, float dt, float tau) => x + (target - x) * (1f - (float)Math.Exp(-dt / Math.Max(1e-4f, tau)));
        private static float MoveTowards(float x, float target, float step) => x < target ? Math.Min(target, x + step) : Math.Max(target, x - step);
    }

    /// <summary>
    /// The engine heard, synthesized sample by sample on the audio thread. The crank turns through the engine's real
    /// firing angles. Each firing is a pressure pulse whose width is a fixed crank angle, so it sharpens as the revs rise.
    /// The pulse goes down its bank's pipe (a comb filter tuned to the pipe's length): with true duals each bank leans
    /// to its own side, and the cross-plane V8's uneven pulses per bank give it its burble. The mix is saturated, then
    /// muffled by a low-pass that opens with load and revs. On top come intake roar, valve tick, diesel knock, turbo,
    /// blower, compression-brake bark, overrun pops, the sequential box's crack and the starter motor. Parameters arrive
    /// through volatile fields; nothing here touches Unity or allocates in <see cref="Process"/>.
    /// </summary>
    public sealed class EngineSynth
    {
        // Written by the main thread, read by the audio thread.
        public volatile int Voice;
        public volatile float TargetRpm, TargetLoad, Boost, Damage, Volume = 1f;
        public volatile bool Active, Cranking, Cut, Jake;
        public volatile int Upshifts;
        /// <summary>For a positional source: the input carries Unity's 3D gain (a clip of ones), so multiply by it.</summary>
        public volatile bool Spatial;

        /// <summary>Combustion events so far (tests).</summary>
        public long Firings;

        private const int PipeLen = 4096;
        private readonly float _sr;
        private EngineProfile _p;
        private int _voice = -1;
        private AudioRand _rng;
        private float _rpm, _load, _active, _boost, _jake, _spool;
        private float _lastTLoad;
        private float _fuel;      // unburnt fuel left in the hot exhaust by the last throttle: what pops on the overrun
        private int _upshifts;
        private bool _wasCranking, _bang;
        private float _sinceCatch = 10f;

        // The crank.
        private float _toFire, _toIntake;
        private int _fi, _ii;
        private readonly float[] _gap = new float[16];
        private readonly float[] _bias = new float[16];

        // Per bank: pulse shaper (two one-poles), its last value, the fractional impulse carried to the next sample, the pipe.
        private readonly float[] _s1 = new float[2], _s2 = new float[2], _prev = new float[2], _carry = new float[2], _damp = new float[2];
        private readonly float[][] _pipe = { new float[PipeLen], new float[PipeLen] };
        private int _w;
        private float _delay0, _delay1;

        private Biquad _mufL, _mufR, _intakeBp, _clatterBp, _tickHp, _crackHp, _hissBp, _sighBp, _rattleBp, _boostBp, _motorBp, _grindBp;
        private OnePole _body, _clunkLp;
        private float _inEnv, _clatterEnv, _tickEnv, _crackEnv, _sighEnv, _rattleEnv, _clunkEnv, _starterEnv;
        private float _turboPh, _blowerPh, _starterPh, _m1, _m2, _m3, _chirpPh, _clunkPh;
        private float _dcXL, _dcYL, _dcXR, _dcYR;

        public EngineSynth(float sampleRate, int seed = 9)
        {
            _sr = sampleRate;
            _rng = new AudioRand(seed);
            SetProfile(0);
        }

        public float SampleRate => _sr;

        private void SetProfile(int v)
        {
            if (v < 0 || v >= EngineProfile.All.Length) v = 0;
            _voice = v;
            _p = EngineProfile.All[v];
            var p = _p;
            int n = Math.Min(p.Firings, _gap.Length);
            var r = new AudioRand(1000 + v);                          // each cylinder a touch stronger or weaker than the next
            for (int i = 0; i < n; i++)
            {
                float next = i + 1 < n ? p.Fire[i + 1] : p.Fire[0] + 720f;
                _gap[i] = next - p.Fire[i];
                _bias[i] = 1f + 0.05f * r.Signed();
            }
            _fi = _ii = 0;
            _toFire = n > 0 ? 1f : 0f;
            _toIntake = 360f;
            _delay0 = Math.Min(PipeLen - 2, _sr / (2f * Math.Max(20f, p.PipeHz)));
            _delay1 = Math.Min(PipeLen - 2, _delay0 * (1f + p.Detune));
            Array.Clear(_pipe[0], 0, PipeLen); Array.Clear(_pipe[1], 0, PipeLen);
            for (int b = 0; b < 2; b++) _s1[b] = _s2[b] = _prev[b] = _carry[b] = _damp[b] = 0f;
            _mufL = Biquad.LowPass(_sr, p.MuffleHz, 0.75f);
            _mufR = Biquad.LowPass(_sr, p.MuffleHz, 0.75f);
            float ny = _sr * 0.45f;
            _intakeBp = Biquad.BandPass(_sr, Math.Min(ny, Math.Max(100f, p.IntakeHz)), 1.2f);
            _clatterBp = Biquad.BandPass(_sr, Math.Min(ny, 1900f), 1.5f);
            _tickHp = Biquad.HighPass(_sr, Math.Min(ny, 4000f), 0.7f);
            _crackHp = Biquad.HighPass(_sr, Math.Min(ny, 900f), 0.7f);
            _hissBp = Biquad.BandPass(_sr, Math.Min(ny, 4200f), 0.8f);
            _sighBp = Biquad.BandPass(_sr, Math.Min(ny, 2500f), 0.9f);
            _rattleBp = Biquad.BandPass(_sr, 950f, 4f);
            _boostBp = Biquad.BandPass(_sr, Math.Min(ny, 5000f), 0.7f);
            _motorBp = Biquad.BandPass(_sr, 800f, 2f);
            _grindBp = Biquad.BandPass(_sr, Math.Min(ny, 2600f), 2f);
            _body = new OnePole(_sr, 120f);
            _clunkLp = new OnePole(_sr, 260f);
            _rpm = p.Electric ? 0f : Math.Max(_rpm, p.CrankRpm);
        }

        /// <summary>Fills an interleaved buffer (any channel count) with the engine. Audio-thread safe.</summary>
        public void Process(float[] data, int channels)
        {
            channels = Math.Max(1, channels);
            int v = Voice;
            if (v != _voice) SetProfile(v);
            var p = _p;
            bool spatial = Spatial;
            float tActive = Active ? 1f : 0f;
            if (tActive == 0f && _active < 1e-4f)
            {
                _active = 0f;
                _wasCranking = false;
                Array.Clear(data, 0, data.Length);
                return;
            }
            float tRpm = TargetRpm, tLoad = TargetLoad, tBoost = Boost, damage = Damage, vol = Volume;
            bool crank = Cranking, cut = Cut, jake = Jake;
            int ups = Upshifts;
            if (crank && !_wasCranking) { _clunkEnv = 1f; _starterEnv = 1f; _sinceCatch = -1f; }
            if (!crank && _wasCranking) _sinceCatch = 0f;
            _wasCranking = crank;
            if (ups != _upshifts) { _bang = ups > _upshifts; _upshifts = ups; }
            // The throttle snapped shut on a spooled turbo: the sigh.
            if (p.Turbo > 0f && tLoad < 0.15f && _lastTLoad > 0.6f && _spool > 0.4f) _sighEnv = _spool;
            _lastTLoad = tLoad;
            // Pops come for a moment after the throttle shuts (or after a blip), not all the way down a long coast
            // (the lift popped for five seconds without a break; spectrogram check, 3 Dec 2026).
            _fuel = Math.Max(_fuel, Dsp.Clamp01((tLoad - 0.1f) / 0.6f));

            int frames = data.Length / channels;
            float dtS = 1f / _sr;
            float kR = 1f - (float)Math.Exp(-dtS / 0.025f);
            float kL = 1f - (float)Math.Exp(-dtS / 0.03f);
            float kA = 1f - (float)Math.Exp(-dtS / (tActive > _active ? 0.02f : 0.25f));
            float kB = 1f - (float)Math.Exp(-dtS / 0.12f);
            float kJ = 1f - (float)Math.Exp(-dtS / 0.04f);
            float kSpool = 1f - (float)Math.Exp(-dtS / 0.7f), kUnspool = 1f - (float)Math.Exp(-dtS / 0.35f);

            // Per-buffer settings: plenty smooth at 10 to 20 ms buffers.
            float span = Math.Max(1f, p.RedlineRpm - p.IdleRpm);
            float rpm01 = p.Electric ? Dsp.Clamp01(_rpm / p.RedlineRpm) : Dsp.Clamp01((_rpm - p.IdleRpm) / span);
            float rpmNow = Math.Max(30f, _rpm);
            float pulseDeg = jake ? 6f : p.Pulse;
            float tau = Math.Max(1.5f, pulseDeg / (rpmNow * 6f) * _sr);     // the pulse's rise, in samples
            float cP = 1f - (float)Math.Exp(-1.0 / tau);
            float inject = 2.718f / cP, deriv = tau;
            float open = Dsp.Clamp01(0.3f * rpm01 + 0.7f * Math.Max(0f, _load) * (0.4f + 0.6f * rpm01));
            float muffle = Math.Min(_sr * 0.45f, Dsp.Lerp(p.MuffleHz, p.OpenHz, Math.Max(open, _jake * 0.8f)));
            _mufL.SetLowPass(_sr, muffle, 0.75f);
            _mufR.SetLowPass(_sr, muffle, 0.75f);
            float fireHz = rpmNow / 120f * Math.Max(1, p.Firings);
            _body.SetCutoff(_sr, Math.Max(30f, fireHz * 2f));
            float inDecay = (float)Math.Exp(-1.0 / Math.Max(4f, 70f / (rpmNow * 6f) * _sr));
            float clatterDecay = (float)Math.Exp(-dtS / 0.0025f), tickDecay = (float)Math.Exp(-dtS / 0.0006f);
            float crackDecay = (float)Math.Exp(-dtS / 0.006f), sighDecay = (float)Math.Exp(-dtS / 0.3f);
            float rattleDecay = (float)Math.Exp(-dtS / 0.01f), clunkDecay = (float)Math.Exp(-dtS / 0.045f);
            float starterDecay = (float)Math.Exp(-dtS / 0.06f), fuelDecay = (float)Math.Exp(-dtS / 0.7f);
            float misfire = damage > 0.3f ? (damage - 0.3f) * 0.35f : 0f;
            float lopeAmt = p.Lope * (1f - rpm01) * (1f - rpm01);
            float wl = 0.5f + 0.5f * p.Spread, wr = 1f - wl;
            float fb = p.PipeFb;
            float dampK = 1f - (float)Math.Exp(-Dsp.TwoPi * Math.Min(_sr * 0.45f, 2800f) / _sr);
            if (p.Electric) _motorBp.SetBandPass(_sr, Math.Min(_sr * 0.45f, Math.Max(80f, _rpm / 60f * 24f)), 2f);
            if (_sinceCatch >= 0f) _sinceCatch += frames * dtS;

            for (int f = 0; f < frames; f++)
            {
                _rpm += (tRpm - _rpm) * kR;
                _load += (tLoad - _load) * kL;
                _active += (tActive - _active) * kA;
                _boost += (tBoost - _boost) * kB;
                _jake += ((jake ? 1f : 0f) - _jake) * kJ;
                if (_load < 0.12f) _fuel *= fuelDecay;
                float noise = _rng.Signed();
                float L, R;

                if (p.Electric)
                {
                    // Motor and reduction gear: whine at 24 and 48 times the rotor's turn (its magnets and slots), the
                    // gear mesh at 31, a low growl at 6. Each tone keeps its own phase, so none of them clicks.
                    float hz = _rpm / 60f;
                    _m1 += hz * 24f * dtS; _m1 -= (float)Math.Floor(_m1);
                    _m2 += hz * 31f * dtS; _m2 -= (float)Math.Floor(_m2);
                    _m3 += hz * 6f * dtS; _m3 -= (float)Math.Floor(_m3);
                    float drive = Math.Abs(_load);
                    float spd = Dsp.Clamp01(_rpm / Math.Max(1f, p.TopRpm));
                    float amp = (0.25f + 0.75f * drive) * Dsp.Clamp01(spd * 8f) * (0.35f + 0.65f * (float)Math.Sqrt(spd));
                    float tone = Dsp.Sine(_m1) * 0.5f + Dsp.Sine(_m1 * 2f) * 0.14f + Dsp.Sine(_m2) * 0.22f + Dsp.Sine(_m3) * 0.12f;
                    float s = tone * amp * 0.6f + _motorBp.Process(noise) * 0.08f * amp;
                    // Switching on: the contactors clunk and the inverter chirps awake.
                    if (crank)
                    {
                        _chirpPh += (300f + 1200f * Dsp.Clamp01(1f - _starterEnv)) * dtS; _chirpPh -= (float)Math.Floor(_chirpPh);
                        s += Dsp.Sine(_chirpPh) * 0.12f;
                        _starterEnv *= 0.99995f;
                    }
                    L = R = s;
                }
                else
                {
                    // The crank: the starter drags it round, slowing on each compression; then it runs on its own.
                    float comp = crank ? Dsp.Clamp01((_s2[0] + _s2[1]) / 0.14f) : 0f;
                    float rpmInst = crank ? _rpm * (1f - 0.35f * comp) : _rpm * (1f + lopeAmt * 0.02f * noise);
                    float dTheta = rpmInst * 6f * dtS;
                    float x0 = _carry[0], x1 = _carry[1];
                    _carry[0] = _carry[1] = 0f;
                    if (p.Firings > 0)
                    {
                        _toFire -= dTheta;
                        while (_toFire <= 0f)
                        {
                            float frac = Dsp.Clamp01(-_toFire / Math.Max(1e-6f, dTheta));
                            int i = _fi;
                            _fi = (_fi + 1) % p.Firings;
                            _toFire += _gap[i];
                            float a;
                            if (crank) a = 0.14f;                                       // compression only, no fire yet
                            else
                            {
                                Firings++;
                                a = (0.32f + 0.68f * Math.Max(0f, _load)) * _bias[i];
                                if (lopeAmt > 0f) a *= 1f + lopeAmt * (1f - 0.5f * _load) * (_rng.Signed() + _rng.Signed()) * 0.6f;
                                if (_sinceCatch >= 0f && _sinceCatch < 0.5f && _rng.Chance(0.35f * (1f - _sinceCatch * 2f))) a *= 0.1f;
                                if (cut) a *= 0.06f;
                                if (misfire > 0f && _rng.Chance(misfire)) a *= 0.08f;
                                if (_jake > 0.05f) a = Math.Max(a, 1.5f * p.Jake * _jake);
                                if (p.Crackle > 0f && _load < 0.12f && rpm01 > 0.25f && _rng.Chance(0.06f * p.Crackle * _fuel * (cut ? 3f : 1f)))
                                {
                                    a += 1.2f + _rng.Value();
                                    _crackEnv = 0.5f + 0.5f * _rng.Value();
                                }
                                if (_bang) { a += 2.2f; _crackEnv = 1.2f; _bang = false; }
                                _clatterEnv = p.Clatter * (0.45f + 0.55f * Math.Max(0f, _load));
                                if (damage > 0.35f) _rattleEnv = (damage - 0.35f) * 1.6f;
                            }
                            _tickEnv = p.Tick;
                            // An impulse between two samples, split between them (one sample late for all, so even).
                            float amp = a * inject;
                            if (p.Bank[i] == 0) { x0 += amp * frac; _carry[0] += amp * (1f - frac); }
                            else { x1 += amp * frac; _carry[1] += amp * (1f - frac); }
                        }
                        _toIntake -= dTheta;
                        while (_toIntake <= 0f)
                        {
                            int i = _ii;
                            _ii = (_ii + 1) % p.Firings;
                            _toIntake += _gap[i];
                            if (!crank) _inEnv = 1f;
                            _tickEnv = Math.Max(_tickEnv, p.Tick);
                        }
                    }

                    // Each bank: the pulse (pressure), what it radiates (its rise and fall), then its pipe.
                    _s1[0] += cP * (x0 - _s1[0]); _s2[0] += cP * (_s1[0] - _s2[0]);
                    _s1[1] += cP * (x1 - _s1[1]); _s2[1] += cP * (_s1[1] - _s2[1]);
                    float d0 = (_s2[0] - _prev[0]) * deriv, d1 = (_s2[1] - _prev[1]) * deriv;
                    _prev[0] = _s2[0]; _prev[1] = _s2[1];
                    float e0 = Pipe(0, d0, _delay0, fb, dampK), e1 = Pipe(1, d1, _delay1, fb, dampK);
                    _w = (_w + 1) & (PipeLen - 1);
                    e0 = Dsp.Lerp(d0, e0, p.Ring);
                    e1 = Dsp.Lerp(d1, e1, p.Ring);
                    float body = _body.Process(_s2[0] + _s2[1]) * p.Body;

                    _inEnv *= inDecay;
                    _clatterEnv *= clatterDecay;
                    _tickEnv *= tickDecay;
                    _crackEnv *= crackDecay;
                    _rattleEnv *= rattleDecay;
                    float load = Math.Max(0f, _load);
                    float intake = _intakeBp.Process(noise) * p.Intake * (0.15f + load) * (0.3f + rpm01) * (0.35f + 0.65f * _inEnv) * 2f;
                    float clatter = _clatterBp.Process(noise) * _clatterEnv * (1.2f - 0.5f * rpm01) * 2.5f;
                    float tick = _tickHp.Process(noise) * _tickEnv * (1f - 0.7f * rpm01) * 0.7f;
                    float crack = _crackHp.Process(noise) * _crackEnv;
                    float common = body + intake + clatter + tick + crack;
                    float drive = p.Drive * (0.55f + 0.45f * load + 0.25f * _boost + 0.3f * _jake);
                    L = Dsp.SoftClip((e0 * wl + e1 * wr + common) * drive);
                    R = Dsp.SoftClip((e0 * wr + e1 * wl + common) * drive);
                    L = _mufL.Process(L);
                    R = _mufR.Process(R);

                    // Turbo: spools with load and revs, whistles, hisses, and sighs when the throttle shuts.
                    if (p.Turbo > 0f)
                    {
                        float want = load * Dsp.Clamp01((_rpm - p.IdleRpm) / (0.55f * span));
                        _spool += (want - _spool) * (want > _spool ? kSpool : kUnspool);
                        _turboPh += (2200f + 6000f * _spool) * dtS; _turboPh -= (float)Math.Floor(_turboPh);
                        _sighEnv *= sighDecay;
                        float t = (Dsp.Sine(_turboPh) * 0.035f * (0.4f + 0.6f * load) + _hissBp.Process(noise) * 0.03f * load) * p.Turbo * _spool
                                  + _sighBp.Process(noise) * 0.12f * p.Turbo * _sighEnv;
                        L += t; R += t;
                    }
                    // A Roots blower turns twice as fast as the crank with three-lobe rotors: its whine is 12 times the crank.
                    if (p.Blower > 0f)
                    {
                        _blowerPh += _rpm / 60f * 12f * dtS; _blowerPh -= (float)Math.Floor(_blowerPh);
                        float b = (Dsp.Sine(_blowerPh) + 0.4f * Dsp.Sine(_blowerPh * 2f)) * 0.03f * p.Blower * (0.3f + 0.7f * load) * (0.3f + rpm01);
                        L += b; R += b;
                    }
                    // The starter: its motor whines through the pinion, labouring on each compression, and overruns
                    // for a moment as the engine catches.
                    if (crank || _sinceCatch < 0.15f)
                    {
                        float st = crank ? 1f : 1.3f;
                        if (!crank && _sinceCatch > 0.07f) _starterEnv *= starterDecay;
                        _starterPh += p.StarterHz * st * (rpmInst / Math.Max(1f, p.CrankRpm)) * dtS; _starterPh -= (float)Math.Floor(_starterPh);
                        float s = (Dsp.Sine(_starterPh) * 0.6f + Dsp.Sine(_starterPh * 2f) * 0.3f + Dsp.Sine(_starterPh * 3f) * 0.15f) * (0.5f + 0.5f * comp)
                                  + _grindBp.Process(noise) * 0.2f;
                        s *= 0.22f * _starterEnv;
                        L += s; R += s;
                    }
                    if (_rattleEnv > 1e-4f) { float rt = _rattleBp.Process(_rng.Signed()) * _rattleEnv * 0.5f; L += rt; R += rt; }
                }

                // The starter solenoid's clunk (the contactors', for the electric).
                if (_clunkEnv > 1e-4f)
                {
                    _clunkEnv *= clunkDecay;
                    _clunkPh += 70f * dtS; _clunkPh -= (float)Math.Floor(_clunkPh);
                    float c = (_clunkLp.Process(noise) * 3f + Dsp.Sine(_clunkPh)) * _clunkEnv * 0.35f;
                    L += c; R += c;
                }
                // Boost: the nitrous hiss over a working engine.
                if (_boost > 0.01f) { float h = _boostBp.Process(noise) * 0.07f * _boost; L += h; R += h; }

                // DC blockers.
                float yl = L - _dcXL + 0.995f * _dcYL; _dcXL = L; _dcYL = yl;
                float yr = R - _dcXR + 0.995f * _dcYR; _dcXR = R; _dcYR = yr;
                float g = p.Gain * _active * vol * (p.Electric ? 1f : 0.6f + 0.4f * rpm01);
                float ol = Dsp.Limit(yl * g), or = Dsp.Limit(yr * g);
                int at = f * channels;
                if (spatial)
                {
                    float m = (ol + or) * 0.5f;
                    for (int c = 0; c < channels; c++) data[at + c] *= m;
                }
                else if (channels == 1) data[at] = (ol + or) * 0.5f;
                else
                {
                    data[at] = ol;
                    data[at + 1] = or;
                    for (int c = 2; c < channels; c++) data[at + c] = (ol + or) * 0.5f;
                }
            }
        }

        // A pipe: what comes back from its open end, a pipe-length later, inverted and dulled, adds to what goes in.
        private float Pipe(int b, float x, float delay, float fb, float dampK)
        {
            var buf = _pipe[b];
            float rp = _w - delay;
            if (rp < 0f) rp += PipeLen;
            int i0 = (int)rp;
            float fr = rp - i0;
            float back = buf[i0 & (PipeLen - 1)] * (1f - fr) + buf[(i0 + 1) & (PipeLen - 1)] * fr;
            _damp[b] += dampK * (back - _damp[b]);
            float y = x - fb * _damp[b];
            buf[_w] = y;
            return y;
        }
    }
}
