using System.Collections.Generic;
using OneLastDrive.Core;
using UnityEngine;

namespace OneLastDrive.Game
{
    /// <summary>
    /// The hand-drawn HUD that lives on the car: the real dashboard needles, a comic sketch of the
    /// car showing its five parts, the Rush meter, June's speech balloons and calls, dialogue
    /// choices, narration captions, a route strip, and lettered sound effects in the world.
    /// Leisure drives get a minimal version: fuel, radio, the camera viewfinder.
    /// </summary>
    public sealed class Hud
    {
        private struct FloatWord { public Vector3 World; public string Text; public float Age, Life, Size, Angle; public Color Color; public bool Screen; public Vector2 ScreenPos; }
        private struct ToastMsg { public string Text; public float Age, Life; public Color Color; }

        private readonly List<FloatWord> _words = new List<FloatWord>();
        private readonly List<ToastMsg> _toasts = new List<ToastMsg>();
        private string _prompt;
        private float _promptAge, _promptLife;
        private string _radioName;
        private float _radioAge = 99f;
        private float _damageFlash;
        private CarPart _flashPart;
        private float _momentAge = 99f;
        private string _momentWord;
        private int _momentKind;
        private float _rushPulse;
        private float _photoFlash;
        private string _speakerLine;
        private Speaker _speaker;
        private float _lineAge;

        public InputRouter Input;
        public Camera Cam;
        public bool Minimal;   // leisure drives
        public float MomentTimeLeft => Mathf.Max(0f, 0.55f - _momentAge);

        // ------------------------------------------------------------ events in

        public void OnEvent(in SimEvent e, LevelSim sim)
        {
            switch (e.Type)
            {
                case SimEventType.ZombieKilled:
                case SimEventType.ZombieShaken:
                    if (e.Text != null && Random.value < 0.55f) Word(e.Position + new System.Numerics.Vector3(0, 1.6f, 0), e.Text, 44 + Mathf.Clamp(e.Value, 0, 40), new Color(0.95f, 0.85f, 0.3f));
                    break;
                case SimEventType.CarImpact:
                case SimEventType.BruteStopped:
                case SimEventType.BruteSmashed:
                case SimEventType.GangWrecked:
                case SimEventType.Pit:
                case SimEventType.BloaterExploded:
                case SimEventType.ObstacleBroken:
                case SimEventType.BossWeakPointHit:
                case SimEventType.BossWeakPointDestroyed:
                case SimEventType.Harpooned:
                case SimEventType.BossHooked:
                case SimEventType.Landed:
                    if (e.Text != null) Word(e.Position + new System.Numerics.Vector3(0, 1.8f, 0), e.Text, 56 + Mathf.Clamp(e.Value * 1.2f, 0, 50), e.Type == SimEventType.BloaterExploded ? new Color(0.6f, 0.85f, 0.3f) : new Color(1f, 0.55f, 0.2f));
                    break;
                case SimEventType.GearUsed:
                    if (e.Text != null && e.Text != "select") Word(e.Position + new System.Numerics.Vector3(0, 1.2f, 0), e.Text, 46, new Color(0.6f, 0.85f, 1f));
                    break;
                case SimEventType.PickupCollected:
                    Toast(e.Text, new Color(0.95f, 0.85f, 0.35f));
                    break;
                case SimEventType.PickupSpotted:
                    break;
                case SimEventType.PartDamaged:
                    _damageFlash = 1f;
                    _flashPart = (CarPart)e.Index;
                    break;
                case SimEventType.PartCritical:
                    Toast(e.Text.ToUpperInvariant() + " CRITICAL", ComicGui.Red);
                    break;
                case SimEventType.FuelLow:
                    Toast("FUEL LOW", ComicGui.Red);
                    break;
                case SimEventType.QuickFix:
                    Toast("June patched the " + e.Text.ToLowerInvariant(), ComicGui.Green);
                    break;
                case SimEventType.Prompt:
                    _prompt = Glyphs(e.Text);
                    _promptAge = 0f;
                    _promptLife = Mathf.Max(2f, e.Value);
                    break;
                case SimEventType.Checkpoint:
                    Toast("CHECKPOINT: " + e.Text, Color.white);
                    break;
                case SimEventType.BondUp:
                    Toast("NEW: " + e.Text, new Color(1f, 0.7f, 0.75f));
                    break;
                case SimEventType.RadioChanged:
                    _radioName = e.Text;
                    _radioAge = 0f;
                    break;
                case SimEventType.PhotoTaken:
                    if (e.Text != null) { _photoFlash = 1f; Toast("PHOTO: " + e.Text, Color.white); }
                    break;
                case SimEventType.ComicMoment:
                    _momentAge = 0f;
                    _momentWord = e.Text;
                    _momentKind = e.Index;
                    break;
                case SimEventType.RushFull:
                    _rushPulse = 1f;
                    break;
                case SimEventType.OverlookAvailable:
                    Toast("Pull over and stop: " + e.Text, ComicGui.Caption);
                    break;
                case SimEventType.SalvageAvailable:
                    Toast("An abandoned " + e.Text, ComicGui.Caption);
                    break;
                case SimEventType.Line:
                    _speakerLine = e.Text;
                    _speaker = (Speaker)e.Index;
                    _lineAge = 0f;
                    break;
            }
        }

        private void Word(System.Numerics.Vector3 world, string text, float size, Color color)
        {
            if (_words.Count > 14) _words.RemoveAt(0);
            _words.Add(new FloatWord { World = Conv.V(world), Text = text, Size = size, Life = 0.9f, Angle = Random.Range(-14f, 14f), Color = color });
        }

        private void Toast(string text, Color color)
        {
            if (string.IsNullOrEmpty(text)) return;
            if (_toasts.Count > 4) _toasts.RemoveAt(0);
            _toasts.Add(new ToastMsg { Text = text, Life = 2.6f, Color = color });
        }

        /// <summary>Replaces {ACCEL}-style tokens with the right glyph for the current controls.</summary>
        public string Glyphs(string s)
        {
            if (s == null) return null;
            bool touch = Input != null && Input.TouchUi;
            bool pad = UnityEngine.Input.GetJoystickNames().Length > 0 && System.Array.Exists(UnityEngine.Input.GetJoystickNames(), n => !string.IsNullOrEmpty(n));
            string Map(string kb, string gp, string tc) => touch ? tc : (pad ? gp : kb);
            return s.Replace("{ACCEL}", Map("W", "RT", "GAS"))
                    .Replace("{STEER}", Map("A / D", "the left stick", "the arrows"))
                    .Replace("{BOOST}", Map("SHIFT", "A", "BOOST"))
                    .Replace("{HANDBRAKE}", Map("SPACE", "B", "the handbrake"))
                    .Replace("{GEAR}", Map("E", "X", "GEAR"))
                    .Replace("{PHOTO}", Map("C", "BACK", "the camera button"))
                    .Replace("{RADIO}", Map("T", "Y", "RADIO"));
        }

        public void Tick(float dt)
        {
            for (int i = _words.Count - 1; i >= 0; i--)
            {
                var w = _words[i];
                w.Age += dt;
                _words[i] = w;
                if (w.Age > w.Life) _words.RemoveAt(i);
            }
            for (int i = _toasts.Count - 1; i >= 0; i--)
            {
                var t = _toasts[i];
                t.Age += dt;
                _toasts[i] = t;
                if (t.Age > t.Life) _toasts.RemoveAt(i);
            }
            _promptAge += dt;
            _radioAge += dt;
            _damageFlash = Mathf.MoveTowards(_damageFlash, 0f, dt * 2.5f);
            _momentAge += Time.unscaledDeltaTime;
            _rushPulse = Mathf.MoveTowards(_rushPulse, 0f, dt);
            _photoFlash = Mathf.MoveTowards(_photoFlash, 0f, dt * 3f);
            _lineAge += dt;
        }

        // ------------------------------------------------------------ drawing

        public void Draw(LevelSim sim)
        {
            ComicGui.Begin();
            float W = ComicGui.Width, H = ComicGui.Height;

            DrawWords();
            if (_photoFlash > 0f) ComicGui.Rect(new Rect(0, 0, W, H), new Color(1f, 1f, 1f, _photoFlash * 0.8f));
            DrawMoment(W, H);

            if (!Minimal)
            {
                DrawDashboard(sim, 30f, H - 300f);
                DrawCarSketch(sim, 330f, H - 290f);
                DrawRush(sim, 30f, H - 360f);
                DrawInventory(sim, 30f, 30f);
                DrawBoss(sim, W);
            }
            else
            {
                DrawLeisure(sim, W, H);
            }
            DrawRoute(sim, W);
            DrawJune(sim, W);
            DrawDialogue(sim, W, H);
            DrawPrompt(W);
            if (sim.NearbyFind != null && sim.Outcome == LevelOutcome.Running)
                ComicGui.CaptionBox(new Rect(W * 0.5f - 330f, H - 300f, 660f, 64f), Glyphs("{GEAR}: pop the hood on the " + sim.NearbyFind.Spec.DisplayName), 26);
            DrawToasts(W, H);
            if (Input != null && Input.TouchUi) DrawTouch(sim, W, H);
            else if (Input != null) Input.Buttons.Clear();
        }

        private void DrawWords()
        {
            foreach (var w in _words)
            {
                if (!ComicGui.WorldToGui(Cam, w.World, out var p)) continue;
                float t = w.Age / w.Life;
                float pop = t < 0.15f ? Mathf.Lerp(0.4f, 1.15f, t / 0.15f) : Mathf.Lerp(1.15f, 1f, (t - 0.15f) / 0.85f);
                var c = w.Color;
                c.a = 1f - Mathf.SmoothStep(0.7f, 1f, t);
                ComicGui.Lettering(p + new Vector2(0f, -t * 30f), w.Text, Mathf.RoundToInt(w.Size * pop), c, w.Angle, 4f, new Color(ComicGui.Ink.r, ComicGui.Ink.g, ComicGui.Ink.b, c.a));
            }
        }

        private void DrawMoment(float W, float H)
        {
            if (_momentAge > 0.7f || _momentWord == null) return;
            float t = _momentAge / 0.7f;
            float a = 1f - Mathf.SmoothStep(0.75f, 1f, t);
            // Split-panel gutters cut across the frozen frame.
            Color gutter = new Color(ComicGui.Paper.r, ComicGui.Paper.g, ComicGui.Paper.b, a);
            Color ink = new Color(ComicGui.Ink.r, ComicGui.Ink.g, ComicGui.Ink.b, a);
            ComicGui.Line(new Vector2(W * 0.38f, -20), new Vector2(W * 0.3f, H + 20), 34f, ink);
            ComicGui.Line(new Vector2(W * 0.38f, -20), new Vector2(W * 0.3f, H + 20), 22f, gutter);
            if (_momentKind != (int)ComicMoment.Photo)
            {
                ComicGui.Line(new Vector2(W * 0.3f, H * 0.62f), new Vector2(W + 20, H * 0.5f), 34f, ink);
                ComicGui.Line(new Vector2(W * 0.3f, H * 0.62f), new Vector2(W + 20, H * 0.5f), 22f, gutter);
            }
            ComicGui.Rect(new Rect(0, 0, W, 16), ink);
            ComicGui.Rect(new Rect(0, H - 16, W, 16), ink);
            float size = Mathf.Lerp(70f, 130f, Mathf.Min(1f, t * 4f));
            ComicGui.Lettering(new Vector2(W * 0.66f, H * 0.3f), _momentWord, Mathf.RoundToInt(size), new Color(1f, 0.82f, 0.2f, a), -8f, 7f, ink);
        }

        private static readonly string[] SpeedTicks = { "0", "60", "120", "180", "240" };
        private static readonly string[] FuelTicks = { "E", "", "F" };

        private void DrawDashboard(LevelSim sim, float x, float y)
        {
            var p = sim.Player;
            ComicGui.Dial(new Rect(x, y, 270, 270), p.SpeedKmh / 240f, "KM/H", SpeedTicks, ComicGui.Paper, ComicGui.Red);
            float fuel = sim.Run.Fuel / Mathf.Max(1f, sim.Spec.FuelCapacity);
            ComicGui.Dial(new Rect(x + 175, y + 160, 120, 120), fuel, sim.Spec.Electric ? "CHG" : "FUEL", FuelTicks, fuel < 0.22f ? new Color(1f, 0.75f, 0.7f) : ComicGui.Paper, ComicGui.Ink);
        }

        private void DrawCarSketch(LevelSim sim, float x, float y)
        {
            var d = sim.Damage;
            var r = new Rect(x, y, 120, 230);
            ComicGui.PaperPanel(new Rect(r.x - 14, r.y - 14, r.width + 28, r.height + 28), 4f);
            Color Health(CarPart part)
            {
                float v = d.Get(part);
                Color c = v > 0.6f ? Color.Lerp(ComicGui.Caption, ComicGui.Green, (v - 0.6f) / 0.4f) : Color.Lerp(ComicGui.Red, ComicGui.Caption, v / 0.6f);
                if (_damageFlash > 0f && _flashPart == part && Mathf.Repeat(Time.time * 10f, 1f) > 0.5f) c = Color.white;
                return c;
            }
            // Armor: the body shell.
            ComicGui.RoundRect(new Rect(r.x + 14, r.y + 6, r.width - 28, r.height - 12), ComicGui.Ink);
            ComicGui.RoundRect(new Rect(r.x + 19, r.y + 11, r.width - 38, r.height - 22), Health(CarPart.Armor));
            // Engine under the hood, glass and lights, fuel tank at the back.
            ComicGui.Rect(new Rect(r.x + 30, r.y + 20, r.width - 60, 52), ComicGui.Ink);
            ComicGui.Rect(new Rect(r.x + 33, r.y + 23, r.width - 66, 46), Health(CarPart.Engine));
            ComicGui.Rect(new Rect(r.x + 30, r.y + 80, r.width - 60, 26), ComicGui.Ink);
            ComicGui.Rect(new Rect(r.x + 33, r.y + 83, r.width - 66, 20), Health(CarPart.Lights));
            ComicGui.Rect(new Rect(r.x + 36, r.y + 170, r.width - 72, 40), ComicGui.Ink);
            ComicGui.Rect(new Rect(r.x + 39, r.y + 173, r.width - 78, 34), Health(CarPart.FuelTank));
            // Four tyres.
            foreach (var w in new[] { new Vector2(r.x + 2, r.y + 28), new Vector2(r.xMax - 18, r.y + 28), new Vector2(r.x + 2, r.y + 160), new Vector2(r.xMax - 18, r.y + 160) })
            {
                ComicGui.Rect(new Rect(w.x, w.y, 16, 42), ComicGui.Ink);
                ComicGui.Rect(new Rect(w.x + 3, w.y + 3, 10, 36), Health(CarPart.Tires));
            }
            if (d.EngineSmoking)
                ComicGui.Lettering(new Vector2(r.center.x, r.y - 26), d.EngineOnFire ? "FIRE!" : "SMOKE", 30, d.EngineOnFire ? ComicGui.Red : Color.gray, -6f, 3f);
            if (sim.QuickFixAvailable && June.CanQuickFix(sim.Run.Bond))
                GUI.Label(new Rect(r.x - 10, r.yMax + 14, 160, 30), "June fix ready (F)", ComicGui.Style(false, 20, ComicGui.Ink));
        }

        private void DrawRush(LevelSim sim, float x, float y)
        {
            float pulse = _rushPulse > 0f || sim.Rush >= 0.999f ? (0.5f + 0.5f * Mathf.Sin(Time.time * 12f)) : 0f;
            var r = new Rect(x + 90, y, 300, 30);
            ComicGui.Bar(r, sim.Rush, Color.Lerp(new Color(1f, 0.5f, 0.15f), new Color(1f, 0.9f, 0.3f), pulse), new Color(0.25f, 0.2f, 0.22f));
            ComicGui.Halftone(new Rect(r.x, r.y, r.width * sim.Rush, r.height), new Color(1f, 1f, 1f, 0.25f), 10f);
            ComicGui.Lettering(new Vector2(x + 44, y + 15), "RUSH", 40, new Color(1f, 0.6f, 0.2f), -6f, 3f);
            if (sim.Player.Boosting) ComicGui.Lettering(new Vector2(r.xMax + 70, y + 12), "VRRRM!", 44, new Color(1f, 0.85f, 0.3f), 6f, 3f);
        }

        private void DrawInventory(LevelSim sim, float x, float y)
        {
            var r = new Rect(x, y, 380, 128);
            ComicGui.PaperPanel(r, 4f);
            var big = ComicGui.Style(true, 38, ComicGui.Ink);
            var small = ComicGui.Style(false, 22, ComicGui.Ink);
            GUI.Label(new Rect(x + 18, y + 8, 200, 44), "SCRAP " + sim.Run.Scrap, big);
            string parts = "";
            if (sim.Run.Batteries > 0) parts += "Battery x" + sim.Run.Batteries + "  ";
            if (sim.Run.SpareTires > 0) parts += "Tire x" + sim.Run.SpareTires + "  ";
            if (sim.Run.FuelLines > 0) parts += "Fuel line x" + sim.Run.FuelLines;
            GUI.Label(new Rect(x + 200, y + 14, 170, 40), parts, ComicGui.Style(false, 18, ComicGui.Ink, TextAnchor.MiddleLeft, true));
            string gear = sim.SelectedGear == GearKind.None ? "No gear" : GearName(sim.SelectedGear) + (sim.SelectedGear == GearKind.Harpoon ? (sim.HarpoonCooldown > 0 ? "  (reloading)" : "  ready") : "  x" + (sim.GearCharges.TryGetValue(sim.SelectedGear, out int n) ? n : 0));
            GUI.Label(new Rect(x + 18, y + 58, 360, 30), "GEAR: " + gear, small);
            GUI.Label(new Rect(x + 18, y + 88, 360, 30), sim.SectionName != "" ? "Section: " + sim.SectionName : sim.Def.Location, small);
        }

        public static string GearName(GearKind k)
        {
            switch (k)
            {
                case GearKind.OilSlick: return "Oil slick";
                case GearKind.Caltrops: return "Caltrops";
                case GearKind.SmokeScreen: return "Smoke";
                case GearKind.Harpoon: return "Harpoon";
                default: return "None";
            }
        }

        private void DrawBoss(LevelSim sim, float W)
        {
            var b = sim.Boss;
            if (b == null || b.Removed || b.Defeated) return;
            var r = new Rect(W * 0.5f - 300f, 112f, 600f, 92f);
            ComicGui.Panel(r, new Color(0.25f, 0.12f, 0.1f), 4f);
            ComicGui.Lettering(new Vector2(r.center.x, r.y + 22), b.Def.Name.ToUpperInvariant(), 36, new Color(1f, 0.6f, 0.25f), 0f, 3f);
            ComicGui.Bar(new Rect(r.x + 20, r.y + 52, 170, 18), b.TankL / b.Def.TankHp, new Color(1f, 0.7f, 0.2f), new Color(0.15f, 0.1f, 0.1f));
            ComicGui.Bar(new Rect(r.x + 215, r.y + 52, 170, 18), b.Winch / b.Def.WinchHp, new Color(0.7f, 0.8f, 0.9f), new Color(0.15f, 0.1f, 0.1f));
            ComicGui.Bar(new Rect(r.x + 410, r.y + 52, 170, 18), b.TankR / b.Def.TankHp, new Color(1f, 0.7f, 0.2f), new Color(0.15f, 0.1f, 0.1f));
            var s = ComicGui.Style(false, 16, Color.white, TextAnchor.MiddleCenter);
            GUI.Label(new Rect(r.x + 20, r.y + 70, 170, 20), "LEFT TANK", s);
            GUI.Label(new Rect(r.x + 215, r.y + 70, 170, 20), b.HookDisabled ? "HOOK DOWN" : "WINCH", s);
            GUI.Label(new Rect(r.x + 410, r.y + 70, 170, 20), "RIGHT TANK", s);
        }

        private void DrawRoute(LevelSim sim, float W)
        {
            var r = new Rect(W * 0.5f - 320f, 34f, 640f, 34f);
            ComicGui.Rect(new Rect(r.x, r.center.y - 3, r.width, 6), ComicGui.Ink);
            float end = Mathf.Max(1f, sim.Def.EndMainS);
            foreach (var cp in sim.Def.Checkpoints)
            {
                float x = r.x + r.width * Mathf.Clamp01(cp.MainS / end);
                ComicGui.Rect(new Rect(x - 3, r.y + 4, 6, 26), ComicGui.Ink);
            }
            for (int i = 1; i < sim.Track.Paths.Count; i++)
            {
                var det = sim.Track.Paths[i];
                float a = r.x + r.width * Mathf.Clamp01(det.JoinMainS / end), b = r.x + r.width * Mathf.Clamp01(det.LeaveMainS / end);
                ComicGui.Rect(new Rect(a, r.y - 2, b - a, 6), new Color(0.6f, 0.5f, 0.3f));
            }
            if (sim.Def.Boss != null)
            {
                float x = r.x + r.width * Mathf.Clamp01(sim.Def.Boss.TriggerMainS / end);
                ComicGui.Lettering(new Vector2(x, r.y - 6), "!", 30, ComicGui.Red, 0f, 2f);
            }
            float px = r.x + r.width * sim.Progress01;
            ComicGui.Circle(new Rect(px - 13, r.center.y - 13, 26, 26), ComicGui.Ink);
            ComicGui.Circle(new Rect(px - 9, r.center.y - 9, 18, 18), ComicGui.Red);
            GUI.Label(new Rect(r.xMax + 12, r.y, 260, 34), sim.Def.SafeStopName ?? "", ComicGui.Style(true, 26, Color.white));
        }

        private void DrawJune(LevelSim sim, float W)
        {
            // June's portrait: yellow raincoat, a big puff of curly hair.
            var r = new Rect(W - 170f, 26f, 140f, 140f);
            ComicGui.Circle(new Rect(r.x - 6, r.y - 6, r.width + 12, r.height + 12), ComicGui.Ink);
            ComicGui.Circle(r, new Color(0.55f, 0.75f, 0.85f));
            ComicGui.Circle(new Rect(r.x + 22, r.y + 8, 96, 84), new Color(0.15f, 0.1f, 0.08f));
            ComicGui.Circle(new Rect(r.x + 38, r.y + 34, 64, 70), new Color(0.48f, 0.3f, 0.2f));
            ComicGui.Circle(new Rect(r.x + 14, r.y + 96, 112, 70), new Color(1f, 0.82f, 0.2f));
            ComicGui.Circle(new Rect(r.x + 52, r.y + 58, 9, 11), ComicGui.Ink);
            ComicGui.Circle(new Rect(r.x + 79, r.y + 58, 9, 11), ComicGui.Ink);
            // Abilities she has unlocked (Bond itself stays hidden).
            float bond = sim.Run.Bond;
            string[] icons = { "EYES", "FUEL", "FIX", "FLARE" };
            for (int i = 0; i < icons.Length; i++)
            {
                bool on = bond >= June.Thresholds[i];
                var ir = new Rect(r.x - 6 + i * 38, r.yMax + 8, 34, 22);
                ComicGui.Rect(ir, on ? ComicGui.Caption : new Color(0.3f, 0.28f, 0.3f, 0.6f));
                GUI.Label(ir, icons[i], ComicGui.Style(false, 12, on ? ComicGui.Ink : Color.gray, TextAnchor.MiddleCenter));
            }
        }

        private void DrawDialogue(LevelSim sim, float W, float H)
        {
            var dlg = sim.Dialogue;
            DialogueLine line = dlg.CurrentLine ?? dlg.Bark;
            if (line == null) return;
            string text = line.Text;
            float width = Mathf.Min(620f, 140f + text.Length * 11f);
            int size = 28;
            float h = ComicGui.BalloonHeight(text, width, size);
            switch (line.Who)
            {
                case Speaker.June:
                    ComicGui.Balloon(new Rect(W - 210f - width, 40f, width, h), text, new Vector2(W - 170f, 90f), size, Color.white, text.EndsWith("!"));
                    break;
                case Speaker.Cal:
                    ComicGui.Balloon(new Rect(W * 0.5f - width * 0.5f - 200f, H - 230f - h, width, h), text, new Vector2(W * 0.5f - 120f, H - 150f), size);
                    break;
                case Speaker.Narrator:
                    ComicGui.CaptionBox(new Rect(W * 0.5f - width * 0.5f, 96f, width, h), text, 26);
                    break;
                default:
                {
                    // Radio voices: a boxed transmission with the speaker's name.
                    var r = new Rect(W * 0.5f - width * 0.5f, H - 260f - h, width, h + 10f);
                    ComicGui.Panel(r, new Color(0.85f, 0.92f, 0.95f), 4f);
                    string who = line.Who == Speaker.Kessler ? "DR. KESSLER (RADIO)" : (line.Who == Speaker.Saint ? "RUST SAINT (CB)" : "RADIO");
                    GUI.Label(new Rect(r.x + 14, r.y - 32, 400, 30), who, ComicGui.Style(true, 26, Color.white));
                    GUI.Label(new Rect(r.x + 16, r.y + 6, r.width - 32, r.height - 12), text, ComicGui.Style(false, size, ComicGui.Ink, TextAnchor.MiddleCenter, true));
                    break;
                }
            }

            if (dlg.AwaitingChoice)
            {
                var choices = line.Choices;
                float bw = Mathf.Min(560f, (W - 200f) / choices.Count - 30f);
                float total = choices.Count * (bw + 30f) - 30f;
                float x0 = W * 0.5f - total * 0.5f;
                float y = H - 170f;
                ComicGui.Bar(new Rect(W * 0.5f - 200f, y - 28f, 400f, 10f), 1f - dlg.LineTime / DialogueRunner.ChoiceTimeout, ComicGui.Caption, new Color(0.2f, 0.2f, 0.2f));
                for (int i = 0; i < choices.Count; i++)
                {
                    var br = new Rect(x0 + i * (bw + 30f), y, bw, 96f);
                    ComicGui.Panel(br, ComicGui.Paper, 4f);
                    GUI.Label(new Rect(br.x + 10, br.y + 4, 40, 40), (i + 1).ToString(), ComicGui.Style(true, 36, ComicGui.Red));
                    GUI.Label(new Rect(br.x + 46, br.y + 6, br.width - 56, br.height - 12), choices[i].Text, ComicGui.Style(false, 24, ComicGui.Ink, TextAnchor.MiddleLeft, true));
                    if (GUI.Button(br, GUIContent.none, GUIStyle.none)) Input?.Choose(i);
                }
            }
        }

        private void DrawPrompt(float W)
        {
            if (_prompt == null || _promptAge > _promptLife) return;
            float a = Mathf.Clamp01((_promptLife - _promptAge) * 3f);
            var old = GUI.color;
            GUI.color = new Color(1f, 1f, 1f, a);
            float width = Mathf.Min(900f, 200f + _prompt.Length * 12f);
            ComicGui.CaptionBox(new Rect(W * 0.5f - width * 0.5f, 214f, width, 64f), _prompt, 26);
            GUI.color = old;
        }

        private void DrawToasts(float W, float H)
        {
            for (int i = 0; i < _toasts.Count; i++)
            {
                var t = _toasts[i];
                float a = Mathf.Clamp01((t.Life - t.Age) * 2f) * Mathf.Clamp01(t.Age * 6f);
                var c = t.Color;
                c.a = a;
                ComicGui.Lettering(new Vector2(W * 0.5f, H * 0.5f - 120f - i * 50f - t.Age * 14f), t.Text, 40, c, 0f, 3f, new Color(ComicGui.Ink.r, ComicGui.Ink.g, ComicGui.Ink.b, a));
            }
        }

        private void DrawLeisure(LevelSim sim, float W, float H)
        {
            float fuel = sim.Run.Fuel / Mathf.Max(1f, sim.Spec.FuelCapacity);
            ComicGui.Dial(new Rect(30, H - 170, 140, 140), fuel, "FUEL", FuelTicks, ComicGui.Paper, ComicGui.Ink);
            GUI.Label(new Rect(190, H - 80, 400, 40), "Photos " + sim.Run.Photos.Count + "/" + sim.Def.Landmarks.Count, ComicGui.Style(true, 34, Color.white));
            if (_radioName != null && _radioAge < 4f)
                ComicGui.CaptionBox(new Rect(W * 0.5f - 220f, H - 120f, 440f, 60f), "RADIO: " + _radioName, 26);
            if (sim.LandmarkInView != null)
            {
                // Viewfinder corners and a hint.
                float m = 60f, l = 70f, w = 8f;
                Color c = new Color(1f, 1f, 1f, 0.85f);
                ComicGui.Rect(new Rect(m, m, l, w), c); ComicGui.Rect(new Rect(m, m, w, l), c);
                ComicGui.Rect(new Rect(W - m - l, m, l, w), c); ComicGui.Rect(new Rect(W - m - w, m, w, l), c);
                ComicGui.Rect(new Rect(m, H - m - w, l, w), c); ComicGui.Rect(new Rect(m, H - m - l, w, l), c);
                ComicGui.Rect(new Rect(W - m - l, H - m - w, l, w), c); ComicGui.Rect(new Rect(W - m - w, H - m - l, w, l), c);
                ComicGui.CaptionBox(new Rect(W * 0.5f - 280f, H - 200f, 560f, 60f), Glyphs("{PHOTO}: photograph " + sim.LandmarkInView.Name), 26);
            }
            if (sim.HoldingAtOverlook)
                GUI.Label(new Rect(W - 520f, H - 70f, 500f, 40f), Glyphs("Hold {ACCEL} to drive on"), ComicGui.Style(false, 22, Color.white, TextAnchor.MiddleRight));
        }

        private void DrawTouch(LevelSim sim, float W, float H)
        {
            var b = Input.Buttons;
            b.Clear();
            float s = ComicGui.Scale;
            void Btn(TouchButton id, Rect r, string label, bool show = true)
            {
                if (!show) return;
                bool held = Input.Held.Contains(id);
                ComicGui.Panel(r, held ? ComicGui.Caption : new Color(1f, 1f, 1f, 0.55f), 4f);
                GUI.Label(r, label, ComicGui.Style(true, 30, ComicGui.Ink, TextAnchor.MiddleCenter));
                b[id] = new Rect(r.x * s, r.y * s, r.width * s, r.height * s);
            }
            if (!Input.TiltSteering)
            {
                Btn(TouchButton.Left, new Rect(40, H - 230, 170, 190), "<");
                Btn(TouchButton.Right, new Rect(230, H - 230, 170, 190), ">");
            }
            Btn(TouchButton.Gas, new Rect(W - 210, H - 300, 170, 260), "GAS");
            Btn(TouchButton.Brake, new Rect(W - 400, H - 200, 170, 160), "BRAKE");
            Btn(TouchButton.Pause, new Rect(W * 0.5f + 360f, 24f, 90, 60), "II");
            if (!Minimal)
            {
                Btn(TouchButton.Boost, new Rect(W - 400, H - 380, 170, 160), "BOOST");
                Btn(TouchButton.Handbrake, new Rect(W - 590, H - 200, 170, 160), "DRIFT");
                Btn(TouchButton.Gear, new Rect(W - 590, H - 380, 170, 160), sim.NearbyFind != null ? "HOOD" : "GEAR", sim.SelectedGear != GearKind.None || sim.NearbyFind != null);
                Btn(TouchButton.QuickFix, new Rect(W - 210, 210, 170, 100), "FIX", June.CanQuickFix(sim.Run.Bond));
                Btn(TouchButton.Flare, new Rect(W - 210, 330, 170, 100), "FLARE", June.CanFlare(sim.Run.Bond));
            }
            else
            {
                Btn(TouchButton.Photo, new Rect(W - 400, H - 380, 170, 160), "PHOTO");
                Btn(TouchButton.Radio, new Rect(W - 590, H - 200, 170, 160), "RADIO");
            }
        }
    }
}
