using UnityEngine;
using UnityEngine.EventSystems;

namespace Lumenvale
{
    /// <summary>
    /// The conductor. When you press Play it builds the level, hero, Pal, camera and
    /// controls, then watches the rules: mirrors turned, crates pushed, light traced,
    /// crystals lit, gate opened, gems collected, level finished.
    ///
    /// GOAL OF EVERY LEVEL: all crystals lit at the same time.
    /// </summary>
    public sealed class GameManager : MonoBehaviour
    {
        const string CoinsKey = "lumenvale.coins";

        [Tooltip("The art slots. Empty = simple placeholder shapes.")]
        public LevelTheme theme;
        public Camera viewCamera;
        public Light sun;
        public int levelIndex;
        [Tooltip("How close the hero must be to a mirror to turn it.")]
        public float useRange = 2.4f;
        public int fireflyCount = 48;

        LevelTheme activeTheme;
        LevelGrid grid;
        LevelView level;
        BeamView beam;
        HeroController hero;
        Hud hud;
        IsoCameraRig cameraRig;
        Transform world;
        Mirror nearestMirror;

        int hearts, gems, coins, turns, crystalsLit;
        bool taskGuide, taskGate, won;
        float winAt = -1f;

        void Awake()
        {
            Application.targetFrameRate = 60;

            // Work on a copy so pressing Play never changes the saved theme asset.
            activeTheme = theme ? Instantiate(theme) : ScriptableObject.CreateInstance<LevelTheme>();
            activeTheme.FillMissingMaterials();

            SetUpScene();
            StartLevel();
        }

        void SetUpScene()
        {
            if (!viewCamera) viewCamera = Camera.main;
            if (!viewCamera)
            {
                var go = new GameObject("Main Camera") { tag = "MainCamera" };
                viewCamera = go.AddComponent<Camera>();
                go.AddComponent<AudioListener>();
            }
            SceneLook.SetUpCamera(viewCamera);
            cameraRig = viewCamera.GetComponent<IsoCameraRig>();
            if (!cameraRig) cameraRig = viewCamera.gameObject.AddComponent<IsoCameraRig>();

            if (!sun) sun = RenderSettings.sun;
            if (!sun) sun = new GameObject("Sun").AddComponent<Light>();
            SceneLook.SetUpSun(sun);
            SceneLook.ApplyEnvironment();
            SceneLook.CreatePostEffects(transform);

            // The thing that lets fingers press buttons.
            if (!EventSystem.current)
            {
                var es = new GameObject("EventSystem", typeof(EventSystem));
#if ENABLE_INPUT_SYSTEM
                es.AddComponent<UnityEngine.InputSystem.UI.InputSystemUIInputModule>();
#else
                es.AddComponent<StandaloneInputModule>();
#endif
            }
        }

        /// <summary>Builds the level from scratch. Also used for "Restart" and "Play again".</summary>
        public void StartLevel()
        {
            if (world) Destroy(world.gameObject);
            GameInput.Reset();

            grid = new LevelGrid(LevelLibrary.Get(levelIndex));
            world = new GameObject("World").transform;

            level = Shapes.Group("Level", world, Vector3.zero).gameObject.AddComponent<LevelView>();
            level.Build(grid, activeTheme);

            beam = Shapes.Group("Light Beam", world, Vector3.zero).gameObject.AddComponent<BeamView>();
            beam.Init(level);

            Shapes.Group("Fireflies", world, Vector3.zero).gameObject.AddComponent<Fireflies>().Init(level, fireflyCount);

            hero = HeroController.Create(level, world);
            hero.viewCamera = viewCamera.transform;
            hero.CratePushed = RefreshBeam;
            PalFollower.Create(level, world, hero.transform);

            hud = Hud.Create(world, () => hud.ToggleBag(), StartLevel);
            hud.Surface.onTap = OnWorldTap;
            hud.Surface.onOrbit = cameraRig.Orbit;
            hud.Surface.onZoom = cameraRig.Zoom;

            cameraRig.target = hero.transform;
            cameraRig.Snap();

            hearts = 3;
            gems = 0;
            turns = 0;
            crystalsLit = 0;
            coins = PlayerPrefs.GetInt(CoinsKey, 0);
            taskGuide = taskGate = won = false;
            winAt = -1f;
            nearestMirror = null;

            RefreshBeam();
            hud.ShowBanner(grid.Name, 3f);
        }

        void Update()
        {
            if (GameInput.RestartPressed())
            {
                StartLevel();
                return;
            }
            if (won) return;

            // A short pause after the last crystal lights up, so the player sees it happen.
            if (winAt > 0f)
            {
                if (Time.time >= winAt) Win();
                return;
            }

            // The gate only lets the hero (and the light) through once its bars are fully down.
            if (level.Gate && level.Gate.IsFullyOpen && !grid.GateOpen)
            {
                grid.GateOpen = true;
                RefreshBeam();
            }

            UpdateNearestMirror();
            if (GameInput.ConsumeUse() && nearestMirror) TurnMirror(nearestMirror);
            CollectGems();
        }

        // ------------------------------------------------------------------ mirrors

        void UpdateNearestMirror()
        {
            Mirror best = null;
            float bestDistance = useRange;
            Vector3 heroPosition = hero.transform.position;
            foreach (Mirror mirror in level.Mirrors)
            {
                float distance = Vector3.Distance(heroPosition, mirror.transform.position);
                if (distance < bestDistance)
                {
                    bestDistance = distance;
                    best = mirror;
                }
            }

            if (best == nearestMirror) return;
            if (nearestMirror) nearestMirror.SetHighlight(false);
            nearestMirror = best;
            if (nearestMirror) nearestMirror.SetHighlight(true);
            hud.SetUseAvailable(nearestMirror);
        }

        /// <summary>The player tapped the game world: was it on a mirror?</summary>
        void OnWorldTap(Vector2 screenPosition)
        {
            if (won || winAt > 0f) return;

            Mirror tapped = null;
            float best = Screen.height * 0.11f; // how close to the mirror the finger must land
            foreach (Mirror mirror in level.Mirrors)
            {
                Vector3 onScreen = viewCamera.WorldToScreenPoint(mirror.transform.position + Vector3.up * 1.1f);
                if (onScreen.z <= 0f) continue;
                float distance = Vector2.Distance(screenPosition, new Vector2(onScreen.x, onScreen.y));
                if (distance < best)
                {
                    best = distance;
                    tapped = mirror;
                }
            }
            if (!tapped) return;

            if (Vector3.Distance(hero.transform.position, tapped.transform.position) <= useRange) TurnMirror(tapped);
            else hud.ShowBanner("Walk closer to the mirror", 2f);
        }

        void TurnMirror(Mirror mirror)
        {
            int state = grid.TurnMirror(mirror.col, mirror.row);
            mirror.TurnTo(state);
            turns++;
            RefreshBeam();
        }

        // ------------------------------------------------------------------ light

        /// <summary>Works out where the light goes now, and what that changes.</summary>
        void RefreshBeam()
        {
            BeamResult result = BeamSolver.Trace(grid);
            beam.Show(result);

            foreach (Crystal crystal in level.Crystals)
                crystal.SetLit(result.crystalsLit.Contains(grid.CellIndex(crystal.col, crystal.row)));

            int before = crystalsLit;
            crystalsLit = result.crystalsLit.Count;
            if (result.mirrorsHit.Count > 0 && turns > 0) taskGuide = true;

            if (level.Gate && !level.Gate.IsOpen && crystalsLit >= grid.GateOpensAtCrystals)
            {
                level.Gate.Open();
                taskGate = true;
                hud.ShowBanner("The ancient gate is opening...", 3.5f);
            }
            else if (crystalsLit > before && crystalsLit < grid.CrystalCount)
            {
                hud.ShowBanner("A crystal lights up!  " + crystalsLit + " of " + grid.CrystalCount, 2.5f);
            }

            if (grid.CrystalCount > 0 && crystalsLit == grid.CrystalCount && winAt < 0f)
            {
                winAt = Time.time + 1.6f;
                hero.canMove = false;
                hud.ShowBanner("All the crystals are shining!", 2f);
            }

            RefreshHud();
        }

        // ------------------------------------------------------------------ gems, winning, HUD

        void CollectGems()
        {
            Vector3 heroPosition = hero.transform.position;
            foreach (Gem gem in level.Gems)
            {
                if (!gem || gem.Collected) continue;
                Vector3 to = gem.transform.position - heroPosition;
                to.y = 0f;
                if (to.sqrMagnitude > 0.8f * 0.8f) continue;

                gem.Collect();
                grid.TakeGem(gem.col, gem.row);
                gems++;
                RefreshHud();
            }
        }

        void Win()
        {
            won = true;

            int stars = turns <= grid.ParTurns ? 3 : turns <= grid.ParTurns + 4 ? 2 : 1;
            int earned = stars * 10 + gems * 5;
            coins += earned;
            PlayerPrefs.SetInt(CoinsKey, coins);
            PlayerPrefs.Save();

            RefreshHud();
            hud.ShowWin(stars, turns, gems, level.Gems.Count, earned, StartLevel);
        }

        void RefreshHud()
        {
            bool all = crystalsLit == grid.CrystalCount;
            hud.SetTasks(
                new[] { "Guide the light", "Open the gate", "Light all crystals " + crystalsLit + "/" + grid.CrystalCount },
                new[] { taskGuide, taskGate || !level.Gate, all });
            hud.SetCounts(hearts, gems, level.Gems.Count, coins, turns, grid.ParTurns);
        }
    }
}
