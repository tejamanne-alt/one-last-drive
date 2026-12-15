using System.Collections.Generic;
using OneLastDrive.Game.Rendering;
using UnityEngine;
using N = System.Numerics;

namespace OneLastDrive.Game
{
    /// <summary>Conversions between the simulation's System.Numerics types and Unity's.</summary>
    public static class Conv
    {
        public static Vector3 V(N.Vector3 v) => new Vector3(v.X, v.Y, v.Z);
        public static Vector3 V(N.Vector2 xz, float y = 0f) => new Vector3(xz.X, y, xz.Y);
        public static Quaternion Yaw(float yawRadians) => Quaternion.Euler(0f, yawRadians * Mathf.Rad2Deg, 0f);
    }

    /// <summary>
    /// Loads the Blender-built models from Resources (see docs/ASSET_CONTRACT.md), applies the comic
    /// material, hides swap-in damage meshes and finds named nodes. Missing models fall back to a
    /// coloured box of the right size so the game always runs.
    /// </summary>
    public static class ModelLibrary
    {
        private static readonly Dictionary<string, GameObject> _prefabs = new Dictionary<string, GameObject>();
        private static readonly Dictionary<string, ModelMaps> _maps = new Dictionary<string, ModelMaps>();
        private static readonly HashSet<string> _missing = new HashSet<string>();

        public static GameObject Prefab(string kit, string name)
        {
            string key = kit + "/" + name;
            if (_prefabs.TryGetValue(key, out var p)) return p;
            p = Resources.Load<GameObject>("Models/" + key);
            if (p == null && _missing.Add(key)) Debug.LogWarning("[OneLastDrive] Missing model " + key + "; using a placeholder box.");
            _prefabs[key] = p;
            return p;
        }

        /// <summary>
        /// A textured model's maps, saved beside it as &lt;name&gt;_color, _normal and _surface (the Meshy models; see
        /// docs/ASSET_CONTRACT.md). Null for the atlas-coloured models.
        /// </summary>
        public static ModelMaps MapsOf(string kit, string name)
        {
            string key = kit + "/" + name;
            if (_maps.TryGetValue(key, out var m)) return m;
            var color = Resources.Load<Texture2D>("Models/" + key + "_color");
            m = color == null ? null : new ModelMaps
            {
                Color = color,
                Normal = Resources.Load<Texture2D>("Models/" + key + "_normal"),
                Surface = Resources.Load<Texture2D>("Models/" + key + "_surface"),
                Lenses = MetaOf(kit, name).lenses,
            };
            _maps[key] = m;
            return m;
        }

        /// <summary>
        /// The few manifest fields the game reads (&lt;name&gt;.json beside the model; see docs/ASSET_CONTRACT.md).
        /// Defaults when a model has no manifest.
        /// </summary>
        [System.Serializable]
        public sealed class Meta
        {
            public float height;
            public bool skinned;
            public float arm_clear;   // degrees out from straight down that a skinned model's arms hang
            public string holds;      // the hand ("left" or "right") holding something modelled in it, kept low
            public Deck deck;         // vehicles: the top of the body along its length (riders lie on it)
            public Letters[] lettering;   // words on the model's faces (a sign's), set as lettering in front of them
            public float[] size;          // its size as built (width, height, length), metres
            public Fit fit;               // vehicles: the size the upgrades built for one car take on it
            public float[] spans;         // those upgrades: the spans (width, height, length) a fit is measured against
            public bool lenses;           // vehicles: the surface map's red marks the lamps' lenses, which glow
        }

        /// <summary>
        /// The size (metres: width, height, length; 0 keeps the part's own) that the upgrades built for one car take on
        /// this one, measured off its body at export (kit_lib.upgrade_fit): the door armour between the arches, the bars
        /// over each side window (the two frames sill to sill apart, leaning in with the glass by cage_lean degrees;
        /// length 0 when it has no side glass to bar) and the windscreen guard.
        /// </summary>
        [System.Serializable]
        public sealed class Fit
        {
            public float[] armor, cage, windshield;
            public float cage_lean;
        }

        /// <summary>
        /// Words on a model, as its manifest gives them: the text, where its middle is (model space, metres, in front of
        /// the face it's on), how tall a line of it is (metres) and its colour.
        /// </summary>
        [System.Serializable]
        public sealed class Letters
        {
            public string text, color;
            public float[] at;
            public float size;
        }

        /// <summary>
        /// A vehicle's top, from the manifest (kit_lib.deck_profile): its height every <see cref="step"/> metres from
        /// z0 forward, along the centre line and at <see cref="side_x"/> either side. The game can't measure the
        /// model itself, as meshes import unreadable.
        /// </summary>
        [System.Serializable]
        public sealed class Deck
        {
            public float z0, step, side_x;
            public float[] mid, side;

            public bool Valid => mid != null && mid.Length > 1 && step > 0f;

            /// <summary>Height of the top at <paramref name="z"/> metres along (model space), on the centre line or the side.</summary>
            public float At(float z, bool atSide = false)
            {
                var a = atSide && side != null && side.Length == mid.Length ? side : mid;
                float f = Mathf.Clamp((z - z0) / step, 0f, a.Length - 1.001f);
                int i = (int)f;
                return Mathf.Lerp(a[i], a[i + 1], f - i);
            }

            public float Front => z0 + step * (mid.Length - 1);
        }

        private static readonly Dictionary<string, Meta> _meta = new Dictionary<string, Meta>();

        public static Meta MetaOf(string kit, string name)
        {
            string key = kit + "/" + name;
            if (_meta.TryGetValue(key, out var m)) return m;
            var text = Resources.Load<TextAsset>("Models/" + key);
            m = null;
            if (text != null)
            {
                try { m = JsonUtility.FromJson<Meta>(text.text); }
                catch (System.ArgumentException) { m = null; }
            }
            m = m ?? new Meta();
            if (m.arm_clear <= 0f) m.arm_clear = 7f;
            _meta[key] = m;
            return m;
        }

        public static string KitOf(string model)
        {
            if (model == null) return "route66";
            if (OneLastDrive.Core.VehicleCatalog.Exists(model) || model.StartsWith("wreck_") || model == "halvorsen_trailer") return "cars";
            switch (model)
            {
                case "cal": case "june": case "gang_rider":
                case "zombie_shambler": case "zombie_runner": case "zombie_bloater": case "zombie_brute":
                case "zombie_waitress": case "zombie_student": case "zombie_attendant":
                    return "characters";
            }
            if (OneLastDrive.Core.UpgradeCatalog.Get(model) != null) return "upgrades";
            return "route66";
        }

        /// <summary>
        /// Instantiates a model under a fresh root. The root is what callers move; the model inside
        /// is corrected for facing and scale if an import setting ever went astray.
        /// </summary>
        public static GameObject Spawn(string kit, string name, Transform parent, Vector3 fallbackSize)
        {
            var root = new GameObject(name);
            if (parent != null) root.transform.SetParent(parent, false);
            var prefab = Prefab(kit, name);
            if (prefab == null)
            {
                var box = GameObject.CreatePrimitive(PrimitiveType.Cube);
                Object.Destroy(box.GetComponent<Collider>());
                box.name = "Body";
                box.transform.SetParent(root.transform, false);
                box.transform.localScale = fallbackSize;
                box.transform.localPosition = new Vector3(0f, fallbackSize.y * 0.5f, 0f);
                ComicMaterials.Apply(box.GetComponent<Renderer>(), new Color(0.8f, 0.4f, 0.8f), Color.white, Color.white);
                return root;
            }
            var model = Object.Instantiate(prefab, root.transform, false);
            model.name = "Model";
            model.transform.localPosition = Vector3.zero;
            model.transform.localRotation = Quaternion.identity;
            Sanitize(model, SizeOf(kit, name, fallbackSize));
            var maps = MapsOf(kit, name);
            foreach (var r in model.GetComponentsInChildren<Renderer>(true))
            {
                if (maps != null) r.gameObject.AddComponent<ModelTexture>().Maps = maps;
                if (r is SkinnedMeshRenderer smr) LooseBounds(smr);
                ComicMaterials.ApplyDefault(r);
            }
            HideSwaps(model.transform);
            AddLods(model);
            Letter(root.transform, MetaOf(kit, name));
            return root;
        }

        /// <summary>
        /// A model's lettering (Meta.lettering), in the comic's hand-lettered face: the part-built kit's faces are
        /// material swatches, tiled, which can't carry words (the DINER sign stood blank in the Unity check of
        /// 30 Nov 2026). Facing the way the model faces (+Z), as the root turns and scales it.
        /// </summary>
        private static void Letter(Transform root, Meta meta)
        {
            if (meta.lettering == null) return;
            const int px = 96;
            foreach (var l in meta.lettering)
            {
                if (string.IsNullOrEmpty(l.text) || l.at == null || l.at.Length < 3 || l.size <= 0f) continue;
                var go = new GameObject("Lettering");
                go.transform.SetParent(root, false);
                go.transform.localPosition = new Vector3(l.at[0], l.at[1], l.at[2]);
                go.transform.localRotation = Quaternion.Euler(0f, 180f, 0f);   // a text mesh reads from its -Z side
                var tm = go.AddComponent<TextMesh>();
                tm.font = Fonts.Display;
                tm.fontSize = px;
                tm.characterSize = l.size * 10f / px;   // a line of a text mesh is fontSize * characterSize / 10 metres
                tm.anchor = TextAnchor.MiddleCenter;
                tm.alignment = TextAlignment.Center;
                tm.color = Palette.Hex(l.color ?? "#A8271E");
                tm.text = l.text;
                var mr = go.GetComponent<MeshRenderer>();
                mr.sharedMaterial = tm.font.material;
                mr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            }
        }

        /// <summary>
        /// Skinned characters are posed by code, often far from their bind pose (seated, riding, flung, lying down).
        /// Rather than recompute their bounds from the skinned mesh every frame (costly for a horde, and it skins the
        /// ones behind the camera too), give each a fixed box big enough for any pose: a cube 1.6 times the model's
        /// largest half-size round its centre. Measured in the mesh's own bounds space, so it holds whatever that is.
        /// </summary>
        private static void LooseBounds(SkinnedMeshRenderer smr)
        {
            smr.updateWhenOffscreen = false;
            var b = smr.localBounds;
            float r = Mathf.Max(b.extents.x, Mathf.Max(b.extents.y, b.extents.z)) * 1.6f;
            if (r <= 0f) { smr.updateWhenOffscreen = true; return; }
            b.extents = new Vector3(r, r, r);
            smr.localBounds = b;
        }

        /// <summary>Facing and scale sanity: models face +Z and are metres. Fix them if not.</summary>
        private static void Sanitize(GameObject model, Vector3 expected)
        {
            var front = Find(model.transform, "Front");
            if (front != null && front.localPosition.z < -0.05f && Mathf.Abs(front.localPosition.z) > Mathf.Abs(front.localPosition.x))
                model.transform.localRotation = Quaternion.Euler(0f, 180f, 0f);
            if (expected.sqrMagnitude < 0.01f) return;
            var b = LocalBounds(model);
            float size = b.size.magnitude, want = expected.magnitude;
            if (size > want * 30f) model.transform.localScale = Vector3.one * 0.01f;
            else if (size > 0f && size < want / 30f) model.transform.localScale = Vector3.one * 100f;
        }

        public static Bounds LocalBounds(GameObject go)
        {
            var rs = go.GetComponentsInChildren<Renderer>(true);
            if (rs.Length == 0) return new Bounds(Vector3.zero, Vector3.zero);
            var b = rs[0].bounds;
            for (int i = 1; i < rs.Length; i++) b.Encapsulate(rs[i].bounds);
            b.center -= go.transform.position;
            return b;
        }

        /// <summary>
        /// Bounds of the meshes under <paramref name="t"/> (not skinned characters, particles or anything switched off),
        /// in <paramref name="t"/>'s own space.
        /// </summary>
        public static Bounds MeshBounds(Transform t)
        {
            var b = new Bounds();
            bool any = false;
            foreach (var mf in t.GetComponentsInChildren<MeshFilter>(false))
            {
                if (mf.sharedMesh == null || mf.GetComponent<MeshRenderer>() == null) continue;
                var mb = mf.sharedMesh.bounds;
                var m = t.worldToLocalMatrix * mf.transform.localToWorldMatrix;
                for (int i = 0; i < 8; i++)
                {
                    var c = mb.center + Vector3.Scale(mb.extents, new Vector3((i & 1) == 0 ? -1f : 1f, (i & 2) == 0 ? -1f : 1f, (i & 4) == 0 ? -1f : 1f));
                    var p = m.MultiplyPoint3x4(c);
                    if (!any) { b = new Bounds(p, Vector3.zero); any = true; }
                    else b.Encapsulate(p);
                }
            }
            return b;
        }

        public static void HideSwaps(Transform t)
        {
            foreach (var tr in t.GetComponentsInChildren<Transform>(true))
            {
                string n = tr.name;
                if (n.EndsWith(".Damaged") || n.EndsWith(".Cracked")) tr.gameObject.SetActive(false);
            }
        }

        /// <summary>
        /// A model with far versions (the trees, the corn: parts named ".LOD1" and ".LOD2", r66_trees.py) switches between
        /// them by its size on screen, as SceneryView switches the scenery's by distance (10 and 35 of its heights at the
        /// chase camera's field of view).
        /// </summary>
        private static void AddLods(GameObject model)
        {
            var near = new List<Renderer>();
            var mid = new List<Renderer>();
            var far = new List<Renderer>();
            foreach (var r in model.GetComponentsInChildren<Renderer>(true))
            {
                string n = r.gameObject.name;
                if (n.EndsWith(".LOD1")) mid.Add(r);
                else if (n.EndsWith(".LOD2")) far.Add(r);
                else near.Add(r);
            }
            if (mid.Count == 0 && far.Count == 0) return;
            var group = model.AddComponent<LODGroup>();
            // With no middle version (the part-built buildings: "Body.LOD2" only) the whole one holds to about 50
            // heights, as SceneryView has it; an empty middle LOD drew nothing there.
            group.SetLODs(mid.Count == 0
                ? new[] { new LOD(0.04f, near.ToArray()), new LOD(0.004f, far.ToArray()) }
                : new[] { new LOD(0.19f, near.ToArray()), new LOD(0.053f, mid.ToArray()), new LOD(0.004f, far.ToArray()) });
            group.RecalculateBounds();
        }

        public static Transform Find(Transform root, string name)
        {
            if (root == null) return null;
            if (root.name == name) return root;
            for (int i = 0; i < root.childCount; i++)
            {
                var f = Find(root.GetChild(i), name);
                if (f != null) return f;
            }
            return null;
        }

        public static void Paint(GameObject go, Color paint, Color skin, Color cloth, float emission = 1f)
        {
            Paint(go, paint, skin, cloth, emission, Color.white);
        }

        /// <summary>As above, with a tint for textured (Meshy) faces, which paint, skin and cloth don't reach.</summary>
        public static void Paint(GameObject go, Color paint, Color skin, Color cloth, float emission, Color textureTint)
        {
            foreach (var r in go.GetComponentsInChildren<Renderer>(true)) ComicMaterials.Apply(r, paint, skin, cloth, emission, textureTint);
        }

        /// <summary>
        /// A model's size as built (its manifest's), else <paramref name="fallback"/>. (Sanitize judged an import gone
        /// astray against the footprint alone, a metre cube for a model without one, so it took page 9's 48 m pier
        /// sections and roller coaster for an import a hundred times too big and shrank them to nothing; Unity check,
        /// 2 Dec 2026.)
        /// </summary>
        public static Vector3 SizeOf(string kit, string name, Vector3 fallback)
        {
            var s = MetaOf(kit, name).size;
            return s != null && s.Length == 3 ? new Vector3(s[0], s[1], s[2]) : fallback;
        }

        public static Vector3 FootprintSize(string model)
        {
            if (OneLastDrive.Core.PropCatalog.TryGet(model, out var fp)) return new Vector3(fp.Width, fp.Height, fp.Length);
            return Vector3.one;
        }
    }
}
