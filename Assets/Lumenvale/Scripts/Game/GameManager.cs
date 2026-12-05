using UnityEngine;
using UnityEngine.EventSystems;

namespace Lumenvale
{
    /// <summary>
    /// The conductor. When you press Play it builds the level, hero, Pal, camera and
    /// controls, then watches the rules: mirrors turned, light traced, crystal woken,
    /// gate opened, gems collected, level finished.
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
        public int fireflyCount = 36;

        LevelTheme activeTheme;
        LevelGrid grid;
        LevelView level;
        BeamView beam;
        HeroController hero;
        Hud hud;
        IsoCameraRig cameraRig;
        Transform world;
        Mirror nearestMirror;

        int hearts, gems, coins, turns;
        bool taskGuide, taskTurn, taskWake, won;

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

        /// <summary>Builds the level from scratch. Also used for "Play again".</summary>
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
            PalFollower.Create(level, world, hero.transform);

            hud = Hud.Create(world, () => hud.ToggleBag());

            cameraRig.target = hero.transform;
            cameraRig.Snap();

            hearts = 3;
            gems = 0;
            turns = 0;
            coins = PlayerPrefs.GetInt(CoinsKey, 0);
            taskGuide = taskTurn = taskWake = won = false;
            nearestMirror = null;

            RefreshBeam();
            RefreshHud();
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

            bool crystalAwake = level.Crystal && level.Crystal.IsAwake;

            // The gate only lets the hero through once its bars are fully down.
            if (level.Gate && level.Gate.IsFullyOpen) grid.GateOpen = true;

            UpdateNearestMirror(crystalAwake);

            if (GameInput.ConsumeUse() && nearestMirror) TurnMirror(nearestMirror);

            CollectGems();

            int col, row;
            level.WorldToCell(hero.transform.position, out col, out row);
            if (grid.Kind(col, row) == CellKind.Exit) Win();
        }

        void UpdateNearestMirror(bool locked)
        {
            Mirror best = null;
            if (!locked)
            {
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
            }

            if (best == nearestMirror) return;
            if (nearestMirror) nearestMirror.SetHighlight(false);
            nearestMirror = best;
            if (nearestMirror) nearestMirror.SetHighlight(true);
            hud.SetUseAvailable(nearestMirror);
        }

        void TurnMirror(Mirror mirror)
        {
            int state = grid.TurnMirror(mirror.col, mirror.row);
            mirror.TurnTo(state);
            turns++;
            taskTurn = true;
            RefreshBeam();
            RefreshHud();
        }

        void RefreshBeam()
        {
            BeamResult result = BeamSolver.Trace(grid);
            beam.Show(result);

            if (result.mirrorsHit.Count >= Mathf.Min(2, level.Mirrors.Count)) taskGuide = true;

            if (result.crystalLit && level.Crystal && !level.Crystal.IsAwake)
            {
                level.Crystal.Wake();
                if (level.Gate) level.Gate.Open();
                taskGuide = true;
                taskWake = true;
                hud.ShowBanner("The crystal is awake!  The gate is opening...", 4f);
            }
        }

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
                gems++;
                RefreshHud();
            }
        }

        void Win()
        {
            won = true;
            hero.canMove = false;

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
            hud.SetTasks(taskGuide, taskTurn, taskWake);
            hud.SetCounts(hearts, gems, level.Gems.Count, coins, turns, grid.ParTurns);
        }
    }
}
