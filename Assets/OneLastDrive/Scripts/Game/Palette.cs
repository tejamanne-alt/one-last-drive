using OneLastDrive.Core;
using UnityEngine;

namespace OneLastDrive.Game
{
    /// <summary>
    /// The look of one stretch of road: a colour key per state drawn from vintage travel postcards,
    /// crossed with the authored time of day. Zombies always read sickly desaturated green.
    /// </summary>
    /// <summary>The sky's kinds of cloud (ComicSkyPaint.cginc, OLD_SkyClouds).</summary>
    public enum CloudKind { Layered, Heaps, RainDeck, Storm, Wisps }

    public struct LookPreset
    {
        public Color SkyTop, SkyHorizon, SkyGround;
        public Color SunColor, AmbientColor, ShadowTint;
        public Color FogColor;
        public float FogStart, FogEnd;
        public Vector3 SunDirection;     // direction the light travels
        public float SunIntensity;       // linear (SkyRig sets lights linear)
        public float SunSoft;            // how far the sun is lost in cloud: 0 a clear sun's sharp highlights, 1 as broad as the sky's
        public float Stars;              // 0..1 visibility
        public bool Moon;
        public Vector3 SkyTurn;          // the night sky's stars, constellations and Milky Way turned (Euler degrees; NightSky)
        public Color Paper, Ink;         // the print's card and ink (sRGB), as L11_key_art_comic has them
        public Color GradeTint;          // multiplied over the frame
        public float GradeSaturation;
        public float LeafGrey;           // how much of the plants' own colour the light loses (ComicFoliage): none, a half under the moon
        public Color Asphalt, LaneLine, Shoulder, Grass, Dirt;
        public Color NeonBoost;          // emissive multiplier at night
        public bool Headlights;
        public float Exposure;           // the film's exposure, times ComicPostFX.Exposure (night prints bright, as L7's comic)
        public float Contrast;           // the film's contrast, times ComicPostFX.Contrast (0 or 1: as it is)
        public string PrintLut;          // the print's colour table, Resources/Looks/print_<name>: "day" (L1 to L11), "night" (L7)
        public Vector4 Clouds;           // the sky's clouds (ComicSkyPaint.cginc, OLD_SkyClouds): kind, cover, darkness, height km (Deck)
        public Vector4 Smoke;            // a burning city's smoke (OLD_SkySmoke) and fires (ComicHorizon): bearings from, to, columns, darkness
    }

    /// <summary>The colours of a level's land (ComicGround's globals, and the vertex colours its fallback shows).</summary>
    public sealed class LandColors
    {
        public readonly Color[] CropBase = new Color[9], CropRow = new Color[9];
        public readonly float[] RowSpacing = new float[9], Mottle = new float[9];
        public Color Verge, Gravel, Margin, Lawn, Lot, Wild;
        public Color Sand = Palette.Hex("#C8B38C");   // a sea's beach, dry (RiverDef.Sea; page 9)
        public float VergeMottle = 0.55f;
        public Color[] Silhouettes;   // the horizon's three layers, near to far, before haze
    }

    public static class Palette
    {
        /// <summary>
        /// The land's colours for a page's style and light: each crop's ground and rows (late-summer Illinois; Oklahoma's
        /// red soil, wheat and pasture), the verges, gravel roads, lawns, town ground, rough country and the horizon's
        /// silhouettes. At night and under page 4's storm the silhouettes are unlit and dark; the land itself keeps its
        /// lightness, as the light falls on it, and at night half its colour. <paramref name="at"/>: in another light than
        /// the page's own (LevelDef.LookToTime, page 7's first light).
        /// </summary>
        public static LandColors Land(LevelDef def, TimeOfDay? at = null)
        {
            var style = def.Land != null ? def.Land.Style : LandStyle.Cornbelt;
            var time = at ?? def.Time;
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
                // October's grass on the southern plains is cured: shortgrass gone tan and gold, a little grey-green at
                // its foot (frames 4 and 6: hue 26 to 44, a third saturated). Green as June's, page 4's fields stood teal
                // under the storm and page 5's green behind the station (owner, 14 Dec 2026: "Analyze each and every level").
                Crop(OneLastDrive.Core.Crop.Pasture, "#A88A5C", "#806A44", 0f, 0.8f);
                // (A touch dustier, 29 Nov 2026: Oklahoma's red dirt as the references light it, dry and dusty.)
                Crop(OneLastDrive.Core.Crop.RedDirt, "#A3654A", "#875140", 1.0f, 0.5f);
                Crop(OneLastDrive.Core.Crop.Plowed, "#8A563F", "#6E4332", 0.9f, 0.5f);
                Crop(OneLastDrive.Core.Crop.Scrub, "#8C8A5A", "#5E6A3E", 0f, 1f);
                Crop(OneLastDrive.Core.Crop.Stubble, "#C8AE72", "#A58C58", 0.25f, 0.6f);
                c.Verge = Hex("#A08A5A"); c.Gravel = Hex("#B78B6A"); c.Margin = Hex("#9A8856");
                c.Lawn = Hex("#7E9A50"); c.Lot = Hex("#A58E78"); c.Wild = Hex("#A0563A");
                c.Silhouettes = new[] { Hex("#7D6A4E"), Hex("#9A6A58"), Hex("#A88A86") };
            }
            else if (style == LandStyle.Desert)
            {
                // Arizona's and New Mexico's open desert, in frame 8's colours: dusty red-tan ground under dark olive
                // creosote (the row colour: the shader dots the scrub with it, thick as the mottle says), bare red
                // patches, pale caliche flats; red rock, and red-brown cliffs on the horizon going blue far off. No rows.
                // (The first preview, 1 Dec 2026, lit these to an orange and the cliffs to a pink, #E98470 against frame
                // 8's #875853: the hard sun needs darker ground. Darker again after the Unity check the same day, whose
                // panel's ground measured L* 63 against frame 8's 23 and had no depth.) Each two-fifths of the way to a
                // warm grey as light, a dust over it: page 8's grade (saturation 1.12, contrast 1.22, for the red rock and
                // the saguaros) took the open ground to a near pure orange in Unity, #915118 from the high camera at
                // 1500 m (checker, batch85 at 6f62b4e, 15 Dec 2026), where desert soil in a hard sun is a dusty brown.
                Crop(OneLastDrive.Core.Crop.Scrub, "#665345", "#343425", 0f, 1f);
                Crop(OneLastDrive.Core.Crop.RedDirt, "#634B40", "#4F3D34", 0f, 0.35f);
                Crop(OneLastDrive.Core.Crop.Fallow, "#7C6957", "#444131", 0f, 0.6f);
                c.Verge = Hex("#6B5648"); c.VergeMottle = 0.4f; c.Gravel = Hex("#857364"); c.Margin = Hex("#665345");
                c.Lawn = Hex("#6A7040"); c.Lot = Hex("#8D7B6A"); c.Wild = Hex("#60453A");   // red-brown rock, not a pure red
                c.Silhouettes = new[] { Hex("#8A4A36"), Hex("#985A48"), Hex("#8E6E72") };
            }
            else if (style == LandStyle.Coast)
            {
                // Los Angeles at the end of September: the hills' grass dry and golden, chaparral dark olive-green over
                // them (the row colour: the shader dots it in, thick as the mottle says), bare ground a dusty brown; in
                // town, pale concrete and watered lawns. Brown hills going blue with distance on the horizon.
                Crop(OneLastDrive.Core.Crop.Scrub, "#8A7650", "#3C4428", 0f, 1f);
                Crop(OneLastDrive.Core.Crop.Fallow, "#B39858", "#56592F", 0f, 0.28f);
                Crop(OneLastDrive.Core.Crop.RedDirt, "#86684A", "#4A4A2C", 0f, 0.2f);
                c.Verge = Hex("#A88E58"); c.VergeMottle = 0.5f; c.Gravel = Hex("#A49684"); c.Margin = Hex("#9A8552");
                // (The concrete a shade under the preview's pick: Unity draws pale ground paler, LEARNINGS A4.)
                c.Lawn = Hex("#6E8E42"); c.Lot = Hex("#A39C90"); c.Wild = Hex("#7A6646");
                c.Silhouettes = new[] { Hex("#6E6448"), Hex("#857A66"), Hex("#8E8C90") };
            }
            else
            {
                // October's corn and soy are ripe: the corn gone to its dry tan and gold, as frame 2's and the corn walls'
                // (#837544 from above), the soybeans a tawny brown, leaves dropped. Green as July's, the painted fields
                // stood greener than the corn walls on them and lit page 3's grey morning a bright green (15 Dec 2026).
                Crop(OneLastDrive.Core.Crop.Corn, "#8A7A46", "#5E5230", 0.76f, 0.5f);
                Crop(OneLastDrive.Core.Crop.Soy, "#9E8650", "#6E5A36", 0.76f, 0.45f);
                Crop(OneLastDrive.Core.Crop.Stubble, "#B89A5A", "#977A44", 0.38f, 0.6f);
                Crop(OneLastDrive.Core.Crop.Plowed, "#7B5B41", "#5C4231", 0.9f, 0.5f);
                Crop(OneLastDrive.Core.Crop.Pasture, "#A2AA5E", "#849448", 0f, 0.8f);
                Crop(OneLastDrive.Core.Crop.Fallow, "#A6A266", "#7E8A4C", 0f, 0.9f);
                // The verge mown grass, a dry olive-tan beside the pasture. Picked from L10's dark sunset verge (#66472D, dense dry
                // grass in shade) as #8C7646, it tinted the mown-grass photo to the brown of dirt, and from page 2's crane the
                // short grass stood on it as clumps on bare soil (preview, 15 Dec 2026; LEARNINGS G101).
                c.Verge = Hex("#8A8450"); c.Gravel = Hex("#A89678"); c.Margin = Hex("#7C7E40");
                c.Lawn = Hex("#84A04C"); c.Lot = Hex("#9A9282"); c.Wild = Hex("#8A7A58");
                // The far tree lines lost in the golden haze, as L1's horizon (#B88238 amber), not flat green.
                c.Silhouettes = new[] { Hex("#6B6A3E"), Hex("#8E7F58"), Hex("#A88E68") };
            }
            if (time == TimeOfDay.Night)
            {
                // The land keeps its own lightness at night: the moon lights it as it lights the grass, trees and cars
                // (darkening the colours themselves left the ground three times darker than the grass on it, which
                // glowed white beside it). Only the far silhouettes, unlit, take the night's colours: near black, a
                // little cool, as L7's far land is (they were indigo, from the violet night the look test took out, and
                // stood along the horizon as a saturated blue strip in the game's frame; 30 Nov 2026).
                c.Silhouettes = new[] { Hex("#111216"), Hex("#16181D"), Hex("#1C1F25") };
                // Under the moon the eye sees little colour (L7: grey-green plains, brown-grey dirt): the land at half its
                // colour, its lightness kept, so the ground stays as bright as the grass on it. (Page 6's pasture and
                // yards stood a lit green under the stars, where frame 5's land has next to no colour; owner, 14 Dec
                // 2026: "Game should be an artful escape.")
                for (int i = 0; i < c.CropBase.Length; i++) { c.CropBase[i] = Moonlit(c.CropBase[i]); c.CropRow[i] = Moonlit(c.CropRow[i]); }
                c.Verge = Moonlit(c.Verge); c.Gravel = Moonlit(c.Gravel); c.Margin = Moonlit(c.Margin);
                c.Lawn = Moonlit(c.Lawn); c.Lot = Moonlit(c.Lot); c.Wild = Moonlit(c.Wild); c.Sand = Moonlit(c.Sand);
            }
            else if (def.PaletteKey == "storm")
            {
                // Under page 4's supercell the far land is unlit too: dark slate under the teal light low in the sky, as
                // frame 4's horizon (#2C353A). In the plains' sunlit colours it stood along the horizon as a dusty pink
                // cliff (owner, 14 Dec 2026: "Don't miss the details of each asset").
                c.Silhouettes = new[] { Hex("#2A3033"), Hex("#31393C"), Hex("#3A4447") };
            }
            else if (time == TimeOfDay.Dawn && style == LandStyle.Desert)
            {
                // Page 7's first light, the sun behind the far land: darker than by day, the foothills a warm brown-mauve
                // and the Sandias a cooler slate-mauve, as frame 7 has them (#4C4148 and #3C4153 measured, before its
                // pink haze). In the day's red rock and mauve they stood near white, like snow peaks (preview, 15 Dec
                // 2026).
                c.Silhouettes = new[] { Hex("#5A3E3A"), Hex("#4E4048"), Hex("#54485A") };
            }
            return c;
        }

        /// <summary>
        /// The land's colours a share t of the way from a to b: page 7's land as its night turns to first light
        /// (WorldView.ShiftLand). Kept at the night's all page long, the Sandias stood near black at dawn, with no form
        /// in them, where frame 7 has them lit (Unity tour and preview, 14 and 15 Dec 2026).
        /// </summary>
        public static LandColors Lerp(LandColors a, LandColors b, float t)
        {
            var c = new LandColors();
            for (int i = 0; i < c.CropBase.Length; i++)
            {
                c.CropBase[i] = Color.Lerp(a.CropBase[i], b.CropBase[i], t); c.CropRow[i] = Color.Lerp(a.CropRow[i], b.CropRow[i], t);
                c.RowSpacing[i] = a.RowSpacing[i]; c.Mottle[i] = a.Mottle[i];
            }
            c.Verge = Color.Lerp(a.Verge, b.Verge, t); c.Gravel = Color.Lerp(a.Gravel, b.Gravel, t);
            c.Margin = Color.Lerp(a.Margin, b.Margin, t); c.Lawn = Color.Lerp(a.Lawn, b.Lawn, t);
            c.Lot = Color.Lerp(a.Lot, b.Lot, t); c.Wild = Color.Lerp(a.Wild, b.Wild, t); c.Sand = Color.Lerp(a.Sand, b.Sand, t);
            c.VergeMottle = a.VergeMottle;
            c.Silhouettes = new Color[a.Silhouettes.Length];
            for (int i = 0; i < c.Silhouettes.Length; i++) c.Silhouettes[i] = Color.Lerp(a.Silhouettes[i], b.Silhouettes[i], t);
            return c;
        }

        public static readonly Color ZombieSkin = Hex("#8FA876");
        public static readonly Color ZombieSkinNight = Hex("#7E9A6A");
        public static readonly Color[] ZombieCloth =
        {
            Hex("#9A8C7A"), Hex("#6F7F8E"), Hex("#8E6F6A"), Hex("#7A866A"), Hex("#B0A48A"), Hex("#5E5A66"),
        };

        /// <summary>A colour as moonlight shows it: half its colour, the lightness the ground shader weighs it by kept.</summary>
        private static Color Moonlit(Color x)
        {
            float l = x.r * 0.3f + x.g * 0.55f + x.b * 0.15f;
            return new Color(Mathf.Lerp(l, x.r, 0.5f), Mathf.Lerp(l, x.g, 0.5f), Mathf.Lerp(l, x.b, 0.5f), x.a);
        }

        public static Color Hex(string hex)
        {
            if (hex != null && ColorUtility.TryParseHtmlString(hex.StartsWith("#") ? hex : "#" + hex, out var c)) return c;
            return Color.magenta;
        }

        /// <summary>The sky's clouds as the sky shader takes them (OLD_SkyClouds): their kind, how much of the sky they cover
        /// (0 to 1), how dark their undersides are (0 to 1), and how high the layer is.</summary>
        public static Vector4 Deck(CloudKind kind, float cover, float dark, float km) => new Vector4((float)kind, cover, dark, km);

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
                    if (time == TimeOfDay.Dawn)
                    {
                        // Page 2's Saturday morning, as frame 2 paints it (docs/NINE_LEVELS.md: "early morning, the sun
                        // lower than painted"): a pale, hazy blue-grey sky (frame 2 #99A3AF overhead, #CABDB3 at the
                        // horizon), the low sun gold on the corn tops (#A47B42) and the car, warm brown shade. The lilac
                        // dawn came out a third too dark and with no gold in it in the Unity check of 30 Nov 2026 (L* 39
                        // against frame 2's 55). The sun is up in the east-north-east, behind the panel's camera on the
                        // return leg, so it lights the side of the car the frame sees.
                        // (The sky cooled and brightened after the second check: it measured cream, b* +6, against frame
                        // 2's pale blue-white, b* -3; the land matched frame 2's gold exactly, so the grade stays.)
                        // (Third check: still cream, b* +5; a bluer zenith and a whiter horizon.)
                        p.SkyTop = Hex("#8CA9D4"); p.SkyHorizon = Hex("#D8D9DB"); p.SkyGround = Hex("#8E7458");
                        p.SunColor = Hex("#FFCB8E"); p.SunIntensity = 2.3f; p.AmbientColor = Hex("#8E8072"); p.ShadowTint = Hex("#64544A");
                        p.SunDirection = new Vector3(-0.74f, -0.26f, -0.62f); p.FogColor = Hex("#DACBB6");
                        p.GradeTint = Hex("#FFF8EE"); p.GradeSaturation = 0.8f; p.Exposure = 0.95f; p.Contrast = 1.15f;
                        // (The haze thinned, from 250 m to 6 km, 1 Dec 2026: from 60 m to 1.5 km it washed the corn and the
                        // far trees pale in the owner's recording, where frame 2 has the trees dark and crisp, #494433.)
                        p.Stars = 0f; p.FogStart = 250f; p.FogEnd = 6000f;
                        // Frame 2's fair-weather heaps on the pale blue, their sunward sides lit gold, grey underneath.
                        p.Clouds = Deck(CloudKind.Heaps, 0.34f, 0.3f, 1.4f);
                    }
                    break;
                case "albuquerque":
                    if (time == TimeOfDay.Dawn)
                    {
                        // Page 7's first light (docs/NINE_LEVELS.md, frame 7 re-lit from dusk): a pink dawn over the
                        // Sandias, the mountains black against it, the adobe walls glowing pink, the shade still blue.
                        p.SkyTop = Hex("#6878A6"); p.SkyHorizon = Hex("#F0A4A0"); p.SkyGround = Hex("#5E4E58");
                        p.SunColor = Hex("#FFB4A0"); p.SunIntensity = 0.9f; p.AmbientColor = Hex("#8A7C98"); p.ShadowTint = Hex("#4A4A78");
                        // (The sun 3 degrees up due east, behind the Sandias' highest part, as frame 7 has it: at 7 degrees
                        // in the east-south-east it stood clear of their end, a disc at the panel's edge; 2 Dec 2026.)
                        p.SunDirection = new Vector3(-0.995f, -0.052f, 0.087f); p.FogColor = Hex("#D8A0A4");
                        p.GradeTint = Hex("#FFF0F2"); p.GradeSaturation = 0.9f; p.Exposure = 1.05f; p.Contrast = 1.05f;
                        // (A thinner haze, from 150 m to 5 km: at 60 m to 1.8 km it washed the Sandias out to the sky's pink,
                        // where frame 7 has them standing clear; 1 Dec 2026.)
                        p.Stars = 0.05f; p.Moon = false; p.Headlights = true; p.FogStart = 150f; p.FogEnd = 5000f; p.PrintLut = "day";
                        // Frame 7's broken layer lit pink and orange from under by the sun below the Sandias.
                        p.Clouds = Deck(CloudKind.Layered, 0.52f, 0.35f, 3.5f);
                    }
                    break;
                case "storm":
                    // Page 4 under the supercell (docs/NINE_LEVELS.md, frame 4): the afternoon gone dark green-black, a
                    // little light left low at the horizon, the plain dim and close, the headlights doing what they can.
                    // Lightning lights it all for a moment (StormFlash). The sun is behind the cloud: no sharp highlight
                    // (it stood as a white blot in the Kestrel's rear window, Unity tour3, 14 Dec 2026).
                    // (The fill #4A504E and sun 0.3 were set while the game sent the globals unconverted, three to seven
                    // times too strong (LEARNINGS G17). Sent right, the land was L* 16 to 19 where frame 4's is 32, the wet
                    // road near the car 3 where it is 26, the car 8 to 13 where it is 24, the sky 21 to 26 where it is 28
                    // (Unity tour3). Fill #6E7472, sun 0.6 and film 1.25 give the preview land 31, road 19, car 23, sky 32.)
                    p.SkyTop = Hex("#232D2C"); p.SkyHorizon = Hex("#56645E"); p.SkyGround = Hex("#33352C");
                    p.SunColor = Hex("#B4C2AE"); p.SunIntensity = 0.6f; p.SunSoft = 0.6f; p.AmbientColor = Hex("#6E7472");
                    p.ShadowTint = Hex("#262E2C");
                    p.SunDirection = new Vector3(0.3f, -0.8f, 0.5f); p.FogColor = Hex("#3A4042");
                    p.GradeTint = Hex("#EEF0EC"); p.GradeSaturation = 0.75f; p.Exposure = 1.25f; p.Contrast = 1.1f;
                    // (Frame 4 sees the plain to the horizon under the storm, its grass brown, #554543 far off: the haze
                    // ended the world at 260 m in the owner's recording of 1 Dec 2026, and the green grade and fill turned the
                    // grass green. A slate haze to 1.6 km, the grade and fill neutral.)
                    p.FogStart = 60f; p.FogEnd = 1600f; p.Stars = 0f; p.Headlights = true;
                    // Frame 4's roof of the supercell, low, heavy and lumped, the light coming in under it at the horizon.
                    // (Its undersides half as bright as the light under it, as frame 4's darkest cloud: at 0.82 they were
                    // near black.)
                    p.Clouds = Deck(CloudKind.Storm, 0.95f, 0.55f, 0.9f);
                    break;
                case "rain":
                    // Page 3's Saturday morning rain over the Mississippi (docs/NINE_LEVELS.md, frame 3): a low grey sky
                    // a little lighter at the horizon, no sun to speak of, the far bank lost in the rain's haze, the colour
                    // drained but for the car's red.
                    p.SkyTop = Hex("#5C646E"); p.SkyHorizon = Hex("#9CA2A4"); p.SkyGround = Hex("#5E6260");
                    p.SunColor = Hex("#D8DCE0"); p.SunIntensity = 0.55f; p.AmbientColor = Hex("#8A9098"); p.ShadowTint = Hex("#4E5660");
                    p.SunDirection = new Vector3(0.2f, -0.9f, 0.4f); p.FogColor = Hex("#8E9496");
                    p.GradeTint = Hex("#F2F4F6"); p.GradeSaturation = 0.72f; p.Exposure = 1.05f; p.Contrast = 1.05f;
                    p.FogStart = 30f; p.FogEnd = 1100f; p.Stars = 0f; p.Headlights = true;
                    p.SunSoft = 0.5f;   // the sun lost in the rain deck: broad highlights, no glints
                    // Frame 3's low rain deck, grey and ragged, lighter toward the horizon.
                    p.Clouds = Deck(CloudKind.RainDeck, 1f, 0.5f, 0.7f);
                    break;
                case "chicago":
                    // Page 1, Friday sunset over a burning city (docs/NINE_LEVELS.md, frame 1): a lilac-grey sky going
                    // to a smoky orange low in the west, the sun on the horizon just left of the towers (west, 4 degrees
                    // up), a warm brown haze the skyline stands in, the shade cool lilac.
                    // (1 Dec 2026, from the owner's recording beside frame 1: the sky lighter, a lilac grey #9C99A7, and the
                    // haze lilac-grey, as the skyline stands in it (#847477), not a brown from 80 m that buried the city.)
                    p.SkyTop = Hex("#8E8CA2"); p.SkyHorizon = Hex("#F29A5E"); p.SkyGround = Hex("#6E5A54");
                    // (The fill #7E6E78 was tuned before the globals went linear (LEARNINGS G17). Sent right, with the sun
                    // 4 degrees up and the corn's shadow over the road, it left the road nearly black in Unity, L* 0.3 to
                    // 1.2 by the car, where frame 1's road is 37 and its car 22 (Unity tour4, 14 Dec 2026). #CAB0C0, the
                    // same lilac 1.6 times as bright, puts the car at 22 and the road at 15 to 26 in the preview.)
                    p.SunColor = Hex("#FF9E5E"); p.SunIntensity = 1.5f; p.AmbientColor = Hex("#CAB0C0"); p.ShadowTint = Hex("#4A3E58");
                    p.SunDirection = new Vector3(0.9965f, -0.0698f, 0.0348f); p.FogColor = Hex("#9A8488");
                    p.GradeTint = Hex("#FFF0E6"); p.GradeSaturation = 0.9f; p.Exposure = 0.95f; p.Contrast = 1.15f;
                    p.FogStart = 250f; p.FogEnd = 6000f; p.Stars = 0f; p.Headlights = false;
                    // Frame 1's broken layer of stratocumulus, lit orange from under on the sun's side, lilac away from it.
                    p.Clouds = Deck(CloudKind.Layered, 0.58f, 0.35f, 2.5f);
                    // Frame 1's city burning: five columns of smoke over the towers and the mills (Level01Skyway's
                    // skyline, 285 to 325 degrees, and mills, 246 to 281), leaning north on the wind.
                    p.Smoke = new Vector4(250f, 318f, 5f, 0.8f);
                    break;
                case "oklahoma":
                case "oklahoma_night":
                    // Storm green by day; dark grey-green plains and brown-grey dirt at night (L7's ground).
                    p.Grass = time == TimeOfDay.Night ? Hex("#343B36") : Hex("#7C9A5A");
                    p.Dirt = time == TimeOfDay.Night ? Hex("#463F38") : Hex("#9A7A55");
                    if (time != TimeOfDay.Night) p.GradeTint = Hex("#E8F2E0");
                    break;
                case "caprock_panel":
                    // Page 6's panel (frame 5: the Coronet side-on, its flank lit under the Milky Way). The road there runs
                    // back south-west under the caprock, so the night's moon, behind the car for the drive north, lit the
                    // far side and left the near flank a dark shape against the sky. Eased round over the switchbacks
                    // (Level06Caprock's LookTo), it stands behind June's camera, a little ahead of the car: it lights the
                    // flank the panel sees (its middle L* 16 in the preview, from 5) and the tail the chase camera sees on the
                    // way there. Never in either view.
                    p = For("oklahoma_night", time);
                    p.SunDirection = new Vector3(0.21f, -0.6f, -0.77f);
                    break;
                case "texas":
                    p.GradeTint = Hex("#FFE7B8");
                    p.Grass = Hex("#B59A52");
                    if (time == TimeOfDay.Dusk)
                    {
                        // Page 5's last blue light (docs/NINE_LEVELS.md: frame 6 re-lit; the sun set at 19:05, the
                        // station's last bulb coming on): a deep blue overhead going to an ember afterglow low in the west,
                        // the land lit by the sky, cool and dim, the sun's last warm rim grazing in from behind the
                        // horizon. The headlights on.
                        // (The Unity check of 30 Nov 2026 found a magenta-pink wash over the lower frame, a* 10 to 13, and the
                        // ground still lit: the haze and the grade made blue-grey and neutral, the afterglow orange, the
                        // ground darker, toward L* 20.)
                        // (That check saw the fill sent unconverted, three times as strong as it reads now (LEARNINGS G17).
                        // Sent right, the land near the car was L* 6 under an L* 52 sky, a black ground the Dust Kings rode
                        // out of unseen (Unity tour3, 14 Dec 2026). The fill #7A84B4, from #545C7E, puts it at 18: two
                        // stops under the sky, as the land under a blue-hour sky is.)
                        p.SkyTop = Hex("#26335E"); p.SkyHorizon = Hex("#E8955A"); p.SkyGround = Hex("#3E3836");
                        p.SunColor = Hex("#FFA06A"); p.SunIntensity = 0.42f; p.AmbientColor = Hex("#7A84B4"); p.ShadowTint = Hex("#30324E");
                        p.SunDirection = new Vector3(0.9f, -0.06f, 0.42f); p.FogColor = Hex("#6C7088");
                        p.GradeTint = Hex("#F2F2F6"); p.GradeSaturation = 0.85f; p.Exposure = 1f; p.Contrast = 1.05f;
                        p.Grass = Hex("#8E7E58"); p.Stars = 0.12f; p.Headlights = true;
                        p.FogStart = 60f; p.FogEnd = 1400f; p.NeonBoost = new Color(1.6f, 1.6f, 1.6f, 1f);
                        // A few high wisps catching the afterglow.
                        p.Clouds = Deck(CloudKind.Wisps, 0.4f, 0.4f, 7f);
                    }
                    if (time == TimeOfDay.Morning)
                    {
                        // Near noon on the high plains, as L2's Texas frame has it: a clear pale-blue sky going white at
                        // the horizon, the sun high and hard, the land bleached white-gold. (The warm tint over the
                        // morning's blue sky turned it green-grey in the Unity check of 30 Nov 2026.)
                        p.SkyTop = Hex("#6F9FD2"); p.SkyHorizon = Hex("#E4E3DA"); p.SkyGround = Hex("#A89A80");
                        p.SunColor = Hex("#FFF3DE"); p.SunIntensity = 1.6f; p.AmbientColor = Hex("#A8A9A8"); p.ShadowTint = Hex("#6A6672");
                        p.SunDirection = new Vector3(-0.3f, -0.85f, 0.43f); p.FogColor = Hex("#DDD8C6");
                        p.GradeTint = Hex("#FFF6E8"); p.GradeSaturation = 0.85f; p.Exposure = 0.95f; p.Contrast = 1.1f;
                    }
                    break;
                case "new_mexico":
                    p.GradeTint = Hex("#E4F4F0");
                    p.Dirt = Hex("#C48A5E");
                    break;
                case "arizona":
                    p.GradeTint = Hex("#F7DDE6");
                    p.Dirt = Hex("#C98A7A");
                    if (time == TimeOfDay.Morning)
                    {
                        // Page 8's late morning in Black Canyon (docs/NINE_LEVELS.md, frame 8 re-lit: "hard sun, a white
                        // sky at the horizon, heat shimmer"): a deep desert blue overhead, paler low down, the sun high in
                        // the south-east and hard, short blue shadows, the red rock and the saguaros' green strong in it.
                        // Frame 8's colours and contrast kept within the new hour (owner, 1 Dec 2026: "the look doesn't
                        // match with the look art references"): the recording showed a milky white haze from 200 m (fog
                        // #E8E2D6, a white horizon, a grey fill of #A9A6A2) that washed the cliffs out and flattened it
                        // all. Desert air is clear, and blue far off, so the haze is a thin blue a long way out, and the
                        // shade is deep.
                        p.SkyTop = Hex("#3C6CB4"); p.SkyHorizon = Hex("#B9CCDE"); p.SkyGround = Hex("#9A6A4E");
                        p.SunColor = Hex("#FFF2DC"); p.SunIntensity = 2.2f; p.AmbientColor = Hex("#7E8494"); p.ShadowTint = Hex("#4A4E72");
                        p.SunDirection = new Vector3(-0.32f, -0.82f, 0.47f); p.FogColor = Hex("#A8BAD0");
                        p.GradeTint = Hex("#FFF6EE"); p.GradeSaturation = 1.12f; p.Exposure = 1f; p.Contrast = 1.22f;
                        p.Grass = Hex("#8E8650"); p.Dirt = Hex("#A8603E"); p.FogStart = 500f; p.FogEnd = 20000f;
                        // (FogEnd 20 km: the land 2.8 km off hazes about as much as the red cliffs' horizon ring there,
                        // 0.16 (HorizonPlan). At 9 km, until 15 Dec 2026, the plateaus at the canyon's mouth stood as pale
                        // lilac sheets in front of the full red cliffs behind them: preview, page 8 at 3,200 m.)
                        // Small desert cumulus, high-based and white, scattered over the deep blue.
                        p.Clouds = Deck(CloudKind.Heaps, 0.22f, 0.22f, 2.4f);
                    }
                    break;
                case "california":
                    p.GradeTint = Hex("#FFE2C8");
                    if (time == TimeOfDay.GoldenHour)
                    {
                        // Page 9's last chase across Los Angeles, 17:00 to 18:00: the sun low in the west-south-west, gold
                        // through the haze, long shadows across the freeway.
                        p.SkyTop = Hex("#5E86B8"); p.SkyHorizon = Hex("#F2C79A"); p.SkyGround = Hex("#9C8068");
                        p.SunColor = Hex("#FFC98E"); p.SunIntensity = 1.9f; p.AmbientColor = Hex("#9A8E88"); p.ShadowTint = Hex("#5A5878");
                        p.SunDirection = new Vector3(0.85f, -0.21f, 0.49f); p.FogColor = Hex("#E8C6A4");
                        p.GradeTint = Hex("#FFF2E2"); p.GradeSaturation = 1f; p.Exposure = 1f; p.Contrast = 1.08f;
                        p.FogStart = 150f; p.FogEnd = 2600f;
                        p.Clouds = Deck(CloudKind.Wisps, 0.42f, 0.3f, 8f);
                    }
                    if (time == TimeOfDay.Dusk)
                    {
                        // The pier at 18:29 (docs/NINE_LEVELS.md, frame 9: "the sun on the water"): the sun touching the
                        // sea to the south-west, orange going to rose overhead, the water a sheet of light under it.
                        p.SkyTop = Hex("#5A5E92"); p.SkyHorizon = Hex("#FFB070"); p.SkyGround = Hex("#6E5A5A");
                        p.SunColor = Hex("#FFB27A"); p.SunIntensity = 1.4f; p.AmbientColor = Hex("#8A7C8E"); p.ShadowTint = Hex("#4E4A72");
                        p.SunDirection = new Vector3(0.7f, -0.04f, 0.71f); p.FogColor = Hex("#F0A880");
                        p.GradeTint = Hex("#FFF0E6"); p.GradeSaturation = 1.05f; p.Exposure = 1.05f; p.Contrast = 1.05f;
                        p.FogStart = 120f; p.FogEnd = 3600f; p.Headlights = true;
                        // Frame 9's clear sunset over the sea: thin high wisps lit orange.
                        p.Clouds = Deck(CloudKind.Wisps, 0.36f, 0.3f, 8f);
                    }
                    break;
            }
            return p;
        }

        /// <summary>
        /// A lightning flash's light (page 4): the storm's plain lit blue-white from above for a moment, the haze pushed
        /// back to the horizon so the road ahead shows.
        /// </summary>
        public static LookPreset StormFlash(LookPreset storm)
        {
            var p = storm;
            p.SkyTop = Hex("#8A96A8"); p.SkyHorizon = Hex("#C8D2DC"); p.SkyGround = Hex("#6A6E66");
            p.SunColor = Hex("#E8F0FF"); p.SunIntensity = 1.8f; p.AmbientColor = Hex("#A8B4C4");
            p.SunDirection = new Vector3(-0.2f, -0.95f, 0.2f); p.FogColor = Hex("#6E7A80");
            p.FogStart = 200f; p.FogEnd = 3000f; p.Exposure = 1.25f;
            return p;
        }

        /// <summary>A cloud cover with no cloud in it: OLD_SkyClouds' threshold, lerp(0.64, 0.36, cover), over the noise's top (1).</summary>
        private const float ClearSky = -1.5f;

        /// <summary>Between two looks, a share t of the way (colours, light, haze, stars and film; the rest as a has them).</summary>
        public static LookPreset Lerp(LookPreset a, LookPreset b, float t)
        {
            // What can't blend (the moon, the headlights, the print's colour table, the stars' turn) is b's from halfway:
            // it was a's to the end, and page 7's dawn kept the night's moon and print (Unity check, 1 Dec 2026).
            var p = t < 0.5f ? a : b;
            p.SkyTop = Color.Lerp(a.SkyTop, b.SkyTop, t); p.SkyHorizon = Color.Lerp(a.SkyHorizon, b.SkyHorizon, t);
            p.SkyGround = Color.Lerp(a.SkyGround, b.SkyGround, t); p.SunColor = Color.Lerp(a.SunColor, b.SunColor, t);
            p.AmbientColor = Color.Lerp(a.AmbientColor, b.AmbientColor, t); p.FogColor = Color.Lerp(a.FogColor, b.FogColor, t);
            p.SunIntensity = Mathf.Lerp(a.SunIntensity, b.SunIntensity, t); p.SunSoft = Mathf.Lerp(a.SunSoft, b.SunSoft, t);
            p.SunDirection = Vector3.Slerp(a.SunDirection, b.SunDirection, t);
            p.FogStart = Mathf.Lerp(a.FogStart, b.FogStart, t); p.FogEnd = Mathf.Lerp(a.FogEnd, b.FogEnd, t);
            p.Exposure = Mathf.Lerp(a.Exposure, b.Exposure, t);
            p.Contrast = Mathf.Lerp(a.Contrast, b.Contrast, t);
            p.ShadowTint = Color.Lerp(a.ShadowTint, b.ShadowTint, t); p.GradeTint = Color.Lerp(a.GradeTint, b.GradeTint, t);
            p.GradeSaturation = Mathf.Lerp(a.GradeSaturation, b.GradeSaturation, t);
            p.LeafGrey = Mathf.Lerp(a.LeafGrey, b.LeafGrey, t);
            p.Stars = Mathf.Lerp(a.Stars, b.Stars, t);
            // Two kinds of cloud can't blend either, but they mustn't swap in a frame: page 7's night wisps became its
            // dawn layer halfway between 2,300 and 3,300 m, a sky of stars filling with pale streaks in one second
            // (checker's Unity dawn drive at beb05cc, 15 Dec 2026). So the one thins away to clear sky by halfway
            // (a cover under 0 puts the shader's threshold over the noise's top) and the other gathers from it.
            float cover = a.Clouds.x == b.Clouds.x ? Mathf.Lerp(a.Clouds.y, b.Clouds.y, t)
                        : t < 0.5f ? Mathf.Lerp(a.Clouds.y, ClearSky, t * 2f) : Mathf.Lerp(ClearSky, b.Clouds.y, t * 2f - 1f);
            p.Clouds = new Vector4(p.Clouds.x, cover, Mathf.Lerp(a.Clouds.z, b.Clouds.z, t), Mathf.Lerp(a.Clouds.w, b.Clouds.w, t));
            return p;
        }

        // DIAG (diag-grass-capture only, not for art): the look sweep. -diagLook "night:<sun>,<ambient hex>,<exposure>[,<grade tint hex>]" sets
        // those on the Night preset, -diagLook "day:<exposure>,<contrast>[,<ambient hex>,<grade saturation>]" those on the Afternoon preset, exactly as
        // editing the values in Base would.
        private static readonly string DiagLook = DiagLookArg();   // read once, not on every palette fetch

        private static string DiagLookArg()
        {
            var args = System.Environment.GetCommandLineArgs();
            int i = System.Array.IndexOf(args, "-diagLook");
            return i >= 0 && i + 1 < args.Length ? args[i + 1] : null;
        }

        private static void DiagOverride(TimeOfDay time, ref LookPreset p)
        {
            if (DiagLook == null) return;
            var ci = System.Globalization.CultureInfo.InvariantCulture;
            string a = DiagLook;
            if (a.StartsWith("night:") && time == TimeOfDay.Night)
            {
                var v = a.Substring(6).Split(',');
                p.SunIntensity = float.Parse(v[0], ci); p.AmbientColor = Hex(v[1]); p.Exposure = float.Parse(v[2], ci);
                if (v.Length > 3) p.GradeTint = Hex(v[3]);
                Debug.Log($"[DiagLook] night: SunIntensity {p.SunIntensity}, AmbientColor #{ColorUtility.ToHtmlStringRGB(p.AmbientColor)}, Exposure {p.Exposure}, GradeTint #{ColorUtility.ToHtmlStringRGB(p.GradeTint)}");
            }
            else if (a.StartsWith("day:") && time == TimeOfDay.Afternoon)
            {
                var v = a.Substring(4).Split(',');
                p.Exposure = float.Parse(v[0], ci); p.Contrast = float.Parse(v[1], ci);
                if (v.Length > 3) { p.AmbientColor = Hex(v[2]); p.GradeSaturation = float.Parse(v[3], ci); }
                Debug.Log($"[DiagLook] day: Exposure {p.Exposure}, Contrast {p.Contrast}, AmbientColor #{ColorUtility.ToHtmlStringRGB(p.AmbientColor)}, GradeSaturation {p.GradeSaturation}");
            }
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
                Clouds = Deck(CloudKind.Layered, 0.5f, 0.3f, 3f),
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
                    // (And dimmed, 30 Nov 2026: in the game's own frames the deepest shade sat at L* 19 to 21 against
                    // the references' 14 to 16. #8C766A put it at 15 to 17, the middle no lower than 40.)
                    p.SunColor = Hex("#FFBC78"); p.SunIntensity = 2.6f; p.AmbientColor = Hex("#8C766A"); p.ShadowTint = Hex("#6C5446");
                    p.SunDirection = new Vector3(0.56f, -0.2f, 0.8f); p.FogColor = Hex("#D9A673"); p.GradeTint = Color.white;
                    p.FogStart = 60f; p.FogEnd = 1500f;
                    // The look test against L1, L10 and L2's Illinois frame (tools/preview/look_test.py, 29 Nov 2026):
                    // the frame came out half again as saturated as they are (chroma 28 against 15 to 21), too yellow
                    // and too red, and its shadows a little lifted. Saturation down, contrast up. Then measured in the
                    // game's own frames (a Linux player at Medium, 30 Nov 2026), which the preview had read too contrasty:
                    // still flat (the brightest twentieth L* 69 against the references' 74 to 81, spread 17 to 18 against
                    // 20 to 22). Of the exposures and contrasts tried there, 0.90 and 1.2 put both inside the references'
                    // spread (1.3 overshot to 84); with the fill above dimmed and saturation 0.74 (warmth b* 17 against
                    // 18, the references 12 to 16), 7 measures off of 36 became 1.
                    p.Exposure = 0.90f; p.GradeSaturation = 0.74f; p.Contrast = 1.2f;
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
                    // to #10141A at the horizon) over a dark warm-grey land, moonlight cool and faint. In the game's own
                    // frame (29 Nov 2026) a brighter moon and film (0.55, 1.9) lit the land like a grey day and washed
                    // the sky lilac; the look test then found the violet light and grade that followed too blue and too
                    // magenta (b* -10 and a* 5 against -5 and 2): the light and grade are a neutral grey-blue now. How
                    // bright is from the game's own frames (a Linux player at Medium, 30 Nov 2026), not the cloud
                    // preview, which has no headlights and lit the land a third as bright as the game does (tuned to
                    // it, at 0.36, #474A52 and 1.3, the game's land was L* 30 against the references' 10 to 15 and its
                    // middle 20 against 10). Of three tried in the game, the moon at 0.26 and the film at 1.0 came
                    // nearest (middle 11 to 12, the brightest twentieth 26 against 27, the land 15 to 16); then the moon
                    // at 0.24, a little more fill and a faintly rose grade nudged the deepest shade and the red-green
                    // toward the references' (L* 2.1 to 2.6 against 3 to 4, a* 1.4 against 2).
                    // All of that was measured while the game sent its global colours unconverted, the fill seven times
                    // too strong (LEARNINGS G17). Sent right, the land fell to L* 5 and the Coronet from behind was a black
                    // shape (Unity tour3, 14 Dec 2026). Of five tried in the preview, now as the game lights it, the moon
                    // at 0.36, the fill #5A5E68 and the film 1.2 put the middle at L* 12.8 and 8.0 against L7's 10.1 and
                    // the land at 13.5 against 10 to 15 (6 measures off of 24; 11 before).
                    p.SkyTop = Hex("#13161D"); p.SkyHorizon = Hex("#2B3039"); p.SkyGround = Hex("#0A0B0E");
                    p.SunColor = Hex("#BCC3D2"); p.SunIntensity = 0.36f; p.AmbientColor = Hex("#5A5E68"); p.ShadowTint = Hex("#1C1E25");
                    // The moon behind the car, 37 degrees up: it stood ahead of it on both night pages, so the chase camera saw
                    // the Coronet's tail and boot unlit, a black shape (L* 2 in Unity tour4, 14 Dec 2026, where L7 lights its
                    // car to 35 to 45 over land at 10). Behind, it lights the tail on four fifths of page 6's road before its
                    // panel and of page 7's before the dawn: its middle L* 15 in the preview, from 7 to 9. (Page 6's panel turns
                    // it round again for frame 5: "caprock_panel".)
                    p.SunDirection = new Vector3(-0.3f, -0.6f, 0.74f); p.FogColor = Hex("#1B1E24"); p.GradeTint = Hex("#F2EDEE");
                    p.Stars = 1f; p.Moon = true; p.Headlights = true;
                    // The grass and leaves at half their colour, as the land is (Land, Moonlit): at their full colour page 6's
                    // verges stood an orange-gold under the stars beside its grey-beige fields (preview, 15 Dec 2026).
                    p.LeafGrey = 0.5f;
                    // The look test (owner, 29 Nov 2026: "Run a look test against the key art references and fix all the
                    // issues"): L7 and L2's night frame fill their skies with the Milky Way rising diagonally across the
                    // view; the game's ran up behind the car, and the chase camera sees only the lowest 12 degrees of sky
                    // ahead. Turned so the band rises from the horizon 24 degrees left of the road at 36 degrees across the
                    // view, every constellation still 17 degrees or more above the horizon (June's shots turn to them).
                    p.SkyTurn = new Vector3(5f, -30f, -30f);
                    // (The camera stays at its own height at night: lowered to 1.5 m to show more sky, the car stood
                    // in front of the road ahead; owner, 30 Nov 2026: "the road ahead is not visible, the car is
                    // blocking the view. It was good before.")
                    p.FogStart = 60f; p.FogEnd = 1100f;
                    p.Exposure = 1.2f;
                    p.PrintLut = "night";
                    // A clear night, as L7 is: a few thin wisps across the stars.
                    p.Clouds = Deck(CloudKind.Wisps, 0.14f, 0.6f, 7f);
                    p.NeonBoost = new Color(2.2f, 2.2f, 2.2f, 1f);
                    break;
            }
            DiagOverride(time, ref p);   // DIAG
            return p;
        }
    }

    /// <summary>
    /// The night sky's fixed points, shared by SkyRig and the cloud preview: directions by azimuth (from +Z toward +X)
    /// and elevation, the Milky Way's plane through Cygnus and Scorpius (as in a real summer sky), and a look's turn of
    /// the whole sky (LookPreset.SkyTurn, Euler degrees in Unity's order: z, then x, then y). Plain float maths: the
    /// preview compiles this file without Unity.
    /// </summary>
    public static class NightSky
    {
        public static Vector3 Dir(float azDeg, float elDeg)
        {
            float az = azDeg * (System.MathF.PI / 180f), el = elDeg * (System.MathF.PI / 180f);
            return new Vector3(System.MathF.Sin(az) * System.MathF.Cos(el), System.MathF.Sin(el), System.MathF.Cos(az) * System.MathF.Cos(el));
        }

        public static readonly Vector3 Cygnus = Dir(64f, 63f);
        public static readonly Vector3 Scorpius = Dir(170f, 20f);

        /// <summary>The Milky Way's plane (its normal), turned as the look turns the sky.</summary>
        public static Vector3 MilkyNormal(LookPreset p)
        {
            Vector3 a = Cygnus, b = Scorpius;
            var n = new Vector3(a.y * b.z - a.z * b.y, a.z * b.x - a.x * b.z, a.x * b.y - a.y * b.x);
            float len = System.MathF.Sqrt(n.x * n.x + n.y * n.y + n.z * n.z);
            return Turn(p.SkyTurn, new Vector3(n.x / len, n.y / len, n.z / len));
        }

        /// <summary>
        /// The galaxy's core, in Sagittarius: on the band 17 degrees from Scorpius toward Cygnus, as the real centre lies
        /// from Antares, turned as the look turns the sky. The Milky Way swells and warms toward it (ComicSkyPaint).
        /// </summary>
        public static Vector3 MilkyCore(LookPreset p)
        {
            Vector3 a = Scorpius, b = Cygnus;
            float dot = a.x * b.x + a.y * b.y + a.z * b.z;
            var t = new Vector3(b.x - a.x * dot, b.y - a.y * dot, b.z - a.z * dot);           // along the band from a
            float len = System.MathF.Sqrt(t.x * t.x + t.y * t.y + t.z * t.z);
            float ang = 17f * (System.MathF.PI / 180f), c = System.MathF.Cos(ang), s = System.MathF.Sin(ang) / len;
            return Turn(p.SkyTurn, new Vector3(a.x * c + t.x * s, a.y * c + t.y * s, a.z * c + t.z * s));
        }

        /// <summary>v turned by Euler angles (degrees) as Unity's Quaternion.Euler turns it: about z, then x, then y.</summary>
        public static Vector3 Turn(Vector3 euler, Vector3 v)
        {
            float d = System.MathF.PI / 180f;
            float cz = System.MathF.Cos(euler.z * d), sz = System.MathF.Sin(euler.z * d);
            float cx = System.MathF.Cos(euler.x * d), sx = System.MathF.Sin(euler.x * d);
            float cy = System.MathF.Cos(euler.y * d), sy = System.MathF.Sin(euler.y * d);
            var a = new Vector3(v.x * cz - v.y * sz, v.x * sz + v.y * cz, v.z);
            var b = new Vector3(a.x, a.y * cx - a.z * sx, a.y * sx + a.z * cx);
            return new Vector3(b.x * cy + b.z * sy, b.y, -b.x * sy + b.z * cy);
        }
    }
}
