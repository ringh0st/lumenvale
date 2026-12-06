using UnityEngine;

namespace Lumenvale
{
    /// <summary>
    /// The "art slots" of the game. Every object in a level is built from this.
    ///
    /// SWAPPING IN REAL ART: drag a prefab from an Asset Store pack into one of the
    /// Prefab slots. If a slot is empty, the game builds a simple placeholder shape.
    /// A prefab should be about one tile wide (2 units), stand on y = 0, and face +Z.
    /// </summary>
    [CreateAssetMenu(menuName = "Lumenvale/Level Theme", fileName = "LevelTheme")]
    public sealed class LevelTheme : ScriptableObject
    {
        [Header("Prefabs (leave empty to use placeholder shapes)")]
        [Tooltip("Leave empty for the smooth road. Setting a tile here switches back to square tiles.")]
        public GameObject pathTilePrefab;
        public GameObject mirrorPrefab;
        public GameObject emitterPrefab;
        public GameObject crystalPrefab;
        public GameObject prismPrefab;
        public GameObject cratePrefab;
        public GameObject gatePrefab;
        public GameObject pillarPrefab;
        public GameObject treePrefab;
        public GameObject reedsPrefab;
        public GameObject mushroomPrefab;
        public GameObject lanternPrefab;
        public GameObject lilyPadPrefab;
        public GameObject gemPrefab;
        public GameObject heroPrefab;
        public GameObject palPrefab;

        [Header("Placeholder materials")]
        public Material road;
        public Material ground;
        public Material stone;
        public Material stoneDark;
        public Material water;
        public Material wood;
        public Material mirrorGlass;
        public Material metal;
        public Material crystalAsleep;
        public Material crystalAwake;
        public Material beamCore;
        public Material beamHalo;
        public Material lanternGlow;
        public Material lily;
        public Material lilyFlower;
        public Material gem;
        public Material crate;
        public Material leaves;
        public Material mushroom;
        public Material highlight;
        public Material hero;
        public Material heroAccent;
        public Material skin;
        public Material eye;
        public Material pal;
        public Material firefly;

        /// <summary>Fills every empty material slot with a simple coloured material.</summary>
        public void FillMissingMaterials()
        {
            if (!road) road = Lit("Road", new Color(0.86f, 0.74f, 0.52f), 0.12f);
            if (!ground) ground = Lit("Ground", new Color(0.33f, 0.52f, 0.36f), 0.1f);
            if (!stone) stone = Lit("Stone", new Color(0.66f, 0.72f, 0.58f), 0.15f);
            if (!stoneDark) stoneDark = Lit("StoneDark", new Color(0.27f, 0.34f, 0.31f), 0.1f);
            if (!water) water = Water();
            if (!wood) wood = Lit("Wood", new Color(0.42f, 0.29f, 0.22f), 0.2f);
            if (!mirrorGlass) mirrorGlass = Lit("MirrorGlass", new Color(0.75f, 0.92f, 1f), 0.95f, 0.9f, new Color(0.10f, 0.16f, 0.20f));
            if (!metal) metal = Lit("Metal", new Color(0.95f, 0.76f, 0.35f), 0.7f, 0.8f);
            if (!crystalAsleep) crystalAsleep = Lit("CrystalAsleep", new Color(0.45f, 0.50f, 0.68f), 0.85f, 0.1f, new Color(0.03f, 0.04f, 0.08f));
            if (!crystalAwake) crystalAwake = Lit("CrystalAwake", new Color(0.65f, 0.95f, 1f), 0.9f, 0.1f, new Color(1.2f, 3.2f, 4.0f));
            if (!beamCore) beamCore = Glow("BeamCore", new Color(3.2f, 2.7f, 1.6f), 0f);
            if (!beamHalo) beamHalo = Glow("BeamHalo", new Color(0.9f, 0.6f, 0.22f), 2.2f);
            if (!lanternGlow) lanternGlow = Lit("LanternGlow", new Color(1f, 0.8f, 0.45f), 0.3f, 0f, new Color(3.4f, 2.0f, 0.7f));
            if (!lily) lily = Lit("Lily", new Color(0.33f, 0.66f, 0.38f), 0.35f);
            if (!lilyFlower) lilyFlower = Lit("LilyFlower", new Color(1f, 0.66f, 0.80f), 0.4f, 0f, new Color(0.5f, 0.2f, 0.3f));
            if (!gem) gem = Lit("Gem", new Color(1f, 0.45f, 0.75f), 0.9f, 0.1f, new Color(1.5f, 0.35f, 0.9f));
            if (!crate) crate = Lit("Crate", new Color(0.80f, 0.58f, 0.34f), 0.2f);
            if (!leaves) leaves = Lit("Leaves", new Color(0.20f, 0.46f, 0.36f), 0.25f);
            if (!mushroom) mushroom = Lit("Mushroom", new Color(0.55f, 0.95f, 1f), 0.5f, 0f, new Color(0.5f, 1.8f, 2.2f));
            if (!highlight) highlight = Glow("Highlight", new Color(1.4f, 1.1f, 0.4f), 0f);
            if (!hero) hero = Lit("Hero", new Color(0.30f, 0.52f, 0.86f), 0.3f);
            if (!heroAccent) heroAccent = Lit("HeroAccent", new Color(0.96f, 0.42f, 0.34f), 0.3f);
            if (!skin) skin = Lit("Skin", new Color(1f, 0.84f, 0.70f), 0.3f);
            if (!eye) eye = Lit("Eye", new Color(0.10f, 0.09f, 0.14f), 0.8f);
            if (!pal) pal = Lit("Pal", new Color(0.55f, 1f, 0.72f), 0.85f, 0f, new Color(0.5f, 1.7f, 0.9f));
            if (!firefly) firefly = Glow("Firefly", new Color(2.4f, 2.0f, 0.7f), 1.5f);
        }

        /// <summary>A throw-away theme, used when the scene has none assigned.</summary>
        public static LevelTheme CreateFallback()
        {
            var theme = CreateInstance<LevelTheme>();
            theme.name = "FallbackTheme";
            theme.FillMissingMaterials();
            return theme;
        }

        static Material Lit(string name, Color color, float smoothness, float metallic = 0f, Color? emission = null)
        {
            Shader shader = Shader.Find("Universal Render Pipeline/Lit");
            if (!shader) shader = Shader.Find("Standard");
            var m = new Material(shader) { name = name };
            m.SetColor("_BaseColor", color);
            m.SetColor("_Color", color);
            m.SetFloat("_Smoothness", smoothness);
            m.SetFloat("_Glossiness", smoothness);
            m.SetFloat("_Metallic", metallic);
            if (emission.HasValue)
            {
                m.EnableKeyword("_EMISSION");
                m.SetColor("_EmissionColor", emission.Value);
                m.globalIlluminationFlags = MaterialGlobalIlluminationFlags.RealtimeEmissive;
            }
            return m;
        }

        static Material Glow(string name, Color hdrColor, float softness)
        {
            Shader shader = Shader.Find("Lumenvale/Glow");
            if (!shader) shader = Shader.Find("Universal Render Pipeline/Unlit");
            var m = new Material(shader) { name = name };
            m.SetColor("_Color", hdrColor);
            m.SetColor("_BaseColor", hdrColor);
            m.SetFloat("_Softness", softness);
            return m;
        }

        static Material Water()
        {
            Shader shader = Shader.Find("Lumenvale/Water");
            if (!shader) return Lit("Water", new Color(0.06f, 0.26f, 0.22f), 0.9f);
            var m = new Material(shader) { name = "Water" };
            // Murky green swamp water with soft golden-green glints.
            m.SetColor("_DeepColor", new Color(0.03f, 0.13f, 0.13f));
            m.SetColor("_ShallowColor", new Color(0.09f, 0.34f, 0.26f));
            m.SetColor("_SparkleColor", new Color(0.55f, 0.80f, 0.45f));
            m.SetColor("_HorizonColor", SceneLook.Sky);
            return m;
        }
    }
}
