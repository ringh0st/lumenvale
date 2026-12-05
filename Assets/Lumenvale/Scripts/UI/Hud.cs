using System;
using UnityEngine;
using UnityEngine.UI;

namespace Lumenvale
{
    /// <summary>
    /// Everything drawn on top of the game: joystick (bottom-left), hand / boot / bag
    /// buttons (bottom-right), the task list (top-left) and hearts, gems, coins (top-right).
    /// It is all built by code, laid out for a 1920 x 1080 screen and scaled to fit.
    /// </summary>
    public sealed class Hud : MonoBehaviour
    {
        static readonly Color Panel = new Color(0.07f, 0.09f, 0.17f, 0.62f);
        static readonly Color Cream = new Color(1f, 0.96f, 0.86f, 1f);
        static readonly Color Dim = new Color(1f, 0.96f, 0.86f, 0.55f);
        static readonly Color Gold = new Color(1f, 0.80f, 0.30f, 1f);
        static readonly Color Pink = new Color(1f, 0.45f, 0.75f, 1f);
        static readonly Color Red = new Color(1f, 0.36f, 0.42f, 1f);
        static readonly Color ButtonFill = new Color(1f, 1f, 1f, 0.20f);

        Font font;
        RectTransform root;

        readonly Image[] taskMarks = new Image[3];
        readonly Text[] taskLabels = new Text[3];
        readonly Image[] hearts = new Image[3];
        Text gemText, coinText, turnText, bannerText, bagText;

        /// <summary>Catches taps and drags on the game world (behind all the buttons).</summary>
        public TouchSurface Surface { get; private set; }
        Image useButtonFill;
        GameObject bagPanel;
        float bannerUntil;

        public static Hud Create(Transform parent, Action onBag, Action onRestart)
        {
            var go = new GameObject("HUD", typeof(RectTransform));
            go.transform.SetParent(parent, false);

            var canvas = go.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 10;

            var scaler = go.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920f, 1080f);
            scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.MatchWidthOrHeight;
            scaler.matchWidthOrHeight = 0.5f;

            go.AddComponent<GraphicRaycaster>();

            var hud = go.AddComponent<Hud>();
            hud.Build(onBag, onRestart);
            return hud;
        }

        // ------------------------------------------------------------------ updates from the game

        /// <summary>Up to three goals, each with a tick when done.</summary>
        public void SetTasks(string[] labels, bool[] done)
        {
            for (int i = 0; i < taskLabels.Length; i++)
            {
                bool used = i < labels.Length;
                taskLabels[i].text = used ? labels[i] : "";
                taskLabels[i].color = used && done[i] ? Dim : Cream;
                taskMarks[i].enabled = used && done[i];
            }
        }

        public void SetCounts(int heartCount, int gems, int gemsInLevel, int coins, int turns, int par)
        {
            for (int i = 0; i < hearts.Length; i++)
                hearts[i].color = i < heartCount ? Red : new Color(1f, 1f, 1f, 0.18f);
            gemText.text = gems + "/" + gemsInLevel;
            coinText.text = coins.ToString();
            turnText.text = "Mirror turns: " + turns + "   (3 stars: " + par + " or fewer)";
            bagText.text = "Gems from this level:  " + gems + "\nCoins:  " + coins + "\n\nMore things will live here later.";
        }

        /// <summary>Lights up the hand button when there is a mirror close enough to turn.</summary>
        public void SetUseAvailable(bool available)
        {
            useButtonFill.color = available ? new Color(1f, 0.80f, 0.30f, 0.85f) : ButtonFill;
        }

        public void ShowBanner(string message, float seconds)
        {
            bannerText.text = message;
            bannerText.gameObject.SetActive(true);
            bannerUntil = Time.time + seconds;
        }

        public void ToggleBag()
        {
            bagPanel.SetActive(!bagPanel.activeSelf);
        }

        public void ShowWin(int stars, int turns, int gems, int gemsInLevel, int coinsEarned, Action onPlayAgain)
        {
            bagPanel.SetActive(false);
            bannerText.gameObject.SetActive(false);

            RectTransform panel = Box("Win Panel", root, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(820f, 600f), Panel);
            panel.GetComponent<Image>().color = new Color(0.07f, 0.09f, 0.17f, 0.9f);

            Label("Title", panel, new Vector2(0.5f, 1f), new Vector2(0f, -80f), new Vector2(760f, 90f),
                "Level complete!", 64, TextAnchor.MiddleCenter, Cream);

            for (int i = 0; i < 3; i++)
            {
                Icon("Star " + i, panel, new Vector2(0.5f, 1f), new Vector2((i - 1) * 170f, -215f + (i == 1 ? 15f : 0f)),
                    new Vector2(150f, 150f), UiSprites.Star, i < stars ? Gold : new Color(1f, 1f, 1f, 0.15f));
            }

            Label("Summary", panel, new Vector2(0.5f, 1f), new Vector2(0f, -375f), new Vector2(760f, 120f),
                "Mirror turns: " + turns + "     Gems: " + gems + "/" + gemsInLevel + "\nCoins earned: +" + coinsEarned,
                38, TextAnchor.MiddleCenter, Cream);

            RectTransform button = Box("Play Again", panel, new Vector2(0.5f, 0f), new Vector2(0f, 85f), new Vector2(380f, 100f), Gold);
            Label("Text", button, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(380f, 100f),
                "Play again", 42, TextAnchor.MiddleCenter, new Color(0.2f, 0.13f, 0.05f), false);
            button.gameObject.AddComponent<HoldButton>().onPress = onPlayAgain;
        }

        void Update()
        {
            if (bannerText.gameObject.activeSelf && Time.time > bannerUntil)
                bannerText.gameObject.SetActive(false);
        }

        // ------------------------------------------------------------------ building

        void Build(Action onBag, Action onRestart)
        {
            font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");

            // First (= at the back): the invisible sheet that catches touches on the world.
            Image sheet = Icon("Touch Surface", transform, Vector2.zero, Vector2.zero, Vector2.zero, null, new Color(0f, 0f, 0f, 0f));
            sheet.rectTransform.anchorMin = Vector2.zero;
            sheet.rectTransform.anchorMax = Vector2.one;
            sheet.rectTransform.offsetMin = Vector2.zero;
            sheet.rectTransform.offsetMax = Vector2.zero;
            sheet.raycastTarget = true;
            Surface = sheet.gameObject.AddComponent<TouchSurface>();

            // Everything sits inside the "safe" part of the screen (away from the notch).
            root = Rect("Safe Area", transform, Vector2.zero, Vector2.zero, Vector2.zero);
            root.anchorMin = Vector2.zero;
            root.anchorMax = Vector2.one;
            root.offsetMin = Vector2.zero;
            root.offsetMax = Vector2.zero;
            root.gameObject.AddComponent<SafeArea>();

            BuildTasks();
            BuildCounters();
            BuildJoystick();
            BuildButtons(onBag);
            BuildBag();

            RectTransform restart = Box("Restart Button", root, new Vector2(0.5f, 1f), new Vector2(0f, -72f), new Vector2(210f, 72f), Panel);
            Label("Text", restart, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(210f, 72f), "Restart", 32, TextAnchor.MiddleCenter, Cream);
            restart.gameObject.AddComponent<HoldButton>().onPress = onRestart;

            bannerText = Label("Banner", root, new Vector2(0.5f, 1f), new Vector2(0f, -230f), new Vector2(1200f, 90f),
                "", 54, TextAnchor.MiddleCenter, Cream);
            bannerText.gameObject.SetActive(false);

            if (!Application.isMobilePlatform)
            {
                Label("Keyboard Help", root, new Vector2(0.5f, 0f), new Vector2(0f, 36f), new Vector2(1500f, 40f),
                    "Keyboard:  WASD / arrows = walk   Shift = run   E = turn mirror   R = restart      Mouse:  click a mirror, drag = look around, wheel = zoom",
                    24, TextAnchor.MiddleCenter, Dim);
            }
        }

        void BuildTasks()
        {
            RectTransform panel = Box("Tasks", root, new Vector2(0f, 1f), new Vector2(36f, -36f), new Vector2(500f, 232f), Panel);
            panel.pivot = new Vector2(0f, 1f);
            panel.anchoredPosition = new Vector2(36f, -36f);

            for (int i = 0; i < 3; i++)
            {
                float y = -50f - i * 66f;
                Icon("Circle " + i, panel, new Vector2(0f, 1f), new Vector2(52f, y), new Vector2(44f, 44f), UiSprites.Ring, Cream);
                taskMarks[i] = Icon("Check " + i, panel, new Vector2(0f, 1f), new Vector2(54f, y + 3f), new Vector2(40f, 40f), UiSprites.Check, Gold);
                taskLabels[i] = Label("Task " + i, panel, new Vector2(0f, 1f), new Vector2(280f, y), new Vector2(380f, 60f),
                    "", 34, TextAnchor.MiddleLeft, Cream);
            }
        }

        void BuildCounters()
        {
            RectTransform panel = Box("Counters", root, new Vector2(1f, 1f), Vector2.zero, new Vector2(600f, 84f), Panel);
            panel.pivot = new Vector2(1f, 1f);
            panel.anchoredPosition = new Vector2(-36f, -36f);

            for (int i = 0; i < 3; i++)
                hearts[i] = Icon("Heart " + i, panel, new Vector2(0f, 0.5f), new Vector2(52f + i * 56f, 0f), new Vector2(50f, 50f), UiSprites.Heart, Red);

            Icon("Gem", panel, new Vector2(0f, 0.5f), new Vector2(258f, 0f), new Vector2(40f, 50f), UiSprites.Diamond, Pink);
            gemText = Label("Gem Count", panel, new Vector2(0f, 0.5f), new Vector2(340f, 0f), new Vector2(110f, 60f),
                "0/0", 38, TextAnchor.MiddleLeft, Cream);

            Icon("Coin", panel, new Vector2(0f, 0.5f), new Vector2(446f, 0f), new Vector2(48f, 48f), UiSprites.Circle, Gold);
            coinText = Label("Coin Count", panel, new Vector2(0f, 0.5f), new Vector2(536f, 0f), new Vector2(110f, 60f),
                "0", 38, TextAnchor.MiddleLeft, Cream);

            turnText = Label("Turns", root, new Vector2(1f, 1f), Vector2.zero, new Vector2(600f, 40f),
                "", 26, TextAnchor.MiddleRight, Dim);
            turnText.rectTransform.pivot = new Vector2(1f, 1f);
            turnText.rectTransform.anchoredPosition = new Vector2(-44f, -128f);
        }

        void BuildJoystick()
        {
            Image area = Icon("Joystick", root, new Vector2(0f, 0f), new Vector2(240f, 240f), new Vector2(320f, 320f),
                UiSprites.Circle, new Color(1f, 1f, 1f, 0.13f));
            area.raycastTarget = true;
            Icon("Rim", area.transform, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(320f, 320f), UiSprites.Ring, new Color(1f, 1f, 1f, 0.25f));
            Image knob = Icon("Knob", area.transform, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(140f, 140f),
                UiSprites.Circle, new Color(1f, 1f, 1f, 0.6f));

            area.gameObject.AddComponent<VirtualJoystick>().knob = knob.rectTransform;
        }

        void BuildButtons(Action onBag)
        {
            // Hand = use / turn a mirror.
            HoldButton use = RoundButton("Use Button", new Vector2(-200f, 200f), 220f, UiSprites.Hand, out useButtonFill);
            use.onPress = GameInput.QueueUse;

            // Boot = hold to run.
            Image unused;
            HoldButton run = RoundButton("Run Button", new Vector2(-430f, 140f), 160f, UiSprites.Boot, out unused);
            run.onHeld = held => GameInput.RunHeld = held;

            // Bag.
            HoldButton bag = RoundButton("Bag Button", new Vector2(-140f, 430f), 160f, UiSprites.Bag, out unused);
            bag.onPress = onBag;
        }

        HoldButton RoundButton(string name, Vector2 position, float size, Sprite icon, out Image fill)
        {
            fill = Icon(name, root, new Vector2(1f, 0f), position, new Vector2(size, size), UiSprites.Circle, ButtonFill);
            fill.raycastTarget = true;
            Icon("Rim", fill.transform, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(size, size), UiSprites.Ring, new Color(1f, 1f, 1f, 0.35f));
            Icon("Icon", fill.transform, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(size * 0.58f, size * 0.58f), icon, Cream);
            return fill.gameObject.AddComponent<HoldButton>();
        }

        void BuildBag()
        {
            RectTransform panel = Box("Bag Panel", root, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(700f, 400f), Panel);
            panel.GetComponent<Image>().color = new Color(0.07f, 0.09f, 0.17f, 0.9f);
            Label("Title", panel, new Vector2(0.5f, 1f), new Vector2(0f, -70f), new Vector2(640f, 80f), "Your bag", 52, TextAnchor.MiddleCenter, Cream);
            bagText = Label("Contents", panel, new Vector2(0.5f, 0.5f), new Vector2(0f, -40f), new Vector2(620f, 240f), "", 34, TextAnchor.MiddleCenter, Cream);
            bagPanel = panel.gameObject;
            bagPanel.SetActive(false);
        }

        // ------------------------------------------------------------------ small helpers

        /// <summary>A UI element pinned to one point of its parent (anchor) and moved by "position".</summary>
        static RectTransform Rect(string name, Transform parent, Vector2 anchor, Vector2 position, Vector2 size)
        {
            var go = new GameObject(name, typeof(RectTransform));
            var rect = (RectTransform)go.transform;
            rect.SetParent(parent, false);
            rect.anchorMin = anchor;
            rect.anchorMax = anchor;
            rect.pivot = new Vector2(0.5f, 0.5f);
            rect.sizeDelta = size;
            rect.anchoredPosition = position;
            return rect;
        }

        static Image Icon(string name, Transform parent, Vector2 anchor, Vector2 position, Vector2 size, Sprite sprite, Color color)
        {
            var image = Rect(name, parent, anchor, position, size).gameObject.AddComponent<Image>();
            image.sprite = sprite;
            image.color = color;
            image.raycastTarget = false;
            return image;
        }

        static RectTransform Box(string name, Transform parent, Vector2 anchor, Vector2 position, Vector2 size, Color color)
        {
            Image image = Icon(name, parent, anchor, position, size, UiSprites.Rounded, color);
            image.type = Image.Type.Sliced;
            image.pixelsPerUnitMultiplier = 0.6f;
            image.raycastTarget = true;
            return image.rectTransform;
        }

        Text Label(string name, Transform parent, Vector2 anchor, Vector2 position, Vector2 size, string value,
            int fontSize, TextAnchor alignment, Color color, bool shadow = true)
        {
            var text = Rect(name, parent, anchor, position, size).gameObject.AddComponent<Text>();
            text.font = font;
            text.text = value;
            text.fontSize = fontSize;
            text.alignment = alignment;
            text.color = color;
            text.raycastTarget = false;
            text.horizontalOverflow = HorizontalWrapMode.Overflow;
            text.verticalOverflow = VerticalWrapMode.Overflow;
            if (shadow)
            {
                var drop = text.gameObject.AddComponent<Shadow>();
                drop.effectColor = new Color(0f, 0f, 0f, 0.5f);
                drop.effectDistance = new Vector2(2f, -2f);
            }
            return text;
        }
    }
}
