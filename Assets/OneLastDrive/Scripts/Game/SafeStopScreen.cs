using System.Collections.Generic;
using OneLastDrive.Core;
using OneLastDrive.Game.Audio;
using UnityEngine;

namespace OneLastDrive.Game
{
    /// <summary>
    /// A safe stop between stretches of road: spend scrap on repairs and upgrades, buy fuel and
    /// parts, and walk the salvage lot. Popping a hood is the Salvage Check: the verdict lands as a
    /// comic panel, with a slow reveal when a rare car turns out to run.
    /// </summary>
    public sealed class SafeStopScreen
    {
        private enum Tab { Repair, Upgrades, Lot, Supplies }

        private readonly SafeStop _stop;
        private readonly RunState _run;
        private readonly DriveSession _stage;
        private Tab _tab = Tab.Repair;
        private Vector2 _scroll;
        private string _message;
        private float _messageAge = 99f;
        private SalvageFind _reveal;
        private float _revealAge;
        private readonly List<VehicleView> _lotViews = new List<VehicleView>();

        public bool Done { get; private set; }
        public bool VehicleChanged { get; private set; }

        public SafeStopScreen(SafeStop stop, RunState run, DriveSession stage)
        {
            _stop = stop;
            _run = run;
            _stage = stage;
            SpawnLot();
        }

        private void SpawnLot()
        {
            if (_stage == null) return;
            var t = _stage.PlayerView.transform;
            for (int i = 0; i < _stop.Lot.Count; i++)
            {
                var f = _stop.Lot[i];
                var v = VehicleView.Create(f.Spec, t.parent, Color.Lerp(Palette.Hex(f.Spec.PaintHex), new Color(0.55f, 0.5f, 0.45f), 0.35f));
                Vector3 pos = t.position + t.right * (6f + i * 3.6f) + t.forward * (4f - i * 2f);
                v.PoseRaw(pos, t.eulerAngles.y - 25f, new VehicleBody(f.Spec), 0f);
                v.ShowDamage(f.Damage);
                _lotViews.Add(v);
            }
        }

        public void Dispose()
        {
            foreach (var v in _lotViews) if (v != null) Object.Destroy(v.gameObject);
            _lotViews.Clear();
        }

        private void Say(string m) { _message = m; _messageAge = 0f; }

        public void Update(float dt)
        {
            _messageAge += dt;
            _revealAge += dt;
        }

        public void Draw()
        {
            ComicGui.Begin();
            float W = ComicGui.Width, H = ComicGui.Height;
            var a = AudioDirector.Instance;

            ComicGui.Lettering(new Vector2(380f, 70f), _stop.Name.ToUpperInvariant(), 64, ComicGui.Caption, -3f, 5f);
            GUI.Label(new Rect(60f, 120f, 680f, 70f), _stop.Blurb, ComicGui.Style(false, 22, Color.white, TextAnchor.UpperLeft, true));

            var panel = new Rect(W - 860f, 40f, 820f, H - 80f);
            ComicGui.PaperPanel(panel, 6f);
            var big = ComicGui.Style(true, 40, ComicGui.Ink);
            GUI.Label(new Rect(panel.x + 30f, panel.y + 16f, 400f, 50f), "SCRAP  " + _run.Scrap, big);
            GUI.Label(new Rect(panel.x + 330f, panel.y + 16f, 470f, 50f), "Fuel " + Mathf.RoundToInt(_run.Fuel) + "/" + Mathf.RoundToInt(_run.Spec.FuelCapacity) + "   " + _run.Spec.DisplayName, ComicGui.Style(false, 22, ComicGui.Ink, TextAnchor.MiddleRight));

            string[] names = { "REPAIR", "UPGRADES", "SALVAGE LOT", "SUPPLIES" };
            for (int i = 0; i < names.Length; i++)
                if (ComicGui.Button(new Rect(panel.x + 30f + i * 196f, panel.y + 80f, 180f, 56f), names[i], (int)_tab == i, 26)) { _tab = (Tab)i; a?.Sfx(SfxKind.UiMove); }

            var body = new Rect(panel.x + 30f, panel.y + 160f, panel.width - 60f, panel.height - 260f);
            switch (_tab)
            {
                case Tab.Repair: DrawRepair(body); break;
                case Tab.Upgrades: DrawUpgrades(body); break;
                case Tab.Lot: DrawLot(body); break;
                case Tab.Supplies: DrawSupplies(body); break;
            }

            if (ComicGui.Button(new Rect(panel.xMax - 330f, panel.yMax - 86f, 300f, 64f), "HIT THE ROAD", false, 34)) { a?.Sfx(SfxKind.UiConfirm); Done = true; }
            GUI.Label(new Rect(60f, H - 150f, 700f, 40f), "June: " + June.Mood(_run.Bond), ComicGui.Style(false, 24, Color.white));
            if (_message != null && _messageAge < 3f) ComicGui.CaptionBox(new Rect(60f, H - 100f, 700f, 60f), _message, 24);
            if (_reveal != null && _revealAge < 3.5f) DrawReveal(W, H);
        }

        private void DrawRepair(Rect r)
        {
            var d = _run.Damage;
            float y = r.y;
            foreach (var part in CarDamage.AllParts)
            {
                float v = d.Get(part);
                int cost = DamageModel.RepairCost(d, part);
                GUI.Label(new Rect(r.x, y, 260f, 50f), DamageModel.PartName(part), ComicGui.Style(true, 32, ComicGui.Ink));
                ComicGui.Bar(new Rect(r.x + 260f, y + 16f, 220f, 20f), v, v > 0.6f ? ComicGui.Green : (v > 0.3f ? ComicGui.Caption : ComicGui.Red), new Color(0.25f, 0.22f, 0.24f));
                if (cost > 0 && ComicGui.Button(new Rect(r.x + 510f, y, 230f, 52f), "FIX  " + cost, false, 28))
                {
                    if (Garage.Repair(_run, part)) { AudioDirector.Instance?.Sfx(SfxKind.Part); Say(DamageModel.PartName(part) + " good as new."); }
                    else Say("Not enough scrap.");
                }
                y += 70f;
            }
            int all = Garage.RepairAllCost(_run);
            if (all > 0 && ComicGui.Button(new Rect(r.x, y + 10f, 360f, 56f), "FIX EVERYTHING  " + all, false, 28))
            {
                int fixedParts = 0;
                foreach (var part in CarDamage.AllParts) if (Garage.Repair(_run, part)) fixedParts++;
                Say(fixedParts > 0 ? "Patched up what the scrap would cover." : "Not enough scrap.");
            }
        }

        private void DrawUpgrades(Rect r)
        {
            _scroll = GUI.BeginScrollView(r, _scroll, new Rect(0, 0, r.width - 30f, 4 * 330f));
            float y = 0f;
            foreach (UpgradeTree tree in System.Enum.GetValues(typeof(UpgradeTree)))
            {
                GUI.Label(new Rect(0, y, 400, 46), tree.ToString().ToUpperInvariant(), ComicGui.Style(true, 36, ComicGui.Red));
                y += 50f;
                foreach (var u in UpgradeCatalog.All)
                {
                    if (u.Tree != tree) continue;
                    string why = Garage.CanBuy(_run, u);
                    bool owned = _run.Owns(u.Id);
                    var row = new Rect(0, y, r.width - 40f, 84f);
                    ComicGui.Rect(row, owned ? new Color(0.85f, 0.95f, 0.8f) : new Color(1f, 1f, 1f, 0.5f));
                    GUI.Label(new Rect(12, y + 4, 420, 34), u.Name + (u.Mount == UpgradeMount.Universal ? "  (gear, moves with you)" : ""), ComicGui.Style(true, 26, ComicGui.Ink));
                    GUI.Label(new Rect(12, y + 36, 520, 46), u.Description, ComicGui.Style(false, 18, ComicGui.Ink, TextAnchor.UpperLeft, true));
                    if (!owned)
                    {
                        if (why == null)
                        {
                            if (ComicGui.Button(new Rect(row.xMax - 200f, y + 14f, 190f, 54f), "BUY  " + u.Cost, false, 26) && Garage.Buy(_run, u.Id))
                            {
                                AudioDirector.Instance?.Sfx(SfxKind.UiConfirm);
                                _stage?.PlayerView.SetUpgrades(_run.ActiveUpgrades());
                                Say(u.Name + " bolted on.");
                            }
                        }
                        else GUI.Label(new Rect(row.xMax - 230f, y + 14f, 220f, 54f), why, ComicGui.Style(false, 18, ComicGui.Red, TextAnchor.MiddleRight, true));
                    }
                    else GUI.Label(new Rect(row.xMax - 200f, y + 14f, 190f, 54f), "INSTALLED", ComicGui.Style(true, 26, ComicGui.Green, TextAnchor.MiddleRight));
                    y += 92f;
                }
                y += 10f;
            }
            GUI.EndScrollView();
            GUI.Label(new Rect(r.x, r.yMax + 4f, r.width, 30f), "Body slots: " + _run.Upgrades.Count + "/" + _run.Spec.UpgradeSlots + " on the " + _run.Spec.DisplayName, ComicGui.Style(false, 20, ComicGui.Ink));
        }

        private void DrawLot(Rect r)
        {
            float y = r.y;
            if (_stop.Lot.Count == 0) GUI.Label(r, "The lot is empty.", ComicGui.Style(false, 26, ComicGui.Ink));
            for (int i = 0; i < _stop.Lot.Count; i++)
            {
                var f = _stop.Lot[i];
                if (f.Taken || f.Stripped) continue;
                var row = new Rect(r.x, y, r.width, 150f);
                ComicGui.Rect(row, new Color(1f, 1f, 1f, 0.5f));
                GUI.Label(new Rect(row.x + 12, y + 6, 500, 40), f.Spec.DisplayName, ComicGui.Style(true, 32, ComicGui.Ink));
                GUI.Label(new Rect(row.x + 12, y + 44, 520, 50), f.Spec.Strengths + ". " + f.Spec.Weaknesses + ".", ComicGui.Style(false, 18, ComicGui.Ink, TextAnchor.UpperLeft, true));
                if (!f.Checked)
                {
                    if (ComicGui.Button(new Rect(row.xMax - 250f, y + 20f, 240f, 56f), "POP THE HOOD", false, 26))
                    {
                        _stop.PopHood(f);
                        _reveal = f;
                        _revealAge = 0f;
                        AudioDirector.Instance?.Sfx(SfxKind.HoodPop);
                        if (f.Condition == SalvageCondition.Ready) AudioDirector.Instance?.Sfx(SfxKind.EngineStart, 0.8f);
                    }
                }
                else
                {
                    GUI.Label(new Rect(row.x + 12, y + 96, 400, 44), f.Verdict().ToUpperInvariant(), ComicGui.Style(true, 30, f.Condition == SalvageCondition.Dead ? ComicGui.Red : ComicGui.Green));
                    string why = f.CanTake(_run);
                    if (why == null)
                    {
                        if (ComicGui.Button(new Rect(row.xMax - 250f, y + 14f, 240f, 56f), "TAKE IT", false, 28))
                        {
                            var left = new List<string>(_run.Upgrades);
                            if (f.Take(_run, true, _stop.Name))
                            {
                                VehicleChanged = true;
                                left.RemoveAll(u => _run.Upgrades.Contains(u));
                                Say("The " + f.Spec.DisplayName + " is yours." + (left.Count > 0 ? " Some upgrades stay on the old car." : ""));
                                AudioDirector.Instance?.Sfx(SfxKind.EngineStart);
                            }
                        }
                    }
                    else GUI.Label(new Rect(row.xMax - 330f, y + 14f, 320f, 56f), why, ComicGui.Style(false, 20, ComicGui.Red, TextAnchor.MiddleRight, true));
                    if (ComicGui.Button(new Rect(row.xMax - 250f, y + 80f, 240f, 56f), "STRIP  +" + f.ScrapValue, false, 26))
                    {
                        int s = f.Strip(_run);
                        AudioDirector.Instance?.Sfx(SfxKind.Scrap);
                        Say("Stripped for " + s + " scrap.");
                    }
                }
                y += 165f;
            }
            GUI.Label(new Rect(r.x, r.yMax - 10f, r.width, 40f), "Parts on hand: battery " + _run.Batteries + ", tire " + _run.SpareTires + ", fuel line " + _run.FuelLines, ComicGui.Style(false, 20, ComicGui.Ink));
        }

        private void DrawSupplies(Rect r)
        {
            float y = r.y;
            if (_stop.HasPump && ComicGui.Button(new Rect(r.x, y, 420f, 60f), "+10 FUEL  (" + _stop.FuelPricePerTen + " scrap)", false, 28))
                Say(_stop.BuyFuel(_run) ? "Pumped by hand. Smells like the old days." : "Can't buy fuel right now.");
            y += 80f;
            if (ComicGui.Button(new Rect(r.x, y, 420f, 60f), "BATTERY  (" + _stop.BatteryPrice + ")", false, 28))
                Say(_stop.BuyPart(_run, PartKind.Battery) ? "A battery. Could wake up a dead car." : "Not enough scrap.");
            y += 80f;
            if (ComicGui.Button(new Rect(r.x, y, 420f, 60f), "SPARE TIRE  (" + _stop.TirePrice + ")", false, 28))
                Say(_stop.BuyPart(_run, PartKind.Tire) ? "One spare tire." : "Not enough scrap.");
            y += 80f;
            if (ComicGui.Button(new Rect(r.x, y, 420f, 60f), "FUEL LINE  (" + _stop.FuelLinePrice + ")", false, 28))
                Say(_stop.BuyPart(_run, PartKind.FuelLine) ? "A length of fuel line." : "Not enough scrap.");
        }

        private void DrawReveal(float W, float H)
        {
            float t = Mathf.Clamp01(_revealAge / 0.5f);
            bool big = _reveal.Condition == SalvageCondition.Ready && _reveal.Spec.Rarity >= 2;
            var r = new Rect(W * 0.5f - 420f, H * 0.5f - 160f, 840f, 320f);
            float s = Mathf.Lerp(0.5f, 1f, 1f - Mathf.Pow(1f - t, 3f));
            r = new Rect(r.center.x - r.width * s * 0.5f, r.center.y - r.height * s * 0.5f, r.width * s, r.height * s);
            ComicGui.Panel(r, big ? ComicGui.Caption : ComicGui.Paper, 8f);
            ComicGui.Halftone(r, new Color(0f, 0f, 0f, 0.08f), 16f);
            GUI.Label(new Rect(r.x + 30, r.y + 20, r.width - 60, 50), "SALVAGE CHECK: " + _reveal.Spec.DisplayName.ToUpperInvariant(), ComicGui.Style(true, 34, ComicGui.Ink, TextAnchor.MiddleCenter));
            ComicGui.Lettering(new Vector2(r.center.x, r.center.y + 10f), _reveal.Verdict().ToUpperInvariant(), big ? 76 : 60,
                _reveal.Condition == SalvageCondition.Dead ? ComicGui.Red : (_reveal.Condition == SalvageCondition.Ready ? new Color(1f, 0.9f, 0.3f) : Color.white), -4f, 5f);
            if (big) ComicGui.Lettering(new Vector2(r.xMax - 110f, r.yMax - 50f), "VRRRM!", 54, ComicGui.Red, 8f, 4f);
        }
    }
}
