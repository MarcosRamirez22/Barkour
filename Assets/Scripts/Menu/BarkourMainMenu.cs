using System.Collections;
using System.Globalization;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

public sealed class BarkourMainMenu : MonoBehaviour, ICancelHandler
{
    public CanvasGroup mainPanel;
    public GameObject settingsPanel;
    public CanvasGroup fade;
    public UnityEngine.UI.Button playButton, settingsButton, quitButton, backButton;
    public UnityEngine.UI.Slider masterSlider, musicSlider, sfxSlider;
    public TMP_Text masterValue, musicValue, sfxValue, status;
    public Transform kali;
    public Animator kaliAnimator;
    public Camera menuCamera;
    public MenuParallax[] layers;
    public string gameScene = "Game";
    [SerializeField] private AudioSource barkSource;
    [SerializeField] private MenuAudioSettings menuMusic;
    [SerializeField] private AudioClip barkSound;
    private bool starting;
    private float kaliY;
    private UnityEngine.UI.Button customizeButton;
    private GameObject customizePanel;
    private TMP_InputField seedInput;
    private TMP_Text seedError;


    [SerializeField] private Sprite[] tutorialSprites = System.Array.Empty<Sprite>();

    [SerializeField] private Button howToPlayButton;
    private Button tutorialBack, tutorialClose, tutorialNext;
    private GameObject howToPlayPanel;
    private RectTransform tutorialCard;
    private Image tutorialArt;
    private TMP_Text tutorialTitle, tutorialTip, tutorialKeyboard, tutorialController, tutorialPage;
    private int tutorialIndex;

    private const string MoveKeys = "A / D or Left / Right";
    private const string MovePad = "Left stick or D-pad left / right";
    private const string JumpKeys = "Space, W, or Up";
    private const string JumpPad = "A / Cross, or stick / D-pad up";
    private const string CrouchKeys = "S, Down, or Left Shift";
    private const string CrouchPad = "B / Circle, or stick / D-pad down";

    private static readonly (string Title, string Tip, string Keyboard, string Controller)[] TutorialSlides =
    {
        ("Move", "Hold a direction to build speed. Release to slow down.", MoveKeys, MovePad),
        ("Jump", "Tap for a short hop or hold for a higher jump.", JumpKeys, JumpPad),
        ("Crouch & Crawl", "Hold crouch at low speed, then move to crawl through low gaps.", CrouchKeys, CrouchPad),
        ("Slide", "Build up speed on the ground, then press crouch to slide under obstacles.", CrouchKeys, CrouchPad),
        ("Wall Slide & Wall Jump", "While falling, hold toward a wall to slide. Press jump to push off.", JumpKeys, JumpPad),
        ("Keep Up With the Camera", "The camera speeds up as you go. Catch up before the recovery timer runs out.", MoveKeys, MovePad)
    };

    private void Start()
    {
        Time.timeScale = 1f;
        kaliY = kali.position.y;
        fade.alpha = 0;
        fade.blocksRaycasts = false;
        settingsPanel.SetActive(false);
        playButton.onClick.AddListener(Play);
        settingsButton.onClick.AddListener(OpenSettings);
        backButton.onClick.AddListener(CloseSettings);
        quitButton.onClick.AddListener(Quit);
        Bind(masterSlider, masterValue, "Master", MenuAudioSettings.Master);
        Bind(musicSlider, musicValue, "Music", MenuAudioSettings.Music);
        Bind(sfxSlider, sfxValue, "Sfx", MenuAudioSettings.Sfx);
        if (Application.platform == RuntimePlatform.WebGLPlayer)
        {
            quitButton.gameObject.SetActive(false);
        }
        BuildHowToPlay();
        BuildCustomizeRun();
        EventSystem.current.SetSelectedGameObject(playButton.gameObject);
    }
    private static void Link(UnityEngine.UI.Selectable item, UnityEngine.UI.Selectable up, UnityEngine.UI.Selectable down)
    {
        var n = item.navigation; n.mode = UnityEngine.UI.Navigation.Mode.Explicit;
        n.selectOnUp = up; n.selectOnDown = down; item.navigation = n;
    }
    internal static void Bind(UnityEngine.UI.Slider slider, TMP_Text label, string channel, float value)
    {
        slider.SetValueWithoutNotify(value);
        label.text = Mathf.RoundToInt(value * 100) + "%";
        slider.onValueChanged.AddListener(v => {
            MenuAudioSettings.Set(channel, v); label.text = Mathf.RoundToInt(v * 100) + "%";
        });
    }
    private void Update()
    {
        if (starting) return;
        // Viewport anchoring preserves bottom-left placement when the aspect ratio changes.
        Vector3 p = menuCamera.ViewportToWorldPoint(new Vector3(.18f, 0, 10));
        kali.position = new Vector3(p.x, kaliY, 0);
        if (howToPlayPanel.activeSelf) FitTutorialCard();
        if (EventSystem.current.currentSelectedGameObject == null)
            EventSystem.current.SetSelectedGameObject(howToPlayPanel.activeSelf ? tutorialNext.gameObject :
                customizePanel.activeSelf ? seedInput.gameObject :
                settingsPanel.activeSelf ? masterSlider.gameObject : playButton.gameObject);
        if ((Keyboard.current != null && Keyboard.current.escapeKey.wasPressedThisFrame) ||
            (Gamepad.current != null && Gamepad.current.buttonEast.wasPressedThisFrame))
        {
            if (howToPlayPanel.activeSelf) CloseHowToPlay();
            else if (customizePanel.activeSelf) CloseCustomizeRun();
            else if (settingsPanel.activeSelf) CloseSettings();
        }
    }
    public void OnCancel(BaseEventData e)
    {
        if (starting) return;
        if (howToPlayPanel.activeSelf) CloseHowToPlay();
        else if (customizePanel.activeSelf) CloseCustomizeRun();
        else if (settingsPanel.activeSelf) CloseSettings();
    }


    private void BuildHowToPlay()
    {
        var buttons = quitButton.transform.parent;
        if (howToPlayButton == null)
        {
            howToPlayButton = CopyButton(quitButton, buttons, "HowToPlayButton", "How to Play");
            howToPlayButton.transform.SetSiblingIndex(quitButton.transform.GetSiblingIndex());
        }
        howToPlayButton.gameObject.SetActive(true);
        howToPlayButton.onClick.AddListener(OpenHowToPlay);

        bool showQuit = quitButton.gameObject.activeSelf;
        if (showQuit)
        {
            buttons.GetComponent<VerticalLayoutGroup>().spacing = 14;
            foreach (Button button in new[] { playButton, settingsButton, howToPlayButton, quitButton })
                button.GetComponent<LayoutElement>().preferredHeight = 60;
        }
        Link(playButton, showQuit ? quitButton : howToPlayButton, settingsButton);
        Link(settingsButton, playButton, howToPlayButton);
        Link(howToPlayButton, settingsButton, showQuit ? quitButton : playButton);
        Link(quitButton, howToPlayButton, playButton);

        howToPlayPanel = new GameObject("HowToPlayPanel", typeof(RectTransform), typeof(Image));
        var panel = (RectTransform)howToPlayPanel.transform;
        panel.SetParent(mainPanel.transform.parent, false);
        panel.SetSiblingIndex(fade.transform.GetSiblingIndex());
        panel.anchorMin = Vector2.zero;
        panel.anchorMax = Vector2.one;
        panel.sizeDelta = Vector2.zero;
        panel.anchoredPosition = Vector2.zero;
        howToPlayPanel.GetComponent<Image>().color = new Color(.10f, .14f, .12f, .70f);

        tutorialCard = TutorialImage(panel, "TutorialCard", Vector2.zero, new Vector2(880, 620),
            new Color(.19f, .25f, .22f)).rectTransform;
        TMP_Text template = playButton.GetComponentInChildren<TMP_Text>();
        MakeLabel(template, tutorialCard, "HOW TO PLAY", new Vector2(0, 267), new Vector2(800, 40), 28);
        tutorialTitle = MakeLabel(template, tutorialCard, "", new Vector2(0, 209), new Vector2(800, 60), 46);
        TutorialImage(tutorialCard, "IllustrationBacking", new Vector2(0, 83), new Vector2(788, 174),
            new Color(.26f, .34f, .28f));
        tutorialArt = TutorialImage(tutorialCard, "KaliStill", new Vector2(0, 83), new Vector2(280, 156), Color.white);
        tutorialArt.preserveAspect = true;
        tutorialTip = MakeLabel(template, tutorialCard, "", new Vector2(0, -43), new Vector2(780, 68), 28);

        MakeLabel(template, tutorialCard, "KEYBOARD", new Vector2(-202, -109), new Vector2(378, 30), 22);
        MakeLabel(template, tutorialCard, "CONTROLLER", new Vector2(202, -109), new Vector2(378, 30), 22);
        tutorialKeyboard = MakeLabel(template, tutorialCard, "", new Vector2(-202, -156), new Vector2(378, 60), 25);
        tutorialController = MakeLabel(template, tutorialCard, "", new Vector2(202, -156), new Vector2(378, 60), 25);
        tutorialPage = MakeLabel(template, tutorialCard, "", new Vector2(0, -203), new Vector2(200, 32), 22);

        tutorialBack = TutorialButton("Back", -264);
        tutorialClose = TutorialButton("Close", 0);
        tutorialNext = TutorialButton("Next", 264);
        tutorialBack.onClick.AddListener(() => ShowTutorialSlide(tutorialIndex - 1, tutorialBack));
        tutorialClose.onClick.AddListener(CloseHowToPlay);
        tutorialNext.onClick.AddListener(() =>
        {
            if (tutorialIndex == TutorialSlides.Length - 1)
                CloseHowToPlay();
            else
                ShowTutorialSlide(tutorialIndex + 1, tutorialNext);
        });
        howToPlayPanel.SetActive(false);
    }

    private static Image TutorialImage(RectTransform parent, string name, Vector2 position, Vector2 size, Color color)
    {
        var image = new GameObject(name, typeof(RectTransform), typeof(Image)).GetComponent<Image>();
        image.rectTransform.SetParent(parent, false);
        image.rectTransform.anchorMin = image.rectTransform.anchorMax = new Vector2(.5f, .5f);
        image.rectTransform.anchoredPosition = position;
        image.rectTransform.sizeDelta = size;
        image.color = color;
        image.raycastTarget = false;
        return image;
    }

    private Button TutorialButton(string label, float x)
    {
        var button = CopyButton(backButton, tutorialCard, label + "Button", label);
        var rect = (RectTransform)button.transform;
        rect.anchorMin = rect.anchorMax = new Vector2(.5f, .5f);
        rect.anchoredPosition = new Vector2(x, -258);
        rect.sizeDelta = new Vector2(210, 62);
        return button;
    }

    private void OpenHowToPlay()
    {
        if (starting) return;
        mainPanel.gameObject.SetActive(false);
        howToPlayPanel.SetActive(true);
        FitTutorialCard();
        ShowTutorialSlide(0, tutorialNext);
    }

    private void FitTutorialCard()
    {
        Vector2 available = ((RectTransform)howToPlayPanel.transform).rect.size * .90f;
        float scale = Mathf.Min(1f, Mathf.Min(available.x / tutorialCard.rect.width,
            available.y / tutorialCard.rect.height));
        tutorialCard.localScale = new Vector3(scale, scale, 1f);
    }

    private void ShowTutorialSlide(int index, Button focus)
    {
        tutorialIndex = Mathf.Clamp(index, 0, TutorialSlides.Length - 1);
        var slide = TutorialSlides[tutorialIndex];
        tutorialTitle.text = slide.Title;
        tutorialTip.text = slide.Tip;
        tutorialKeyboard.text = slide.Keyboard;
        tutorialController.text = slide.Controller;
        tutorialPage.text = $"{tutorialIndex + 1} / {TutorialSlides.Length}";
        tutorialArt.sprite = tutorialIndex < tutorialSprites.Length ? tutorialSprites[tutorialIndex] : null;
        tutorialArt.enabled = tutorialArt.sprite != null;
        tutorialBack.interactable = tutorialIndex > 0;
        tutorialNext.GetComponentInChildren<TMP_Text>().text =
            tutorialIndex == TutorialSlides.Length - 1 ? "Done" : "Next";
        LinkTutorialButton(tutorialBack, null, tutorialClose);
        LinkTutorialButton(tutorialClose, tutorialBack.interactable ? tutorialBack : null, tutorialNext);
        LinkTutorialButton(tutorialNext, tutorialClose, null);
        EventSystem.current.SetSelectedGameObject((focus.interactable ? focus : tutorialClose).gameObject);
    }

    private static void LinkTutorialButton(Button button, Button left, Button right)
    {
        button.navigation = new Navigation
        {
            mode = Navigation.Mode.Explicit,
            selectOnLeft = left,
            selectOnRight = right
        };
    }

    private void CloseHowToPlay()
    {
        howToPlayPanel.SetActive(false);
        mainPanel.gameObject.SetActive(true);
        EventSystem.current.SetSelectedGameObject(howToPlayButton.gameObject);
    }

    private void BuildCustomizeRun()
    {
        customizeButton = CopyButton(playButton, playButton.transform, "CustomizeRunButton", "");
        var arrow = (RectTransform)customizeButton.transform;
        arrow.anchorMin = arrow.anchorMax = new Vector2(1f, .5f);
        arrow.anchoredPosition = new Vector2(44f, 0f);
        arrow.sizeDelta = new Vector2(68f, 68f);

        // Three corners on a small mesh keep the icon independent of font coverage.
        var icon = new GameObject("Triangle", typeof(RectTransform), typeof(CanvasRenderer));
        var triangle = icon.AddComponent<RunCustomizeTriangle>();
        triangle.color = playButton.GetComponentInChildren<TMP_Text>().color;
        triangle.raycastTarget = false;
        triangle.rectTransform.SetParent(arrow, false);
        triangle.rectTransform.sizeDelta = new Vector2(24f, 28f);
        customizeButton.onClick.AddListener(OpenCustomizeRun);
        var playNavigation = playButton.navigation;
        playNavigation.selectOnRight = customizeButton;
        playButton.navigation = playNavigation;
        var arrowNavigation = playNavigation;
        arrowNavigation.selectOnRight = null;
        arrowNavigation.selectOnLeft = playButton;
        customizeButton.navigation = arrowNavigation;

        var root = new GameObject("CustomizeRunPanel", typeof(RectTransform));
        root.SetActive(false);
        customizePanel = root;
        var panel = (RectTransform)root.transform;
        panel.SetParent(mainPanel.transform.parent, false);
        panel.SetSiblingIndex(fade.transform.GetSiblingIndex());
        panel.anchorMin = panel.anchorMax = new Vector2(.5f, .5f);
        panel.sizeDelta = new Vector2(500f, 300f);
        var background = root.AddComponent<UnityEngine.UI.Image>();
        background.color = new Color(.19f, .25f, .22f);

        var template = playButton.GetComponentInChildren<TMP_Text>();
        MakeLabel(template, panel, "Customize Run", new Vector2(0, 106), new Vector2(470, 60), 38);
        seedError = MakeLabel(template, panel, "", new Vector2(0, -38), new Vector2(470, 48), 23);

        var fieldObject = new GameObject("SeedInput", typeof(RectTransform));
        var field = (RectTransform)fieldObject.transform;
        field.SetParent(panel, false);
        field.anchoredPosition = new Vector2(0, 28);
        field.sizeDelta = new Vector2(410, 62);
        var fieldBackground = fieldObject.AddComponent<UnityEngine.UI.Image>();
        fieldBackground.color = new Color(.12f, .17f, .15f);
        var viewport = new GameObject("Text Area", typeof(RectTransform), typeof(UnityEngine.UI.RectMask2D));
        var viewportRect = (RectTransform)viewport.transform;
        viewportRect.SetParent(field, false);
        viewportRect.anchorMin = Vector2.zero;
        viewportRect.anchorMax = Vector2.one;
        viewportRect.offsetMin = new Vector2(16, 4);
        viewportRect.offsetMax = new Vector2(-16, -4);
        var value = MakeLabel(template, viewportRect, "", Vector2.zero, Vector2.zero, 30);
        var placeholder = MakeLabel(template, viewportRect, "Seed (blank for random)", Vector2.zero, Vector2.zero, 26);
        foreach (var label in new[] { value, placeholder })
        {
            label.rectTransform.anchorMin = Vector2.zero;
            label.rectTransform.anchorMax = Vector2.one;
            label.rectTransform.sizeDelta = Vector2.zero;
            label.alignment = TextAlignmentOptions.MidlineLeft;
        }
        placeholder.alpha = .7f;
        seedInput = fieldObject.AddComponent<TMP_InputField>();
        seedInput.targetGraphic = fieldBackground;
        seedInput.textViewport = viewportRect;
        seedInput.textComponent = value;
        seedInput.placeholder = placeholder;
        seedInput.lineType = TMP_InputField.LineType.SingleLine;
        seedInput.onValueChanged.AddListener(_ => seedError.text = "");

        var done = CopyButton(backButton, panel, "DoneButton", "Done");
        var doneRect = (RectTransform)done.transform;
        doneRect.anchorMin = doneRect.anchorMax = new Vector2(.5f, .5f);
        doneRect.anchoredPosition = new Vector2(0, -108);
        doneRect.sizeDelta = new Vector2(210, 60);
        done.onClick.AddListener(CloseCustomizeRun);
        Link(seedInput, done, done);
        Link(done, seedInput, seedInput);
    }

    private static UnityEngine.UI.Button CopyButton(UnityEngine.UI.Button template,
        Transform parent, string name, string label)
    {
        var button = Instantiate(template, parent, false);
        button.name = name;
        button.onClick = new UnityEngine.UI.Button.ButtonClickedEvent();
        button.GetComponentInChildren<TMP_Text>().text = label;
        return button;
    }

    private static TMP_Text MakeLabel(TMP_Text template, Transform parent,
        string label, Vector2 position, Vector2 size, float fontSize)
    {
        var text = Instantiate(template, parent, false);
        text.text = label;
        text.color = new Color(.99f, .96f, .88f);
        text.raycastTarget = false;
        text.enableAutoSizing = false;
        text.fontSize = fontSize;
        text.rectTransform.anchorMin = text.rectTransform.anchorMax = new Vector2(.5f, .5f);
        text.rectTransform.anchoredPosition = position;
        text.rectTransform.sizeDelta = size;
        return text;
    }

    private void OpenCustomizeRun()
    {
        if (starting) return;
        mainPanel.gameObject.SetActive(false);
        customizePanel.SetActive(true);
        seedInput.SetTextWithoutNotify(LevelChunkSpawner.MenuSeed?.ToString(CultureInfo.InvariantCulture) ?? "");
        seedError.text = "";
        EventSystem.current.SetSelectedGameObject(seedInput.gameObject);
    }

    private void CloseCustomizeRun()
    {
        string text = seedInput.text.Trim();
        int value = 0;
        if (text.Length > 0 && !int.TryParse(text, NumberStyles.Integer, CultureInfo.InvariantCulture, out value))
        {
            seedError.text = "Enter a whole number from ΓêÆ2147483648 to 2147483647.";
            return;
        }

        LevelChunkSpawner.SetMenuSeed(text.Length == 0 ? (int?)null : value);
        customizePanel.SetActive(false);
        mainPanel.gameObject.SetActive(true);
        EventSystem.current.SetSelectedGameObject(customizeButton.gameObject);
    }
    public void OpenSettings()
    {
        if (starting) return;
        mainPanel.gameObject.SetActive(false); settingsPanel.SetActive(true);
        EventSystem.current.SetSelectedGameObject(masterSlider.gameObject);
    }
    public void CloseSettings()
    {
        MenuAudioSettings.Save(); settingsPanel.SetActive(false); mainPanel.gameObject.SetActive(true);
        EventSystem.current.SetSelectedGameObject(settingsButton.gameObject);
    }
    public void Play()
    {
        if (starting) return;
        if (!Application.CanStreamedLevelBeLoaded(gameScene))
        { status.text = "Game scene is missing from Build Settings."; return; }
        LevelChunkSpawner.SetMenuSeed(LevelChunkSpawner.MenuSeed);
        starting = true;
        if (barkSource && barkSound)
            barkSource.PlayOneShot(barkSound);
        mainPanel.interactable = false; mainPanel.blocksRaycasts = false;
        EventSystem.current.SetSelectedGameObject(null);
        MenuAudioSettings.Save(); StartCoroutine(StartRun());
    }
    private IEnumerator StartRun()
    {
        Vector3 origin = kali.position;
        float endX = menuCamera.ViewportToWorldPoint(new Vector3(1.2f, 0, 10)).x;
        for (float t = 0; t < 1.2f; t += Time.unscaledDeltaTime)
        {
            float u = Mathf.Clamp01(t / 1.2f);
            if (menuMusic) menuMusic.SetFadeGain(Mathf.SmoothStep(1f, 0f, u));
            foreach (var layer in layers) layer.SpeedMultiplier = Mathf.Lerp(1f, 3f, u);
            kaliAnimator.speed = Mathf.Lerp(1f, 2.2f, u);
            kali.position = Vector3.Lerp(origin, new Vector3(endX, origin.y, 0), u * u);
            mainPanel.alpha = 1f - Mathf.SmoothStep(0, 1, u * 1.5f);
            fade.alpha = Mathf.SmoothStep(0, 1, Mathf.InverseLerp(.65f, 1f, u));
            yield return null;
        }
        if (menuMusic) menuMusic.SetFadeGain(0f);
        fade.alpha = 1; fade.blocksRaycasts = true;
        RunManager.QueueMenuEntrance(gameScene);
        yield return SceneManager.LoadSceneAsync(gameScene, LoadSceneMode.Single);
    }
    public void Quit()
    {
        MenuAudioSettings.Save();
#if UNITY_EDITOR
        UnityEditor.EditorApplication.isPlaying = false;
#elif !UNITY_WEBGL
        Application.Quit();
#endif
    }
    private void OnApplicationPause(bool paused) { if (paused) MenuAudioSettings.Save(); }
    private void OnApplicationQuit() { MenuAudioSettings.Save(); }
}
