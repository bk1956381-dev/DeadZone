using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEditor.Events;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

/// <summary>Creates the title screen and replaces the temporary HUD with the Phase 6 mobile UI.</summary>
public static class DeadzonePhase6Setup
{
    private const string TownPath = "Assets/Deadzone/Scenes/DeadzoneTown.unity";
    private const string MenuPath = "Assets/Deadzone/Scenes/MainMenu.unity";
    private const string UiFolder = "Assets/Deadzone/UI";
    private static readonly Color Charcoal = new Color(0.035f, 0.052f, 0.052f, 0.96f);
    private static readonly Color Panel = new Color(0.07f, 0.10f, 0.095f, 0.94f);
    private static readonly Color Green = new Color(0.22f, 0.34f, 0.25f, 1f);
    private static readonly Color Amber = new Color(0.84f, 0.42f, 0.12f, 1f);
    private static readonly Color TextColor = new Color(0.93f, 0.91f, 0.84f, 1f);

    [MenuItem("DeadZone/Phase 6/Build Professional Mobile UI")]
    public static void BuildPhase6()
    {
        EnsureUiFolder();
        var circle = CreateCircleSprite();
        var town = EditorSceneManager.OpenScene(TownPath, OpenSceneMode.Single);
        BuildTownUi(circle);
        EditorSceneManager.MarkSceneDirty(town);
        EditorSceneManager.SaveScene(town);
        var menu = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
        BuildMenuScene(circle);
        EditorSceneManager.MarkSceneDirty(menu);
        EditorSceneManager.SaveScene(menu, MenuPath);
        ConfigureBuildScenes();
        AssetDatabase.SaveAssets();
        AssetDatabase.Refresh();
        EditorSceneManager.OpenScene(MenuPath, OpenSceneMode.Single);
        Debug.Log("PHASE6_SETUP_OK mainMenu=first gameplay=DeadzoneTown professionalHUD=true pause=true settings=true howTo=true resultScreens=true circleControls=true");
    }

    private static void BuildTownUi(Sprite circle)
    {
        var canvasObject = GameObject.Find("Mobile Controls");
        var canvas = canvasObject != null ? canvasObject.GetComponent<Canvas>() : null;
        var safe = canvasObject != null ? canvasObject.transform.Find("SafeArea") : null;
        if (canvas == null || safe == null) throw new System.InvalidOperationException("Phase 3 Mobile Controls Canvas/SafeArea is missing.");
        var scaler = canvasObject.GetComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920f, 1080f);
        scaler.matchWidthOrHeight = 0.5f;
        DeleteChild(safe, "Gameplay HUD");
        DeleteChild(safe, "Phase 6 HUD");
        DeleteChild(safe, "Pause Overlay");
        DeleteChild(safe, "Mission Results");

        StyleMobileControls(safe, circle);
        var hud = Rect("Phase 6 HUD", safe, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
        hud.transform.SetAsLastSibling();
        var leftPanel = PanelRect("Top Left Mission", hud.transform, new Vector2(0, 1), new Vector2(0, 1), new Vector2(28, -24), new Vector2(520, 170), Panel);
        var healthLabel = Label(leftPanel.transform, "Health Label", "HEALTH  100 / 100", new Vector2(18, -13), new Vector2(465, 34), 25, TextAnchor.MiddleLeft);
        var healthBack = ImageRect(leftPanel.transform, "Health Track", new Vector2(18, -55), new Vector2(470, 17), new Color(.16f, .18f, .16f));
        var fill = ImageRect(healthBack.transform, "Health Fill", Vector2.zero, Vector2.zero, new Color(.28f, .72f, .38f));
        AnchorStretch(fill.rectTransform, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
        fill.type = Image.Type.Filled; fill.fillMethod = Image.FillMethod.Horizontal; fill.fillOrigin = 0; fill.fillAmount = 1f;
        var objective = Label(leftPanel.transform, "Mission Objective", "OBJECTIVE  Collect five supply boxes", new Vector2(18, -78), new Vector2(470, 55), 21, TextAnchor.UpperLeft);
        objective.horizontalOverflow = HorizontalWrapMode.Wrap;

        var timerPanel = PanelRect("Timer Panel", hud.transform, new Vector2(.5f, 1), new Vector2(.5f, 1), new Vector2(0, -22), new Vector2(210, 70), Panel);
        var timer = Label(timerPanel.transform, "Mission Timer", "03:00", Vector2.zero, Vector2.zero, 36, TextAnchor.MiddleCenter, true);
        var rightPanel = PanelRect("Mission Stats", hud.transform, new Vector2(1, 1), new Vector2(1, 1), new Vector2(-28, -24), new Vector2(360, 110), Panel);
        var supplies = Label(rightPanel.transform, "Supply Counter", "SUPPLIES  0 / 5", new Vector2(18, -12), new Vector2(320, 36), 24, TextAnchor.MiddleLeft);
        var score = Label(rightPanel.transform, "Score Counter", "SCORE  0000", new Vector2(18, -55), new Vector2(320, 36), 23, TextAnchor.MiddleLeft);
        var pauseButton = Button(hud.transform, "Pause Button", "Ⅱ", new Vector2(1, 1), new Vector2(1, 1), new Vector2(-28, -148), new Vector2(72, 72), Amber, 28);

        var notice = Label(hud.transform, "Mission Notification", "", new Vector2(.5f, .2f), new Vector2(.5f, .2f), Vector2.zero, new Vector2(800, 72), 29, TextAnchor.MiddleCenter);
        notice.color = new Color(1f, .78f, .34f); notice.gameObject.SetActive(false);

        var pause = FullOverlay(safe, "Pause Overlay", new Color(.015f, .024f, .025f, .84f));
        var pauseCard = CenterCard(pause.transform, "Pause Card", new Vector2(600, 610));
        Label(pauseCard.transform, "Pause Title", "PAUSED", new Vector2(40, -24), new Vector2(520, 70), 48, TextAnchor.MiddleCenter);
        var resumeButton = Button(pauseCard.transform, "Resume Button", "RESUME", TopLeft(40, -112), new Vector2(520, 72), Amber, 26);
        var restartButton = Button(pauseCard.transform, "Restart Mission Button", "RESTART MISSION", TopLeft(40, -205), new Vector2(520, 68), Green, 24);
        var pauseSettings = Button(pauseCard.transform, "Pause Settings Button", "SETTINGS", TopLeft(40, -293), new Vector2(520, 68), Green, 24);
        var pauseHow = Button(pauseCard.transform, "Pause How To Button", "HOW TO PLAY", TopLeft(40, -381), new Vector2(520, 68), Green, 24);
        var pauseMenu = Button(pauseCard.transform, "Pause Main Menu Button", "MAIN MENU", TopLeft(40, -469), new Vector2(520, 68), Green, 24);

        var pauseSettingsPanel = BuildSettingsPanel(pause.transform, "Pause Settings Panel");
        var pauseHowPanel = BuildHowToPanel(pause.transform, "Pause How To Panel");
        pauseSettingsPanel.root.SetActive(false); pauseHowPanel.SetActive(false);
        var pauseController = hud.AddComponent<PauseMenuController>();
        var mobileInput = canvasObject.GetComponentInChildren<MobileInput>(true);
        var manager = GameObject.Find("GameManager")?.GetComponent<GameManager>();
        pauseController.Configure(manager, pause, pauseCard, pauseSettingsPanel.root, pauseHowPanel, mobileInput);
        UnityEventTools.AddPersistentListener(resumeButton.onClick, pauseController.Resume);
        UnityEventTools.AddPersistentListener(restartButton.onClick, pauseController.RestartMission);
        UnityEventTools.AddPersistentListener(pauseSettings.onClick, pauseController.ShowSettings);
        UnityEventTools.AddPersistentListener(pauseHow.onClick, pauseController.ShowHowToPlay);
        UnityEventTools.AddPersistentListener(pauseMenu.onClick, pauseController.MainMenu);
        UnityEventTools.AddPersistentListener(pauseSettingsPanel.back.onClick, pauseController.ShowPause);
        UnityEventTools.AddPersistentListener(pauseHowPanel.GetComponentInChildren<Button>().onClick, pauseController.ShowPause);
        EditorUtility.SetDirty(pauseController);

        var results = FullOverlay(safe, "Mission Results", new Color(.015f, .024f, .025f, .9f));
        var resultCard = CenterCard(results.transform, "Results Card", new Vector2(790, 660));
        var resultTitle = Label(resultCard.transform, "Results Title", "MISSION COMPLETE", new Vector2(40, -24), new Vector2(710, 80), 42, TextAnchor.MiddleCenter);
        var resultDetails = Label(resultCard.transform, "Results Details", "", new Vector2(70, -126), new Vector2(650, 230), 27, TextAnchor.MiddleCenter);
        var replay = Button(resultCard.transform, "Replay Button", "PLAY AGAIN", TopLeft(115, -410), new Vector2(560, 72), Amber, 25);
        var resultsMenu = Button(resultCard.transform, "Results Main Menu Button", "MAIN MENU", TopLeft(115, -505), new Vector2(560, 72), Green, 25);
        results.SetActive(false);
        var resultsController = hud.AddComponent<ResultsScreen>();
        resultsController.Configure(manager, results, resultTitle, resultDetails, replay, resultsMenu);
        EditorUtility.SetDirty(resultsController);
        pause.SetActive(false);

        var hudController = hud.AddComponent<GameplayHUD>();
        var player = GameObject.FindGameObjectWithTag("Player");
        var playerHealth = player.GetComponent<PlayerHealth>();
        manager.Configure(playerHealth, player.GetComponent<PlayerController>(), player.GetComponent<PlayerInput>(),
            GameObject.Find("SpawnManager") != null ? GameObject.Find("SpawnManager").GetComponent<SpawnManager>() : UnityEngine.Object.FindAnyObjectByType<SpawnManager>(),
            UnityEngine.Object.FindAnyObjectByType<EscapeGate>(), hudController);
        EditorUtility.SetDirty(manager);
        hudController.ConfigureProfessional(playerHealth, manager, healthLabel, fill, supplies, score, timer, objective, notice, pauseButton, pauseController);
        EditorUtility.SetDirty(hudController);
        if (UnityEngine.Object.FindAnyObjectByType<EventSystem>() == null)
            new GameObject("EventSystem", typeof(EventSystem), typeof(StandaloneInputModule));
    }

    private static void BuildMenuScene(Sprite circle)
    {
        CreateMenuBackground();
        var canvasObject = new GameObject("Main Menu Canvas", typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
        var canvas = canvasObject.GetComponent<Canvas>(); canvas.renderMode = RenderMode.ScreenSpaceOverlay; canvas.sortingOrder = 2;
        var scaler = canvasObject.GetComponent<CanvasScaler>(); scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize; scaler.referenceResolution = new Vector2(1920, 1080); scaler.matchWidthOrHeight = .5f;
        var root = Rect("Menu Safe Area", canvasObject.transform, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero); root.AddComponent<SafeAreaPanel>();
        var shade = ImageRect(root.transform, "Atmosphere Shade", Vector2.zero, Vector2.zero, new Color(.012f, .024f, .024f, .54f)); AnchorStretch(shade.rectTransform, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero); shade.raycastTarget = false;
        var mainPanel = PanelRect("Main Menu Panel", root.transform, Vector2.zero, new Vector2(.46f, 1), Vector2.zero, Vector2.zero, new Color(.025f, .04f, .038f, .88f));
        Label(mainPanel.transform, "Game Title", "DEADZONE", new Vector2(70, -145), new Vector2(700, 100), 66, TextAnchor.MiddleLeft);
        var subtitle = Label(mainPanel.transform, "Game Subtitle", "THE LAST ESCAPE", new Vector2(74, -236), new Vector2(650, 48), 27, TextAnchor.MiddleLeft); subtitle.color = new Color(.89f, .57f, .22f);
        Label(mainPanel.transform, "Menu Eyebrow", "SURVIVAL  /  SINGLE PLAYER", new Vector2(74, -300), new Vector2(650, 40), 17, TextAnchor.MiddleLeft).color = new Color(.62f, .69f, .59f);
        var play = Button(mainPanel.transform, "Play Button", "PLAY", TopLeft(70, -390), new Vector2(610, 76), Amber, 28);
        var settingsButton = Button(mainPanel.transform, "Settings Button", "SETTINGS", TopLeft(70, -486), new Vector2(610, 68), Green, 23);
        var howButton = Button(mainPanel.transform, "How To Play Button", "HOW TO PLAY", TopLeft(70, -574), new Vector2(610, 68), Green, 23);
        var exit = Button(mainPanel.transform, "Exit Button", "EXIT GAME", TopLeft(70, -662), new Vector2(610, 68), new Color(.32f, .15f, .12f), 23);
        Label(mainPanel.transform, "Version Label", "VERSION 1.0  •  OFFLINE SURVIVAL", new Vector2(74, -760), new Vector2(650, 36), 16, TextAnchor.MiddleLeft).color = new Color(.62f, .66f, .60f);

        var menuSettings = BuildSettingsPanel(root.transform, "Menu Settings Panel"); menuSettings.root.SetActive(false);
        var howPanel = BuildHowToPanel(root.transform, "Menu How To Panel"); howPanel.SetActive(false);
        var controller = root.gameObject.AddComponent<MainMenuController>();
        controller.Configure(mainPanel, menuSettings.root, howPanel);
        UnityEventTools.AddPersistentListener(play.onClick, controller.Play);
        UnityEventTools.AddPersistentListener(settingsButton.onClick, controller.ShowSettings);
        UnityEventTools.AddPersistentListener(howButton.onClick, controller.ShowHowToPlay);
        UnityEventTools.AddPersistentListener(exit.onClick, controller.Exit);
        UnityEventTools.AddPersistentListener(menuSettings.back.onClick, controller.ShowMain);
        UnityEventTools.AddPersistentListener(howPanel.GetComponentInChildren<Button>().onClick, controller.ShowMain);
        EditorUtility.SetDirty(controller);
        new GameObject("SettingsManager", typeof(SettingsManager));
        if (UnityEngine.Object.FindAnyObjectByType<EventSystem>() == null) new GameObject("EventSystem", typeof(EventSystem), typeof(StandaloneInputModule));
        var camera = Camera.main;
        if (camera != null) camera.backgroundColor = new Color(.08f, .1f, .09f);
    }

    private static void CreateMenuBackground()
    {
        var cameraObject = new GameObject("Menu Camera", typeof(Camera), typeof(AudioListener));
        cameraObject.tag = "MainCamera";
        cameraObject.transform.position = new Vector3(0, 7.2f, -18f);
        cameraObject.transform.rotation = Quaternion.Euler(9f, 0f, 0f);
        var camera = cameraObject.GetComponent<Camera>(); camera.fieldOfView = 52f; camera.farClipPlane = 160f; camera.clearFlags = CameraClearFlags.SolidColor;
        var ground = GameObject.CreatePrimitive(PrimitiveType.Plane); ground.name = "Menu Road and Ground"; ground.transform.position = new Vector3(0, -.1f, 18); ground.transform.localScale = new Vector3(5.5f, 1, 7f); ground.GetComponent<Renderer>().sharedMaterial = MakeMaterial("Menu_Ground", new Color(.16f, .17f, .15f));
        var road = GameObject.CreatePrimitive(PrimitiveType.Cube); road.name = "Menu Road"; road.transform.position = new Vector3(0, .03f, 16); road.transform.localScale = new Vector3(9, .05f, 75); road.GetComponent<Renderer>().sharedMaterial = MakeMaterial("Menu_Road", new Color(.105f, .115f, .11f));
        AddBuilding("Assets/Deadzone/Prefabs/Town/Warehouse.prefab", new Vector3(-15, 0, 19), 0.78f);
        AddBuilding("Assets/Deadzone/Prefabs/Town/Residential_A.prefab", new Vector3(13, 0, 30), 1.05f);
        AddBuilding("Assets/Deadzone/Prefabs/Town/Corner_Shop.prefab", new Vector3(-5, 0, 43), .84f);
        var light = new GameObject("Menu Directional Light", typeof(Light)); light.transform.rotation = Quaternion.Euler(42, -28, 0); var lamp = light.GetComponent<Light>(); lamp.type = LightType.Directional; lamp.intensity = .75f; lamp.color = new Color(.78f, .82f, .72f);
        RenderSettings.ambientLight = new Color(.2f, .23f, .21f);
        RenderSettings.fog = true; RenderSettings.fogColor = new Color(.11f, .14f, .13f); RenderSettings.fogMode = FogMode.ExponentialSquared; RenderSettings.fogDensity = .012f;
    }
    private static void AddBuilding(string path, Vector3 position, float scale)
    { var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(path); if (prefab == null) return; var building = (GameObject)PrefabUtility.InstantiatePrefab(prefab); building.name = "Menu Background " + prefab.name; building.transform.position = position; building.transform.localScale = Vector3.one * scale; }

    private static (GameObject root, Button back) BuildSettingsPanel(Transform parent, string name)
    {
        var overlay = FullOverlay(parent, name, new Color(.015f, .024f, .025f, .84f));
        var card = CenterCard(overlay.transform, name + " Card", new Vector2(760, 650));
        Label(card.transform, "Settings Title", "FIELD SETTINGS", new Vector2(42, -24), new Vector2(676, 68), 40, TextAnchor.MiddleCenter);
        var music = AddSliderRow(card.transform, "Music Volume", "MUSIC VOLUME", -135, .7f, 0f, 1f);
        var sfx = AddSliderRow(card.transform, "SFX Volume", "SOUND EFFECTS", -250, .8f, 0f, 1f);
        var sensitivity = AddSliderRow(card.transform, "Camera Sensitivity", "CAMERA SENSITIVITY", -365, .12f, .04f, .3f);
        var reset = Button(card.transform, "Reset Defaults Button", "RESET DEFAULTS", TopLeft(48, -460), new Vector2(320, 68), Green, 20);
        var back = Button(card.transform, "Settings Back Button", "BACK", new Vector2(1, 1), new Vector2(1, 1), new Vector2(-48, -560), new Vector2(200, 68), Amber, 20);
        var settings = card.AddComponent<SettingsPanelController>();
        settings.Configure(music.slider, sfx.slider, sensitivity.slider, music.value, sfx.value, sensitivity.value);
        UnityEventTools.AddPersistentListener(reset.onClick, settings.ResetDefaults);
        EditorUtility.SetDirty(settings);
        return (overlay, back);
    }
    private static (Slider slider, Text value) AddSliderRow(Transform parent, string name, string title, float y, float value, float min, float max)
    {
        Label(parent, name + " Label", title, new Vector2(50, y), new Vector2(420, 38), 21, TextAnchor.MiddleLeft);
        var valueText = Label(parent, name + " Value", "", new Vector2(570, y), new Vector2(130, 38), 20, TextAnchor.MiddleRight);
        var track = ImageRect(parent, name + " Track", new Vector2(50, y - 61), new Vector2(650, 12), new Color(.16f, .19f, .17f));
        var fill = ImageRect(track.transform, "Fill", Vector2.zero, Vector2.zero, Amber); AnchorStretch(fill.rectTransform, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
        var handle = ImageRect(parent, name + " Handle", Vector2.zero, new Vector2(34, 34), TextColor); handle.sprite = CreateCircleSprite();
        var slider = track.gameObject.AddComponent<Slider>(); slider.fillRect = fill.rectTransform; slider.handleRect = handle.rectTransform; slider.targetGraphic = handle; slider.minValue = min; slider.maxValue = max; slider.value = value; slider.direction = Slider.Direction.LeftToRight;
        return (slider, valueText);
    }
    private static GameObject BuildHowToPanel(Transform parent, string name)
    {
        var overlay = FullOverlay(parent, name, new Color(.015f, .024f, .025f, .86f));
        var card = CenterCard(overlay.transform, name + " Card", new Vector2(1100, 770));
        Label(card.transform, "How To Title", "FIELD GUIDE", new Vector2(48, -22), new Vector2(1000, 72), 42, TextAnchor.MiddleCenter);
        var guide = "MOVE     Left joystick\nLOOK     Swipe the right side of the screen\nSPRINT   Hold Sprint to run\nJUMP     Tap Jump\n\nAvoid the zombies. Collect medical kits to recover health.\nSecure all five supply boxes, then reach the evacuation gate\nbefore the timer expires.";
        var text = Label(card.transform, "Instructions", guide, new Vector2(80, -125), new Vector2(940, 460), 26, TextAnchor.MiddleLeft); text.lineSpacing = 1.3f; text.horizontalOverflow = HorizontalWrapMode.Wrap;
        Button(card.transform, "How To Back Button", "BACK", new Vector2(.5f, 0), new Vector2(.5f, 0), new Vector2(0, 58), new Vector2(260, 68), Amber, 22);
        return overlay;
    }

    private static void StyleMobileControls(Transform safe, Sprite circle)
    {
        foreach (var joystick in safe.GetComponentsInChildren<VirtualJoystick>(true))
        {
            var image = joystick.GetComponent<Image>(); if (image != null) { image.sprite = circle; image.color = new Color(.1f, .16f, .13f, .74f); image.raycastTarget = true; }
            var knob = joystick.transform.Find("Joystick Knob"); if (knob != null) { var knobImage = knob.GetComponent<Image>(); if (knobImage != null) { knobImage.sprite = circle; knobImage.color = new Color(.75f, .65f, .43f, .86f); knobImage.raycastTarget = false; } }
            var rect = (RectTransform)joystick.transform; rect.sizeDelta = new Vector2(210, 210);
        }
        foreach (var button in safe.GetComponentsInChildren<TouchButton>(true))
        {
            var image = button.GetComponent<Image>(); if (image != null) { image.sprite = circle; image.color = new Color(.18f, .28f, .22f, .84f); image.raycastTarget = true; }
            var rect = (RectTransform)button.transform; rect.sizeDelta = new Vector2(128, 128);
            var label = button.GetComponentInChildren<Text>(true); if (label != null) { label.fontSize = 19; label.color = TextColor; label.raycastTarget = false; }
        }
    }

    private static Text Label(Transform parent, string name, string value, Vector2 position, Vector2 size, int fontSize, TextAnchor align, bool stretch = false)
    {
        var go = Rect(name, parent, stretch ? Vector2.zero : new Vector2(0, 1), stretch ? Vector2.one : new Vector2(0, 1), position, size);
        var rect = (RectTransform)go.transform; rect.pivot = stretch ? new Vector2(.5f, .5f) : new Vector2(0, 1);
        var text = go.AddComponent<Text>(); text.text = value; text.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf"); text.fontSize = fontSize; text.alignment = align; text.color = TextColor; text.raycastTarget = false; text.fontStyle = FontStyle.Bold; text.resizeTextForBestFit = true; text.resizeTextMinSize = Mathf.Max(12, fontSize - 4); text.resizeTextMaxSize = fontSize;
        return text;
    }
    private static Text Label(Transform parent, string name, string value, Vector2 anchorMin, Vector2 anchorMax, Vector2 pos, Vector2 size, int fontSize, TextAnchor align)
    { var text = Label(parent, name, value, pos, size, fontSize, align); var rect = (RectTransform)text.transform; rect.anchorMin = anchorMin; rect.anchorMax = anchorMax; rect.pivot = anchorMin.x == 0 && anchorMin.y == 1 ? new Vector2(0, 1) : new Vector2(.5f, .5f); return text; }

    private static Button Button(Transform parent, string name, string title, Vector2 pos, Vector2 size, Color color, int fontSize) => Button(parent, name, title, new Vector2(0, 1), new Vector2(0, 1), pos, size, color, fontSize);
    private static Button Button(Transform parent, string name, string title, Vector2 min, Vector2 max, Vector2 pos, Vector2 size, Color color, int fontSize)
    {
        var go = Rect(name, parent, min, max, pos, size); var image = go.AddComponent<Image>(); image.color = color; image.raycastTarget = true;
        var button = go.AddComponent<Button>(); button.targetGraphic = image; var colors = button.colors; colors.highlightedColor = Color.Lerp(color, Color.white, .16f); colors.pressedColor = Color.Lerp(color, Color.black, .2f); button.colors = colors;
        var label = Label(go.transform, name + " Label", title, Vector2.zero, Vector2.zero, fontSize, TextAnchor.MiddleCenter, true); label.color = TextColor;
        return button;
    }
    private static Image ImageRect(Transform parent, string name, Vector2 pos, Vector2 size, Color color)
    { var go = Rect(name, parent, new Vector2(0, 1), new Vector2(0, 1), pos, size); var image = go.AddComponent<Image>(); image.color = color; image.raycastTarget = false; return image; }
    private static GameObject PanelRect(string name, Transform parent, Vector2 min, Vector2 max, Vector2 pos, Vector2 size, Color color)
    { var panel = Rect(name, parent, min, max, pos, size); var image = panel.AddComponent<Image>(); image.color = color; image.raycastTarget = false; return panel; }
    private static GameObject FullOverlay(Transform parent, string name, Color color)
    { var panel = PanelRect(name, parent, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero, color); var image = panel.GetComponent<Image>(); image.raycastTarget = true; return panel; }
    private static GameObject CenterCard(Transform parent, string name, Vector2 size) => PanelRect(name, parent, new Vector2(.5f, .5f), new Vector2(.5f, .5f), Vector2.zero, size, Panel);
    private static GameObject Rect(string name, Transform parent, Vector2 min, Vector2 max, Vector2 pos, Vector2 size)
    { var go = new GameObject(name, typeof(RectTransform)); go.transform.SetParent(parent, false); var rect = (RectTransform)go.transform; rect.anchorMin = min; rect.anchorMax = max; rect.pivot = new Vector2(.5f, .5f); rect.anchoredPosition = pos; rect.sizeDelta = size; return go; }
    private static void AnchorStretch(RectTransform rect, Vector2 min, Vector2 max, Vector2 offsetMin, Vector2 offsetMax)
    { rect.anchorMin = min; rect.anchorMax = max; rect.offsetMin = offsetMin; rect.offsetMax = offsetMax; }
    private static Vector2 TopLeft(float x, float y) => new Vector2(x, y);
    private static void DeleteChild(Transform parent, string name) { var child = parent.Find(name); if (child != null) Object.DestroyImmediate(child.gameObject); }

    private static Sprite CreateCircleSprite()
    {
        var path = UiFolder + "/SoftCircle.png";
        if (!File.Exists(path))
        {
            const int size = 96; var tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
            for (var y = 0; y < size; y++) for (var x = 0; x < size; x++)
            { var dx = x - (size - 1) * .5f; var dy = y - (size - 1) * .5f; var dist = Mathf.Sqrt(dx * dx + dy * dy); var alpha = Mathf.Clamp01((size * .48f - dist) / 2f); tex.SetPixel(x, y, new Color(1, 1, 1, alpha)); }
            tex.Apply(); File.WriteAllBytes(path, tex.EncodeToPNG()); Object.DestroyImmediate(tex); AssetDatabase.ImportAsset(path);
        }
        var importer = (TextureImporter)AssetImporter.GetAtPath(path); importer.textureType = TextureImporterType.Sprite; importer.alphaIsTransparency = true; importer.mipmapEnabled = false; importer.SaveAndReimport();
        return AssetDatabase.LoadAssetAtPath<Sprite>(path);
    }
    private static void EnsureUiFolder() { if (!AssetDatabase.IsValidFolder(UiFolder)) AssetDatabase.CreateFolder("Assets/Deadzone", "UI"); }
    private static Material MakeMaterial(string name, Color color)
    { var path = UiFolder + "/" + name + ".mat"; var mat = AssetDatabase.LoadAssetAtPath<Material>(path); if (mat == null) { mat = new Material(Shader.Find("Universal Render Pipeline/Lit")); AssetDatabase.CreateAsset(mat, path); } mat.color = color; return mat; }
    private static void ConfigureBuildScenes()
    { var menu = AssetDatabase.AssetPathToGUID(MenuPath); var town = AssetDatabase.AssetPathToGUID(TownPath); EditorBuildSettings.scenes = new[] { new EditorBuildSettingsScene(MenuPath, true), new EditorBuildSettingsScene(TownPath, true), new EditorBuildSettingsScene("Assets/Scenes/SampleScene.unity", true) }; }
}
