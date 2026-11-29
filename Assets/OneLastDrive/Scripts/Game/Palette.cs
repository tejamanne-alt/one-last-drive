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
        public float SunIntensity;       // linear (SkyRig sets lights linear)
        public float Stars;              // 0..1 visibility
        public bool Moon;
        public Color Paper, Ink;         // the print's card and ink (sRGB), as L11_key_art_comic has them
        public Color GradeTint;          // multiplied over the frame
        public float GradeSaturation;
        public Color Asphalt, LaneLine, Shoulder, Grass, Dirt;
        public Color NeonBoost;          // emissive multiplier at night
        public bool Headlights;
        public float Exposure;           // the film's exposure, times ComicPostFX.Exposure (night prints bright, as L7's comic)
        public float Contrast;           // the film's contrast, times ComicPostFX.Contrast (0 or 1: as it is)
        public string PrintLut;          // the print's colour table, Resources/Looks/print_<name>: "day" (L1 to L11), "night" (L7)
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
                // (A touch dustier, 29 Nov 2026: Oklahoma's red dirt as the references light it, dry and dusty.)
                Crop(OneLastDrive.Core.Crop.RedDirt, "#A3654A", "#875140", 1.0f, 0.5f);
                Crop(OneLastDrive.Core.Crop.Plowed, "#8A563F", "#6E4332", 0.9f, 0.5f);
                Crop(OneLastDrive.Core.Crop.Scrub, "#8C8A5A", "#5E6A3E", 0f, 1f);
                Crop(OneLastDrive.Core.Crop.Stubble, "#C8AE72", "#A58C58", 0.25f, 0.6f);
                c.Verge = Hex("#8E9A5A"); c.Gravel = Hex("#B78B6A"); c.Margin = Hex("#8E9658");
                c.Lawn = Hex("#7E9A50"); c.Lot = Hex("#A58E78"); c.Wild = Hex("#A0563A");
                c.Silhouettes = new[] { Hex("#7D6A4E"), Hex("#9A6A58"), Hex("#A88A86") };
            }
            else
            {
                Crop(OneLastDrive.Core.Crop.Corn, "#7A8E36", "#4B5E25", 0.76f, 0.5f);
                Crop(OneLastDrive.Core.Crop.Soy, "#6A8838", "#44602A", 0.76f, 0.45f);
                Crop(OneLastDrive.Core.Crop.Stubble, "#B89A5A", "#977A44", 0.38f, 0.6f);
                Crop(OneLastDrive.Core.Crop.Plowed, "#7B5B41", "#5C4231", 0.9f, 0.5f);
                Crop(OneLastDrive.Core.Crop.Pasture, "#A2AA5E", "#849448", 0f, 0.8f);
                Crop(OneLastDrive.Core.Crop.Fallow, "#A6A266", "#7E8A4C", 0f, 0.9f);
                c.Verge = Hex("#8C7646"); c.Gravel = Hex("#A89678"); c.Margin = Hex("#7C7E40");   // dry, dark verges (L10 #66472D)
                c.Lawn = Hex("#84A04C"); c.Lot = Hex("#9A9282"); c.Wild = Hex("#8A7A58");
                // The far tree lines lost in the golden haze, as L1's horizon (#B88238 amber), not flat green.
                c.Silhouettes = new[] { Hex("#6B6A3E"), Hex("#8E7F58"), Hex("#A88E68") };
            }
            if (time == TimeOfDay.Night)
            {
                // The land keeps its own colours at night: the moon lights it as it lights the grass, trees and cars
                // (darkening the colours themselves left the ground three times darker than the grass on it, which
                // glowed white beside it). Only the far silhouettes, unlit, take the night's colours.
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
                    p.Grass = Hex("#7E9446");
                    p.Dirt = Hex("#9A7450");
                    break;
                case "oklahoma":
                case "oklahoma_night":
                    // Storm green by day; deep indigo plains at night.
                    p.Grass = time == TimeOfDay.Night ? Hex("#2F3B3A") : Hex("#7C9A5A");
                    p.Dirt = time == TimeOfDay.Night ? Hex("#3A3240") : Hex("#9A7A55");
                    p.GradeTint = time == TimeOfDay.Night ? Hex("#E2E6F5") : Hex("#E8F2E0");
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
                Paper = Hex("#F5E6C7"),
                Ink = Hex("#170F0F"),
                // Weathered grey blacktop and faded paint, as L10's road (the light makes it warm, not the tar).
                Asphalt = Hex("#625E5A"),
                LaneLine = Hex("#E5C35A"),
                Shoulder = Hex("#8A8174"),
                Grass = Hex("#7F9455"),
                Dirt = Hex("#8B6E4E"),
                GradeSaturation = 1f,
                NeonBoost = Color.white,
                Exposure = 1f,
                Contrast = 1f,
                PrintLut = "day",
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
                    p.SunColor = Hex("#FFC9A0"); p.SunIntensity = 0.8f; p.AmbientColor = Hex("#8A86A0"); p.ShadowTint = Hex("#5A5478");
                    p.SunDirection = new Vector3(-0.6f, -0.18f, 0.78f); p.FogColor = Hex("#E7B9A0"); p.GradeTint = Hex("#FFEFE6");
                    p.Stars = 0.15f;
                    break;
                case TimeOfDay.Morning:
                    p.SkyTop = Hex("#4E8CD0"); p.SkyHorizon = Hex("#CFE6F2"); p.SkyGround = Hex("#9A9080");
                    p.SunColor = Hex("#FFF2DC"); p.SunIntensity = 1.36f; p.AmbientColor = Hex("#9AA6B8"); p.ShadowTint = Hex("#5D6A8A");
                    p.SunDirection = new Vector3(-0.45f, -0.55f, 0.7f); p.FogColor = Hex("#D3E3EE"); p.GradeTint = Color.white;
                    break;
                case TimeOfDay.Afternoon:
                    // A golden afternoon, as the owner's look references light Illinois (L1_key_art, L2's cornfield
                    // frame, L10), colours measured off them: lilac-grey overhead (L1 #BBB6C1), peach at the horizon
                    // (#FCC39E), a low amber sun raking across the land, warm brown shade (#4A3A32 under the car,
                    // never blue), and a heavy peach haze the grain elevators fade into.
                    // Measured again against L1 and L10 in the game's own frame (29 Nov 2026): the sky's top was too
                    // pink (L1 #BBB7C0, lilac-grey), the horizon haze too pale and grey (L1 #B88238, golden amber),
                    // the whole frame too bright and flat (mean lightness 119 against L1's 101). So: a lower, more
                    // orange sun (11 degrees up, long shadows across the road), cooler and dimmer fill for contrast,
                    // an amber haze, and the film exposed down and a little richer.
                    p.SkyTop = Hex("#A3A5C4"); p.SkyHorizon = Hex("#EDB58A"); p.SkyGround = Hex("#8E6E52");
                    // (The fill warmed again, 29 Nov 2026: in the game's frame the road's shade came out purple, #382D3B,
                    // where L1's is warm brown, #4F3A2D: L1's shade is lit by the golden land and haze around it.)
                    p.SunColor = Hex("#FFBC78"); p.SunIntensity = 2.6f; p.AmbientColor = Hex("#A88E80"); p.ShadowTint = Hex("#6C5446");
                    p.SunDirection = new Vector3(0.56f, -0.2f, 0.8f); p.FogColor = Hex("#D9A673"); p.GradeTint = Color.white;
                    p.FogStart = 60f; p.FogEnd = 1500f;
                    // The look test against L1, L10 and L2's Illinois frame (tools/preview/look_test.py, 29 Nov 2026):
                    // the frame came out half again as saturated as they are (chroma 28 against 15 to 21), too yellow
                    // and too red, and its shadows a little lifted. Saturation down, contrast up: every measure then
                    // falls within the references' own spread of each other.
                    p.Exposure = 0.86f; p.GradeSaturation = 0.78f; p.Contrast = 1.075f;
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
                    // Under the Milky Way, as L7 and L2's Oklahoma frame have it: a dark navy sky (L7 #090B11 overhead
                    // to #10141A at the horizon), the far land near black, moonlight cool and faint. Measured in the
                    // game's own frame (29 Nov 2026): a brighter moon and film (0.55, 1.9) lit the land like a grey day
                    // and washed the sky lilac; at 0.32 and 1.15 the sky reads navy, the verges and the car's paint
                    // still show, and the headlights light the road ahead.
                    p.SkyTop = Hex("#15171F"); p.SkyHorizon = Hex("#282D38"); p.SkyGround = Hex("#0A0B10");
                    p.SunColor = Hex("#B4BCD6"); p.SunIntensity = 0.32f; p.AmbientColor = Hex("#2C3044"); p.ShadowTint = Hex("#1A1C30");
                    p.SunDirection = new Vector3(-0.3f, -0.6f, -0.74f); p.FogColor = Hex("#171822"); p.GradeTint = Hex("#E2E6F5");
                    p.Stars = 1f; p.Moon = true; p.Headlights = true;
                    p.FogStart = 60f; p.FogEnd = 1100f;
                    p.Exposure = 1.15f;
                    p.PrintLut = "night";
                    p.NeonBoost = new Color(2.2f, 2.2f, 2.2f, 1f);
                    break;
            }
            return p;
        }
    }
}
