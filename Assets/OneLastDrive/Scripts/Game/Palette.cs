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

    /// <summary>The colours of a level's land (ComicGround's globals, and the vertex colours its fallback shows).</summary>
    public sealed class LandColors
    {
        public readonly Color[] CropBase = new Color[9], CropRow = new Color[9];
        public readonly float[] RowSpacing = new float[9], Mottle = new float[9];
        public Color Verge, Gravel, Margin, Lawn, Lot, Wild;
        public float VergeMottle = 0.55f;
        public Color[] Silhouettes;   // the horizon's three layers, near to far, before haze
    }

    public static class Palette
    {
        /// <summary>
        /// The land's colours for its style at an hour: each crop's ground and rows (late-summer Illinois; Oklahoma's
        /// red soil, wheat and pasture), the verges, gravel roads, lawns, town ground and rough country. Night dims and
        /// cools them, as the other night colours are.
        /// </summary>
        public static LandColors Land(LandStyle style, TimeOfDay time)
        {
            var c = new LandColors();
            void Crop(Crop k, string ground, string rows, float spacing, float mottle)
            {
                c.CropBase[(int)k] = Hex(ground);
                c.CropRow[(int)k] = Hex(rows);
                c.RowSpacing[(int)k] = spacing;
                c.Mottle[(int)k] = mottle;
            }
            if (style == LandStyle.RedPlains)
            {
                Crop(OneLastDrive.Core.Crop.Wheat, "#C9A85A", "#A8853F", 0.19f, 0.6f);
                Crop(OneLastDrive.Core.Crop.Pasture, "#8E9E58", "#6E7E44", 0f, 0.8f);
                Crop(OneLastDrive.Core.Crop.RedDirt, "#A65B3C", "#82432C", 1.0f, 0.5f);
                Crop(OneLastDrive.Core.Crop.Plowed, "#8A4B33", "#6A3726", 0.9f, 0.5f);
                Crop(OneLastDrive.Core.Crop.Scrub, "#8C8A5A", "#5E6A3E", 0f, 1f);
                Crop(OneLastDrive.Core.Crop.Stubble, "#C8AE72", "#A58C58", 0.25f, 0.6f);
                c.Verge = Hex("#8E9A5A"); c.Gravel = Hex("#B78B6A"); c.Margin = Hex("#8E9658");
                c.Lawn = Hex("#7E9A50"); c.Lot = Hex("#A58E78"); c.Wild = Hex("#A0563A");
                c.Silhouettes = new[] { Hex("#7D6A4E"), Hex("#9A6A58"), Hex("#A88A86") };
            }
            else
            {
                Crop(OneLastDrive.Core.Crop.Corn, "#7D9A38", "#4A6526", 0.76f, 0.5f);
                Crop(OneLastDrive.Core.Crop.Soy, "#5F8C36", "#3F6428", 0.76f, 0.45f);
                Crop(OneLastDrive.Core.Crop.Stubble, "#D2B46C", "#B39552", 0.38f, 0.6f);
                Crop(OneLastDrive.Core.Crop.Plowed, "#7B5B41", "#5C4231", 0.9f, 0.5f);
                Crop(OneLastDrive.Core.Crop.Pasture, "#9DB25E", "#7F9A48", 0f, 0.8f);
                Crop(OneLastDrive.Core.Crop.Fallow, "#A6A266", "#7E8A4C", 0f, 0.9f);
                c.Verge = Hex("#9CAB5C"); c.Gravel = Hex("#B5A486"); c.Margin = Hex("#8FA24E");
                c.Lawn = Hex("#86A84C"); c.Lot = Hex("#9A9282"); c.Wild = Hex("#8A7A58");
                c.Silhouettes = new[] { Hex("#4E6A3C"), Hex("#6F8466"), Hex("#93A094") };
            }
            if (time == TimeOfDay.Night)
            {
                // Moonlight: a third of the day's light, cooled.
                var k = new Color(0.36f, 0.4f, 0.58f);
                for (int i = 0; i < c.CropBase.Length; i++) { c.CropBase[i] *= k; c.CropRow[i] *= k; }
                c.Verge *= k; c.Gravel *= k; c.Margin *= k; c.Lawn *= k; c.Lot *= k; c.Wild *= k;
                c.Silhouettes = new[] { Hex("#0E1026"), Hex("#151834"), Hex("#1D2142") };
            }
            return c;
        }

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
                    p.GradeTint = Hex("#FFFAF6");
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
                // Aerial perspective: distance fades into the horizon haze, like an illustration. Far enough out that
                // the land reads as country to the horizon (owner, 29 Nov 2026: "large world"), whose own layers
                // carry on past it (Horizon).
                FogStart = 90f,
                FogEnd = 2200f,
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
                    p.SunColor = Hex("#FFE8C8"); p.SunIntensity = 1.25f; p.AmbientColor = Hex("#AEAACB"); p.ShadowTint = Hex("#5E5496");
                    p.SunDirection = new Vector3(0.5f, -0.62f, 0.6f); p.FogColor = Hex("#E6DAD4"); p.GradeTint = Color.white;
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
                    p.FogStart = 70f; p.FogEnd = 1200f;
                    p.Paper = Hex("#DCD6E8");
                    p.Asphalt = Hex("#2E2E3A"); p.Shoulder = Hex("#3E3B46");
                    p.NeonBoost = new Color(2.2f, 2.2f, 2.2f, 1f);
                    break;
            }
            return p;
        }
    }
}
