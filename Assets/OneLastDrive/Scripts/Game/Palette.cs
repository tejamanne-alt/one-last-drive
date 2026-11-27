using OneLastDrive.Core;
using UnityEngine;

namespace OneLastDrive.Game
{
    /// <summary>
    /// The look of one stretch of road: a colour key per state drawn from vintage travel postcards,
    /// crossed with the authored time of day. Zombies always read sickly desaturated green.
    /// </summary>
    public struct LookPreset
    {
        public Color SkyTop, SkyHorizon, SkyGround;
        public Color SunColor, AmbientColor, ShadowTint;
        public Color FogColor;
        public float FogStart, FogEnd;
        public Vector3 SunDirection;     // direction the light travels
        public float SunIntensity;
        public float Stars;              // 0..1 visibility
        public bool Moon;
        public Color Paper, Ink;         // comic print colours
        public Color GradeTint;          // multiplied over the frame
        public float GradeSaturation;
        public Color Asphalt, LaneLine, Shoulder, Grass, Dirt;
        public Color NeonBoost;          // emissive multiplier at night
        public bool Headlights;
    }

    public static class Palette
    {
        public static readonly Color ZombieSkin = Hex("#8FA876");
        public static readonly Color ZombieSkinNight = Hex("#7E9A6A");
        public static readonly Color[] ZombieCloth =
        {
            Hex("#9A8C7A"), Hex("#6F7F8E"), Hex("#8E6F6A"), Hex("#7A866A"), Hex("#B0A48A"), Hex("#5E5A66"),
        };

        public static Color Hex(string hex)
        {
            if (hex != null && ColorUtility.TryParseHtmlString(hex.StartsWith("#") ? hex : "#" + hex, out var c)) return c;
            return Color.magenta;
        }

        public static LookPreset For(LevelDef def) => For(def.PaletteKey, def.Time);

        public static LookPreset For(string stateKey, TimeOfDay time)
        {
            var p = Base(time);
            switch (stateKey)
            {
                case "illinois":
                    // Brick red and steel blue.
                    p.GradeTint = Hex("#FBEFE4");
                    p.SkyTop = Color.Lerp(p.SkyTop, Hex("#4F78A6"), 0.35f);
                    p.Grass = Hex("#7DA244");
                    p.Dirt = Hex("#9A7450");
                    p.Ink = Hex("#2A1A1C");
                    break;
                case "oklahoma":
                case "oklahoma_night":
                    // Storm green by day; deep indigo plains at night.
                    p.Grass = time == TimeOfDay.Night ? Hex("#2F3B3A") : Hex("#7C9A5A");
                    p.Dirt = time == TimeOfDay.Night ? Hex("#3A3240") : Hex("#9A7A55");
                    p.GradeTint = time == TimeOfDay.Night ? Hex("#C9D4FF") : Hex("#E8F2E0");
                    break;
                case "texas":
                    p.GradeTint = Hex("#FFE7B8");
                    p.Grass = Hex("#B59A52");
                    break;
                case "new_mexico":
                    p.GradeTint = Hex("#E4F4F0");
                    p.Dirt = Hex("#C48A5E");
                    break;
                case "arizona":
                    p.GradeTint = Hex("#F7DDE6");
                    p.Dirt = Hex("#C98A7A");
                    break;
                case "california":
                    p.GradeTint = Hex("#FFE2C8");
                    break;
            }
            return p;
        }

        private static LookPreset Base(TimeOfDay time)
        {
            var p = new LookPreset
            {
                Paper = Hex("#F3EAD3"),
                Ink = Hex("#1E1A24"),
                Asphalt = Hex("#55535A"),
                LaneLine = Hex("#F2D45C"),
                Shoulder = Hex("#8C8478"),
                Grass = Hex("#7F9455"),
                Dirt = Hex("#8B6E4E"),
                GradeSaturation = 1f,
                NeonBoost = Color.white,
                // Aerial perspective: distance fades into the horizon haze, like an illustration.
                FogStart = 60f,
                FogEnd = 800f,
            };
            switch (time)
            {
                case TimeOfDay.Dawn:
                    p.SkyTop = Hex("#6E7FB8"); p.SkyHorizon = Hex("#F4B38C"); p.SkyGround = Hex("#8E8076");
                    p.SunColor = Hex("#FFC9A0"); p.SunIntensity = 0.9f; p.AmbientColor = Hex("#8A86A0"); p.ShadowTint = Hex("#5A5478");
                    p.SunDirection = new Vector3(-0.6f, -0.18f, 0.78f); p.FogColor = Hex("#E7B9A0"); p.GradeTint = Hex("#FFEFE6");
                    p.Stars = 0.15f;
                    break;
                case TimeOfDay.Morning:
                    p.SkyTop = Hex("#4E8CD0"); p.SkyHorizon = Hex("#CFE6F2"); p.SkyGround = Hex("#9A9080");
                    p.SunColor = Hex("#FFF2DC"); p.SunIntensity = 1.15f; p.AmbientColor = Hex("#9AA6B8"); p.ShadowTint = Hex("#5D6A8A");
                    p.SunDirection = new Vector3(-0.45f, -0.55f, 0.7f); p.FogColor = Hex("#D3E3EE"); p.GradeTint = Color.white;
                    break;
                case TimeOfDay.Afternoon:
                    // Warm late-afternoon light: a peach horizon haze, lilac ambient, violet-blue shade.
                    p.SkyTop = Hex("#3A79C9"); p.SkyHorizon = Hex("#F7D6A6"); p.SkyGround = Hex("#B09574");
                    p.SunColor = Hex("#FFE0B0"); p.SunIntensity = 1.25f; p.AmbientColor = Hex("#AEA9C8"); p.ShadowTint = Hex("#5E5496");
                    p.SunDirection = new Vector3(0.5f, -0.62f, 0.6f); p.FogColor = Hex("#EFD9B6"); p.GradeTint = Color.white;
                    break;
                case TimeOfDay.GoldenHour:
                case TimeOfDay.Dusk:
                    p.SkyTop = Hex("#4A4C8E"); p.SkyHorizon = Hex("#F59A5C"); p.SkyGround = Hex("#7A5C58");
                    p.SunColor = Hex("#FFB070"); p.SunIntensity = 1.0f; p.AmbientColor = Hex("#8A7690"); p.ShadowTint = Hex("#4C3C6C");
                    p.SunDirection = new Vector3(0.75f, -0.2f, 0.62f); p.FogColor = Hex("#E79C74"); p.GradeTint = Hex("#FFE6D0");
                    p.Stars = time == TimeOfDay.Dusk ? 0.3f : 0f;
                    p.Headlights = time == TimeOfDay.Dusk;
                    break;
                case TimeOfDay.Night:
                    p.SkyTop = Hex("#0B0F2A"); p.SkyHorizon = Hex("#2C2F5C"); p.SkyGround = Hex("#141426");
                    p.SunColor = Hex("#9DB2FF"); p.SunIntensity = 0.28f; p.AmbientColor = Hex("#2A3058"); p.ShadowTint = Hex("#1A1C3C");
                    p.SunDirection = new Vector3(-0.3f, -0.6f, -0.74f); p.FogColor = Hex("#1C2044"); p.GradeTint = Hex("#C8D2FF");
                    p.Stars = 1f; p.Moon = true; p.Headlights = true;
                    p.FogStart = 60f; p.FogEnd = 520f;
                    p.Paper = Hex("#DCD6E8");
                    p.Asphalt = Hex("#2E2E3A"); p.Shoulder = Hex("#3E3B46");
                    p.NeonBoost = new Color(2.2f, 2.2f, 2.2f, 1f);
                    break;
            }
            return p;
        }
    }
}
