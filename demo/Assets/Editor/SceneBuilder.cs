using System;
using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using UnityEngine.Video;
using TMPro;
using UnityEngine.TextCore.LowLevel;
using Karkas.Awakening;
using Karkas.Core;
using Karkas.Dialogue;
using Karkas.UI;

namespace Karkas.Editor
{
    /// <summary>
    /// Собирает сцены демки из меню Karkas. Основное: Create All Scenes
    /// (01_Awakening, 02_Swamp, 03_Duke). Старая 02_Dialogue остаётся как отдельный пункт,
    /// из Build Settings при полной сборке выключается, файлы диалогов не удаляются.
    /// </summary>
    public static partial class SceneBuilder
    {
        const string Scene01Path = "Assets/Scenes/01_Awakening.unity";
        const string Scene02Path = "Assets/Scenes/02_Dialogue.unity";
        const string Scene01Name = "01_Awakening";
        const string Scene02Name = "02_Dialogue";
        const string Scene02SwampPath = "Assets/Scenes/02_Swamp.unity";
        const string Scene02SwampName = "02_Swamp";
        const string Scene03DukePath = "Assets/Scenes/03_Duke.unity";
        const string Scene03DukeName = "03_Duke";
        const string PhilosopherSwampDialoguePath = "Assets/Data/Dialogues/PhilosopherSwampDialogue.asset";
        const string DukeDialoguePath = "Assets/Data/Dialogues/DukeDialogue.asset";
        const string PhilosopherStylePath = "Assets/Data/Dialogues/PhilosopherStyle.asset";
        const string DukeStylePath = "Assets/Data/Dialogues/DukeStyle.asset";

        const string VideoClipPath = "Assets/Art/forest_awakening.mp4";
        const string RenderTexturePath = "Assets/Art/ForestRT.renderTexture";
        const string FontTtfPath = "Assets/Art/Fonts/arial.ttf";
        const string FontAssetPath = "Assets/Art/Fonts/arial SDF.asset";
        const string PixelFontTtfPath = "Assets/Art/Fonts/PressStart2P-Regular.ttf";
        const string PixelFontAssetPath = "Assets/Art/Fonts/PressStart2P Raster.asset";
        const string BlurMaterialPath = "Assets/Art/Materials/ForestBlur.mat";
        const string BlurShaderName = "Karkas/UIBlur";
        const string WakeRtPath = "Assets/Art/WakeRT.renderTexture";
        const string ForestSourceRtPath = "Assets/Art/ForestSourceRT.renderTexture";
        const string MedievalTtfPath = "Assets/Art/Fonts/MedievalSharp-Regular.ttf";
        const string MedievalFontAssetPath = "Assets/Art/Fonts/MedievalSharp Raster.asset";
        const string PhilosopherTtfPath = "Assets/Art/Fonts/Philosopher-Regular.ttf";
        const string PhilosopherFontAssetPath = "Assets/Art/Fonts/Philosopher Raster.asset";
        const int VirtualWidth = 640;
        const int VirtualHeight = 360;

        const string DialogueAssetPath = "Assets/Data/Dialogues/PhilosopherDialogue.asset";
        const string StoryStateAssetPath = "Assets/Data/Dialogues/StoryState.asset";
        const string ChoicePrefabPath = "Assets/Prefabs/ChoiceButton.prefab";

        const float ReferenceWidth = 1920f;
        const float ReferenceHeight = 1080f;
        const float DialogueHeight = 300f;
        const float ButtonRowHeight = 56f;

        static TMP_FontAsset s_Font;
        static TMP_FontAsset s_PixelFont;
        static TMP_FontAsset s_HintFont;
        static readonly List<string> s_Notes = new List<string>();

        [MenuItem("Karkas/Create All Scenes", false, 0)]
        public static void CreateAllScenesMenu()
        {
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())
                return;
            s_Notes.Clear();
            s_Font = EnsureCyrillicFont();
            // 01_Awakening не пересобираем: сцена уже принята.
            CreateSwampScene();
            CreateDukeScene();
            SetMainBuildSettings(Scene01Path, Scene02SwampPath, Scene03DukePath);
            LogDone(
                "Собраны 02_Swamp и 03_Duke от первого лица. 01_Awakening не трогали.\n" +
                "Открой 01_Awakening и нажми Play. Старая 02_Dialogue в билде выключена.");
        }

        [MenuItem("Karkas/Create Scene 01_Awakening", false, 1)]
        public static void CreateAwakeningSceneMenu()
        {
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())
                return;
            s_Notes.Clear();
            s_Font = EnsureCyrillicFont();
            CreateAwakeningScene();
            TryAddToBuildSettings(Scene01Path);
            LogDone("Сцена пробуждения сохранена: " + Scene01Path);
        }

        [MenuItem("Karkas/Create Scene 02_Dialogue", false, 2)]
        public static void CreateDialogueSceneMenu()
        {
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())
                return;
            s_Notes.Clear();
            s_Font = EnsureCyrillicFont();
            CreateDialogueScene();
            TryAddToBuildSettings(Scene02Path);
            LogDone("Сцена диалога сохранена: " + Scene02Path);
        }

        [MenuItem("Karkas/Create Both Scenes", false, 3)]
        public static void CreateBothScenesMenu()
        {
            // Старое меню теперь собирает весь кусок 1–3, как Create All Scenes.
            CreateAllScenesMenu();
        }

        // ------------------------------------------------------------------
        // Сцены
        // ------------------------------------------------------------------

        static void CreateAwakeningScene()
        {
            Scene scene = BeginNewScene(Scene01Path);

            EnsureCamera();
            EnsureEventSystem();

            RenderTexture wakeRt = EnsureRenderTexture(
                WakeRtPath, "WakeRT", VirtualWidth, VirtualHeight, FilterMode.Point, 16);
            Camera wakeCam = CreateWakeCamera(wakeRt);
            Canvas wakeCanvas = CreateWakeCanvas(wakeCam);

            RectTransform black = CreateUi(wakeCanvas.transform, "Black");
            StretchAll(black, 0f, 0f, 0f, 0f);
            var blackImage = black.gameObject.AddComponent<Image>();
            blackImage.color = Color.black;
            blackImage.raycastTarget = false;

            RenderTexture forestRt = CreateContainedForest(wakeCanvas.transform, out _, out RawImage forestImage, out Image fogImage, out VideoHideOnEnd videoEnd, out RectTransform forestSlot);

            RectTransform noiseRt = CreateUi(wakeCanvas.transform, "Noise");
            StretchAll(noiseRt, 0f, 0f, 0f, 0f);
            var noiseImage = noiseRt.gameObject.AddComponent<RawImage>();
            noiseImage.color = Color.white;
            noiseImage.raycastTarget = false;
            var noise = noiseRt.gameObject.AddComponent<CutsceneNoiseOverlay>();

            RectTransform eyelids = CreateEyelids(wakeCanvas.transform);
            Wire(eyelids.GetComponent<EyelidGraphic>(), so =>
            {
                so.FindProperty("feather").floatValue = 0f;
                so.FindProperty("edgeOverflow").floatValue = 0f;
                so.FindProperty("curveDepthFactor").floatValue = EyelidGraphic.PrototypeCurveDepth;
                so.FindProperty("openness").floatValue = 0f;
            });

            RectTransform bars = CreateCinematicBars(wakeCanvas.transform);
            var cinematicBars = bars.GetComponent<CinematicBars>();

            RectTransform skipHint = CreateWakeSkipHint(wakeCanvas.transform, cinematicBars);
            skipHint.SetAsLastSibling();

            Canvas display = CreateDisplayCanvas();
            RectTransform letterbox = CreateUi(display.transform, "Letterbox");
            StretchAll(letterbox, 0f, 0f, 0f, 0f);
            var letterboxImage = letterbox.gameObject.AddComponent<Image>();
            letterboxImage.color = Color.black;
            letterboxImage.raycastTarget = false;

            RectTransform present = CreateUi(display.transform, "WakePresent");
            var presentImage = present.gameObject.AddComponent<RawImage>();
            presentImage.color = Color.white;
            presentImage.texture = wakeRt;
            presentImage.raycastTarget = false;
            presentImage.material = null;
            present.gameObject.AddComponent<IntegerLetterbox>();

            StoryState storyState = EnsureStoryState();
            CreateGameFlow(storyState);

            GameObject awakeningGo = new GameObject("Awakening");
            var sequence = awakeningGo.AddComponent<AwakeningSequence>();
            var cutsceneSkip = awakeningGo.AddComponent<CutsceneSkip>();
            var vision = awakeningGo.AddComponent<WakeVision>();

            Wire(vision, so =>
            {
                so.FindProperty("forestImage").objectReferenceValue = forestImage;
                so.FindProperty("sourceTexture").objectReferenceValue = forestRt;
                so.FindProperty("fogGraphic").objectReferenceValue = fogImage;
                so.FindProperty("forestRoot").objectReferenceValue = forestSlot.gameObject;
                so.FindProperty("videoEnd").objectReferenceValue = videoEnd;
            });

            Wire(sequence, so =>
            {
                so.FindProperty("eyelids").objectReferenceValue = eyelids.GetComponent<EyelidGraphic>();
                so.FindProperty("vision").objectReferenceValue = vision;
                so.FindProperty("noise").objectReferenceValue = noise;
                so.FindProperty("cutsceneSkip").objectReferenceValue = cutsceneSkip;
                so.FindProperty("playOnStart").boolValue = true;
                so.FindProperty("loadNextOnFinished").boolValue = true;
                so.FindProperty("duration").floatValue = WakeTimeline.DurationSeconds;
                so.FindProperty("ticksPerSecond").floatValue = WakeTimeline.TicksPerSecond;
            });

            Wire(cutsceneSkip, so =>
            {
                so.FindProperty("hintObject").objectReferenceValue = skipHint.gameObject;
                so.FindProperty("hintText").objectReferenceValue = skipHint.GetComponentInChildren<TMP_Text>(true);
                so.FindProperty("hint").stringValue = CutsceneSkip.DefaultHint;
                so.FindProperty("beginOnStart").boolValue = false;
                so.FindProperty("skipDelaySeconds").floatValue = CutsceneSkip.DefaultDelaySeconds;
                so.FindProperty("timelineSecondsPerWallSecond").floatValue = WakeTimeline.TimelineSecondsPerWallSecond;
            });

            skipHint.gameObject.SetActive(false);
            FinishScene(scene, Scene01Path);
            s_Notes.Add("Кадр 640×360 (16:9), на 1920×1080 увеличивается ровно в 3 раза без боковых полей. Лес закрывает экран.");
            s_Notes.Add("Сверху и снизу тонкие чёрные полосы (по 11% высоты). Подсказка «Пробел — пропустить» по центру нижней полосы.");
            s_Notes.Add("Длительность как в прототипе: 6,6 с реального времени (тик 16 мс на цикле 33 мс). Диалог не запускается.");
        }

        static void CreateDialogueScene()
        {
            Scene scene = BeginNewScene(Scene02Path);

            EnsureCamera();
            EnsureEventSystem();
            Canvas canvas = CreateCanvas();

            CreateForestBackground(canvas.transform);

            RectTransform dialogueBox = CreateDialogueBox(canvas.transform);
            RectTransform buttonRow = CreateButtonRow(canvas.transform);
            RectTransform choices = CreateChoices(canvas.transform);
            RectTransform historyPanel = CreateHistoryPanel(canvas.transform);

            Button backButton = FindButton(buttonRow, "BackButton");
            Button historyButton = FindButton(buttonRow, "HistoryButton");
            Button autoButton = FindButton(buttonRow, "AutoButton");

            Button choicePrefab = EnsureChoicePrefab();
            DialogueData dialogueData = EnsureDialogueData();
            StoryState storyState = EnsureStoryState();
            CreateGameFlow(storyState);

            var runner = dialogueBox.gameObject.AddComponent<DialogueRunner>();
            var history = dialogueBox.gameObject.AddComponent<DialogueHistory>();
            var buttons = buttonRow.gameObject.AddComponent<DialogueButtons>();

            Wire(runner, so =>
            {
                so.FindProperty("dialogueData").objectReferenceValue = dialogueData;
                so.FindProperty("storyState").objectReferenceValue = storyState;
                so.FindProperty("startOnAwake").boolValue = true;
                so.FindProperty("speakerText").objectReferenceValue = FindTmp(FindChild(dialogueBox, "NameText"));
                so.FindProperty("bodyText").objectReferenceValue = FindTmp(FindChild(dialogueBox, "LineText"));
                so.FindProperty("portraitImage").objectReferenceValue = FindChild(dialogueBox, "Portrait").GetComponent<Image>();
                so.FindProperty("choicesRoot").objectReferenceValue = choices;
                so.FindProperty("choiceButtonPrefab").objectReferenceValue = choicePrefab;
                so.FindProperty("history").objectReferenceValue = history;
            });

            Wire(history, so =>
            {
                so.FindProperty("panel").objectReferenceValue = historyPanel.gameObject;
                so.FindProperty("scrollRect").objectReferenceValue = historyPanel.GetComponentInChildren<ScrollRect>(true);
                so.FindProperty("historyText").objectReferenceValue = FindTmp(FindChild(historyPanel, "HistoryText"));
                so.FindProperty("closeButton").objectReferenceValue = FindButton(historyPanel, "CloseButton");
                so.FindProperty("toggleButton").objectReferenceValue = historyButton;
            });

            Wire(buttons, so =>
            {
                so.FindProperty("runner").objectReferenceValue = runner;
                so.FindProperty("history").objectReferenceValue = history;
                so.FindProperty("backButton").objectReferenceValue = backButton;
                so.FindProperty("historyButton").objectReferenceValue = historyButton;
                so.FindProperty("autoButton").objectReferenceValue = autoButton;
                so.FindProperty("backText").objectReferenceValue = FindTmp(backButton);
                so.FindProperty("historyText").objectReferenceValue = FindTmp(historyButton);
                so.FindProperty("autoText").objectReferenceValue = FindTmp(autoButton);
            });

            historyPanel.gameObject.SetActive(false);
            FinishScene(scene, Scene02Path);
        }

        static Scene BeginNewScene(string path)
        {
            EnsureFolder(DirOf(path));
            return EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
        }

        static void FinishScene(Scene scene, string path)
        {
            EditorSceneManager.MarkSceneDirty(scene);
            if (!EditorSceneManager.SaveScene(scene, path))
                Debug.LogError("Не удалось сохранить сцену: " + path);
            AssetDatabase.SaveAssets();
        }

        // ------------------------------------------------------------------
        // Общие объекты сцены
        // ------------------------------------------------------------------

        static void EnsureCamera()
        {
            var go = new GameObject("Main Camera");
            go.tag = "MainCamera";
            go.AddComponent<AudioListener>();
            var cam = go.AddComponent<Camera>();
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = Color.black;
            cam.orthographic = true;
            cam.orthographicSize = 5f;
            cam.nearClipPlane = 0.3f;
            cam.farClipPlane = 1000f;
            go.transform.position = new Vector3(0f, 0f, -10f);
            TryAddUrpCameraData(go);
        }

        static void TryAddUrpCameraData(GameObject cameraGo)
        {
            string[] typeNames =
            {
                "UnityEngine.Rendering.Universal.UniversalAdditionalCameraData, Unity.RenderPipeline.Universal",
                "UnityEngine.Rendering.Universal.UniversalAdditionalCameraData, Unity.RenderPipelines.Universal.Runtime"
            };
            foreach (string name in typeNames)
            {
                Type type = Type.GetType(name);
                if (type == null)
                    continue;
                if (cameraGo.GetComponent(type) == null)
                    cameraGo.AddComponent(type);
                return;
            }
        }

        static void EnsureEventSystem()
        {
            var go = new GameObject("EventSystem", typeof(EventSystem), typeof(StandaloneInputModule));
            // Both-режим: модуль нового Input System не добавляем, чтобы клики не срабатывали дважды.
            var inputSystemModule = go.GetComponent("InputSystemUIInputModule") as Behaviour;
            if (inputSystemModule != null)
                inputSystemModule.enabled = false;
        }

        static Canvas CreateCanvas()
        {
            var go = new GameObject("Canvas", typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
            int uiLayer = LayerMask.NameToLayer("UI");
            go.layer = uiLayer >= 0 ? uiLayer : 5;

            var canvas = go.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;

            var scaler = go.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(ReferenceWidth, ReferenceHeight);
            scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.MatchWidthOrHeight;
            scaler.matchWidthOrHeight = 0.5f;
            return canvas;
        }

        static RectTransform CreateForestBackground(Transform canvas)
        {
            RectTransform rt = CreateUi(canvas, "Background");
            StretchAll(rt, 0f, 0f, 0f, 0f);

            RenderTexture forestRt = EnsureForestRT();

            var raw = rt.gameObject.AddComponent<RawImage>();
            raw.color = Color.white;
            raw.texture = forestRt;
            raw.raycastTarget = false;

            var player = rt.gameObject.AddComponent<VideoPlayer>();
            player.source = VideoSource.VideoClip;
            player.playOnAwake = true;
            player.isLooping = true;
            player.waitForFirstFrame = true;
            player.renderMode = VideoRenderMode.RenderTexture;
            player.targetTexture = forestRt;
            player.audioOutputMode = VideoAudioOutputMode.None;
            player.aspectRatio = VideoAspectRatio.Stretch;

            var clip = AssetDatabase.LoadAssetAtPath<VideoClip>(VideoClipPath);
            if (clip != null)
                player.clip = clip;
            else
                s_Notes.Add("Нет клипа " + VideoClipPath + " — перетащи forest_awakening в Video Clip у Background.");

            return rt;
        }

        static RectTransform CreateEyelids(Transform canvas)
        {
            RectTransform rt = CreateUi(canvas, "Eyelids");
            StretchAll(rt, 0f, 0f, 0f, 0f);
            var graphic = rt.gameObject.AddComponent<EyelidGraphic>();
            graphic.color = Color.black;
            graphic.raycastTarget = false;
            graphic.Openness = 0f;
            return rt;
        }

        static RectTransform CreateSkipHint(Transform canvas)
        {
            // В прототипе: y = sh-10 на кадре 360p, цвет (210,215,225), тёмная плашка.
            // На 1080p это ×3: 30px от низа, кегль 24 (целое 3× сетки 8px у Press Start 2P).
            RectTransform root = CreateUi(canvas, "SkipHint");
            root.anchorMin = new Vector2(0.5f, 0f);
            root.anchorMax = new Vector2(0.5f, 0f);
            root.pivot = new Vector2(0.5f, 0f);
            root.anchoredPosition = new Vector2(0f, 30f);
            root.sizeDelta = new Vector2(720f, 48f);

            var plate = root.gameObject.AddComponent<Image>();
            plate.sprite = BuiltinSprite("UI/Skin/Background.psd");
            plate.type = Image.Type.Sliced;
            plate.color = new Color(8f / 255f, 8f / 255f, 10f / 255f, 180f / 255f);
            plate.raycastTarget = false;

            TextMeshProUGUI tmp = CreateTmp(root, "Text", CutsceneSkip.DefaultHint, 24, TextAlignmentOptions.Center);
            TMP_FontAsset pixel = EnsurePixelFont();
            if (pixel != null)
                tmp.font = pixel;
            tmp.color = new Color(210f / 255f, 215f / 255f, 225f / 255f, 1f);
            tmp.raycastTarget = false;
            StretchAll(tmp.rectTransform, 18f, 18f, 6f, 6f);
            return root;
        }

        static GameFlow CreateGameFlow(StoryState storyState)
        {
            var go = new GameObject("GameFlow");
            var flow = go.AddComponent<GameFlow>();
            Wire(flow, so =>
            {
                so.FindProperty("storyState").objectReferenceValue = storyState;
                so.FindProperty("cloneStoryStateOnPlay").boolValue = true;
                so.FindProperty("dontDestroyOnLoad").boolValue = true;
                SerializedProperty order = so.FindProperty("sceneOrder");
                order.arraySize = 3;
                order.GetArrayElementAtIndex(0).stringValue = Scene01Name;
                order.GetArrayElementAtIndex(1).stringValue = Scene02SwampName;
                order.GetArrayElementAtIndex(2).stringValue = Scene03DukeName;
            });
            return flow;
        }


        // ------------------------------------------------------------------
        // Диалог UI
        // ------------------------------------------------------------------

        static RectTransform CreateDialogueBox(Transform canvas)
        {
            RectTransform rt = CreateUi(canvas, "DialogueBox");
            var image = rt.gameObject.AddComponent<Image>();
            image.sprite = BuiltinSprite("UI/Skin/Background.psd");
            image.type = Image.Type.Sliced;
            image.color = new Color(0f, 0f, 0f, 0.72f);
            StretchBottom(rt, DialogueHeight, 0f);

            RectTransform portrait = CreateUi(rt, "Portrait");
            var portraitImage = portrait.gameObject.AddComponent<Image>();
            portraitImage.sprite = BuiltinSprite("UI/Skin/UISprite.psd");
            portraitImage.color = new Color(0.18f, 0.18f, 0.18f, 1f);
            SetAnchored(portrait, new Vector2(0f, 0f), new Vector2(0f, 1f), new Vector2(0f, 0.5f),
                new Vector2(20f, 64f), new Vector2(180f, -16f));

            TextMeshProUGUI nameText = CreateTmp(rt, "NameText", "Имя", 32, TextAlignmentOptions.BottomLeft);
            nameText.color = new Color(1f, 0.92f, 0.7f, 1f);
            SetAnchored(nameText.rectTransform, new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(0.5f, 1f),
                new Vector2(200f, -56f), new Vector2(-24f, -16f));

            TextMeshProUGUI lineText = CreateTmp(rt, "LineText", "", 30, TextAlignmentOptions.TopLeft);
            lineText.color = Color.white;
            EnableWrapping(lineText);
            SetAnchored(lineText.rectTransform, new Vector2(0f, 0f), new Vector2(1f, 1f), new Vector2(0.5f, 0.5f),
                new Vector2(200f, 64f), new Vector2(-24f, -64f));

            return rt;
        }

        static RectTransform CreateButtonRow(Transform canvas)
        {
            RectTransform rt = CreateUi(canvas, "ButtonRow");
            var image = rt.gameObject.AddComponent<Image>();
            image.sprite = BuiltinSprite("UI/Skin/Background.psd");
            image.type = Image.Type.Sliced;
            image.color = new Color(0f, 0f, 0f, 0.35f);
            image.raycastTarget = false;
            StretchBottom(rt, ButtonRowHeight, 8f);
            rt.sizeDelta = new Vector2(-32f, ButtonRowHeight);

            var layout = rt.gameObject.AddComponent<HorizontalLayoutGroup>();
            layout.padding = new RectOffset(16, 16, 6, 6);
            layout.spacing = 16f;
            layout.childAlignment = TextAnchor.MiddleCenter;
            layout.childForceExpandWidth = true;
            layout.childForceExpandHeight = true;
            layout.childControlWidth = true;
            layout.childControlHeight = true;

            CreateUiButton(rt, "BackButton", DialogueButtons.BackLabel);
            CreateUiButton(rt, "HistoryButton", DialogueButtons.HistoryLabel);
            CreateUiButton(rt, "AutoButton", DialogueButtons.AutoLabel);
            return rt;
        }

        static RectTransform CreateChoices(Transform canvas)
        {
            RectTransform rt = CreateUi(canvas, "Choices");
            StretchBottom(rt, 220f, 72f);
            rt.sizeDelta = new Vector2(-400f, 220f);

            var layout = rt.gameObject.AddComponent<VerticalLayoutGroup>();
            layout.padding = new RectOffset(8, 8, 8, 8);
            layout.spacing = 12f;
            layout.childAlignment = TextAnchor.MiddleCenter;
            layout.childForceExpandWidth = true;
            layout.childForceExpandHeight = false;
            layout.childControlWidth = true;
            layout.childControlHeight = true;
            return rt;
        }

        static RectTransform CreateHistoryPanel(Transform canvas)
        {
            RectTransform panel = CreateUi(canvas, "HistoryPanel");
            var panelImage = panel.gameObject.AddComponent<Image>();
            panelImage.sprite = BuiltinSprite("UI/Skin/Background.psd");
            panelImage.type = Image.Type.Sliced;
            panelImage.color = new Color(0.02f, 0.02f, 0.04f, 0.94f);
            StretchAll(panel, 240f, 240f, 100f, 100f);

            RectTransform closeRt = CreateUiButton(panel, "CloseButton", "Закрыть");
            SetAnchored(closeRt, new Vector2(1f, 1f), new Vector2(1f, 1f), new Vector2(1f, 1f),
                new Vector2(-176f, -64f), new Vector2(-16f, -16f));
            var closeLe = closeRt.gameObject.AddComponent<LayoutElement>();
            closeLe.ignoreLayout = true;

            RectTransform scrollGo = CreateUi(panel, "ScrollView");
            SetAnchored(scrollGo, Vector2.zero, Vector2.one, new Vector2(0.5f, 0.5f),
                new Vector2(24f, 24f), new Vector2(-24f, -80f));

            var scroll = scrollGo.gameObject.AddComponent<ScrollRect>();
            scroll.horizontal = false;
            scroll.vertical = true;
            scroll.movementType = ScrollRect.MovementType.Clamped;

            RectTransform viewport = CreateUi(scrollGo, "Viewport");
            StretchAll(viewport, 0f, 0f, 0f, 0f);
            viewport.gameObject.AddComponent<RectMask2D>();
            var viewportImage = viewport.gameObject.AddComponent<Image>();
            viewportImage.color = new Color(1f, 1f, 1f, 0.01f);
            viewportImage.raycastTarget = true;

            RectTransform content = CreateUi(viewport, "Content");
            content.anchorMin = new Vector2(0f, 1f);
            content.anchorMax = new Vector2(1f, 1f);
            content.pivot = new Vector2(0.5f, 1f);
            content.anchoredPosition = Vector2.zero;
            content.sizeDelta = new Vector2(0f, 0f);

            var vlg = content.gameObject.AddComponent<VerticalLayoutGroup>();
            vlg.padding = new RectOffset(16, 16, 8, 8);
            vlg.spacing = 8f;
            vlg.childAlignment = TextAnchor.UpperLeft;
            vlg.childForceExpandWidth = true;
            vlg.childForceExpandHeight = false;
            vlg.childControlWidth = true;
            vlg.childControlHeight = true;

            var fitter = content.gameObject.AddComponent<ContentSizeFitter>();
            fitter.horizontalFit = ContentSizeFitter.FitMode.Unconstrained;
            fitter.verticalFit = ContentSizeFitter.FitMode.PreferredSize;

            TextMeshProUGUI historyText = CreateTmp(content, "HistoryText", "", 26, TextAlignmentOptions.TopLeft);
            historyText.color = Color.white;
            EnableWrapping(historyText);
            var textFitter = historyText.gameObject.AddComponent<ContentSizeFitter>();
            textFitter.horizontalFit = ContentSizeFitter.FitMode.Unconstrained;
            textFitter.verticalFit = ContentSizeFitter.FitMode.PreferredSize;

            scroll.viewport = viewport;
            scroll.content = content;
            return panel;
        }

        static RectTransform CreateUiButton(Transform parent, string name, string label)
        {
            RectTransform rt = CreateUi(parent, name);
            var image = rt.gameObject.AddComponent<Image>();
            image.sprite = BuiltinSprite("UI/Skin/UISprite.psd");
            image.type = Image.Type.Sliced;
            image.color = new Color(0.16f, 0.16f, 0.18f, 0.95f);

            var button = rt.gameObject.AddComponent<Button>();
            button.targetGraphic = image;
            button.transition = Selectable.Transition.ColorTint;

            var le = rt.gameObject.AddComponent<LayoutElement>();
            le.minHeight = 44f;
            le.preferredHeight = 48f;
            le.flexibleWidth = 1f;

            TextMeshProUGUI tmp = CreateTmp(rt, "Text", label, 28, TextAlignmentOptions.Center);
            tmp.color = Color.white;
            tmp.raycastTarget = false;
            StretchAll(tmp.rectTransform, 8f, 8f, 0f, 0f);
            return rt;
        }

        // ------------------------------------------------------------------
        // Кадр пробуждения 480×360
        // ------------------------------------------------------------------

        static Camera CreateWakeCamera(RenderTexture target)
        {
            var go = new GameObject("WakeCamera");
            var cam = go.AddComponent<Camera>();
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = Color.black;
            cam.orthographic = true;
            cam.orthographicSize = 5f;
            cam.nearClipPlane = 0.3f;
            cam.farClipPlane = 1000f;
            cam.depth = -100f;
            cam.targetTexture = target;
            cam.allowHDR = false;
            cam.allowMSAA = false;
            go.transform.position = new Vector3(0f, 0f, -10f);
            TryAddUrpCameraData(go);
            return cam;
        }

        static Canvas CreateWakeCanvas(Camera wakeCam)
        {
            var go = new GameObject("WakeCanvas", typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler));
            int uiLayer = LayerMask.NameToLayer("UI");
            go.layer = uiLayer >= 0 ? uiLayer : 5;

            var canvas = go.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceCamera;
            canvas.worldCamera = wakeCam;
            canvas.planeDistance = 1f;
            canvas.pixelPerfect = true;

            var scaler = go.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ConstantPixelSize;
            scaler.scaleFactor = 1f;
            return canvas;
        }

        static Canvas CreateDisplayCanvas()
        {
            var go = new GameObject("ScreenCanvas", typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
            int uiLayer = LayerMask.NameToLayer("UI");
            go.layer = uiLayer >= 0 ? uiLayer : 5;

            var canvas = go.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;

            var scaler = go.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ConstantPixelSize;
            scaler.scaleFactor = 1f;
            return canvas;
        }

        static RenderTexture CreateContainedForest(
            Transform wakeCanvas,
            out float aspect,
            out RawImage forestImage,
            out Image fogImage,
            out VideoHideOnEnd videoEnd,
            out RectTransform forestSlot)
        {
            aspect = 1920f / 1072f;
            var clip = AssetDatabase.LoadAssetAtPath<VideoClip>(VideoClipPath);
            if (clip != null && clip.width > 0 && clip.height > 0)
                aspect = clip.width / (float)clip.height;
            else
                s_Notes.Add("Нет клипа " + VideoClipPath + " — перетащи forest_awakening в Video Clip у ForestImage.");

            // Кадр гифки вписывается в 480×360, как CutsceneCache.fitFrame, затем уже размывается.
            int dw = VirtualWidth;
            int dh = Mathf.Max(1, Mathf.RoundToInt(VirtualWidth / aspect));
            if (dh > VirtualHeight)
            {
                dh = VirtualHeight;
                dw = Mathf.Max(1, Mathf.RoundToInt(VirtualHeight * aspect));
            }

            RenderTexture forestRt = EnsureRenderTexture(
                ForestSourceRtPath, "ForestSourceRT", dw, dh, FilterMode.Bilinear, 0);

            forestSlot = CreateUi(wakeCanvas, "Forest");
            StretchAll(forestSlot, 0f, 0f, 0f, 0f);

            RectTransform imageRt = CreateUi(forestSlot, "ForestImage");
            StretchAll(imageRt, 0f, 0f, 0f, 0f);
            forestImage = imageRt.gameObject.AddComponent<RawImage>();
            forestImage.color = Color.white;
            forestImage.texture = forestRt;
            forestImage.raycastTarget = false;

            forestSlot.gameObject.AddComponent<RectMask2D>();

            var fitter = imageRt.gameObject.AddComponent<AspectRatioFitter>();
            fitter.aspectMode = AspectRatioFitter.AspectMode.EnvelopeParent;
            fitter.aspectRatio = aspect;

            var player = imageRt.gameObject.AddComponent<VideoPlayer>();
            player.source = VideoSource.VideoClip;
            player.playOnAwake = true;
            player.isLooping = false;
            player.playbackSpeed = WakeTimeline.VideoPlaybackSpeed;
            player.waitForFirstFrame = true;
            player.renderMode = VideoRenderMode.RenderTexture;
            player.targetTexture = forestRt;
            player.audioOutputMode = VideoAudioOutputMode.None;
            player.aspectRatio = VideoAspectRatio.Stretch;
            if (clip != null)
                player.clip = clip;
            videoEnd = imageRt.gameObject.AddComponent<VideoHideOnEnd>();

            RectTransform fogRt = CreateUi(imageRt, "Fog");
            StretchAll(fogRt, 0f, 0f, 0f, 0f);
            fogImage = fogRt.gameObject.AddComponent<Image>();
            fogImage.color = new Color(4f / 255f, 3f / 255f, 2f / 255f, 0f);
            fogImage.raycastTarget = false;

            return forestRt;
        }

        static RectTransform CreateCinematicBars(Transform canvas)
        {
            RectTransform root = CreateUi(canvas, "CinematicBars");
            StretchAll(root, 0f, 0f, 0f, 0f);

            RectTransform top = CreateUi(root, "TopBar");
            var topImage = top.gameObject.AddComponent<Image>();
            topImage.color = Color.black;
            topImage.raycastTarget = false;

            RectTransform bottom = CreateUi(root, "BottomBar");
            var bottomImage = bottom.gameObject.AddComponent<Image>();
            bottomImage.color = Color.black;
            bottomImage.raycastTarget = false;

            var bars = root.gameObject.AddComponent<CinematicBars>();
            Wire(bars, so =>
            {
                so.FindProperty("heightFraction").floatValue = CinematicBars.DefaultHeightFraction;
                so.FindProperty("topBar").objectReferenceValue = top;
                so.FindProperty("bottomBar").objectReferenceValue = bottom;
                so.FindProperty("topImage").objectReferenceValue = topImage;
                so.FindProperty("bottomImage").objectReferenceValue = bottomImage;
            });
            bars.Apply();
            return root;
        }

        static RectTransform CreateWakeSkipHint(Transform canvas, CinematicBars bars)
        {
            RectTransform root = CreateUi(canvas, "SkipHint");
            StretchAll(root, 0f, 0f, 0f, 0f);
            var group = root.gameObject.AddComponent<CanvasGroup>();
            group.alpha = SkipHintView.CompositeAlpha;
            group.blocksRaycasts = false;
            group.interactable = false;

            TextMeshProUGUI tmp = CreateTmp(root, "Text", CutsceneSkip.DefaultHint, 10, TextAlignmentOptions.Center);
            TMP_FontAsset hintFont = EnsureHintFont();
            if (hintFont != null)
                tmp.font = hintFont;
            tmp.color = new Color(210f / 255f, 215f / 255f, 225f / 255f, 1f);
            tmp.raycastTarget = false;
            tmp.fontSize = 10f;
#if UNITY_6000_0_OR_NEWER
            tmp.textWrappingMode = TextWrappingModes.NoWrap;
#else
            tmp.enableWordWrapping = false;
#endif
            tmp.overflowMode = TextOverflowModes.Overflow;

            var view = root.gameObject.AddComponent<SkipHintView>();
            Wire(view, so =>
            {
                so.FindProperty("label").objectReferenceValue = tmp;
                so.FindProperty("plate").objectReferenceValue = null;
                so.FindProperty("canvasGroup").objectReferenceValue = group;
                so.FindProperty("bars").objectReferenceValue = bars;
            });
            return root;
        }

        static RenderTexture EnsureRenderTexture(string path, string name, int width, int height, FilterMode filter, int depth)
        {
            EnsureFolder(DirOf(path));
            var existing = AssetDatabase.LoadAssetAtPath<RenderTexture>(path);
            if (existing != null)
            {
                if (existing.width != width || existing.height != height || existing.filterMode != filter)
                {
                    existing.Release();
                    existing.width = width;
                    existing.height = height;
                    existing.filterMode = filter;
                    existing.wrapMode = TextureWrapMode.Clamp;
                    existing.antiAliasing = 1;
                    existing.Create();
                    EditorUtility.SetDirty(existing);
                    s_Notes.Add("Обновлён Render Texture: " + path + " (" + width + "×" + height + ").");
                }
                return existing;
            }

            var rt = new RenderTexture(width, height, depth, RenderTextureFormat.ARGB32)
            {
                name = name,
                filterMode = filter,
                wrapMode = TextureWrapMode.Clamp,
                antiAliasing = 1,
                useMipMap = false,
                autoGenerateMips = false
            };
            rt.Create();
            AssetDatabase.CreateAsset(rt, path);
            s_Notes.Add("Создан Render Texture: " + path);
            return AssetDatabase.LoadAssetAtPath<RenderTexture>(path);
        }

        static TMP_FontAsset EnsureHintFont()
        {
            if (s_HintFont != null)
                return s_HintFont;

            var existing = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(MedievalFontAssetPath);
            if (existing != null)
            {
                s_HintFont = existing;
                return existing;
            }

            Font medieval = AssetDatabase.LoadAssetAtPath<Font>(MedievalTtfPath);
            if (medieval == null)
            {
                s_Notes.Add("Нет " + MedievalTtfPath + " — подсказка возьмёт запасной шрифт.");
                s_HintFont = EnsurePhilosopherFont() ?? s_Font ?? EnsurePixelFont();
                return s_HintFont;
            }

            TMP_FontAsset asset = CreateRasterFontAsset(
                medieval,
                MedievalFontAssetPath,
                "MedievalSharp Raster",
                10,
                "ABCDEFGHIJKLMNOPQRSTUVWXYZabcdefghijklmnopqrstuvwxyz0123456789-— .,!");
            if (asset == null)
            {
                s_Notes.Add("Не удалось создать TMP из MedievalSharp.");
                s_HintFont = EnsurePhilosopherFont() ?? s_Font ?? EnsurePixelFont();
                return s_HintFont;
            }

            TMP_FontAsset philosopher = EnsurePhilosopherFont();
            if (philosopher != null)
            {
                if (asset.fallbackFontAssetTable == null)
                    asset.fallbackFontAssetTable = new List<TMP_FontAsset>();
                if (!asset.fallbackFontAssetTable.Contains(philosopher))
                    asset.fallbackFontAssetTable.Add(philosopher);
                EditorUtility.SetDirty(asset);
                AssetDatabase.SaveAssets();
            }

            s_Notes.Add(
                "Подсказка: MedievalSharp 10 px (OFL) в кадре 360p. " +
                "В официальном файле Google Fonts нет кириллицы, поэтому русские буквы идут из Philosopher (тоже OFL, тот же запасной шрифт, что в прототипе).");
            s_HintFont = asset;
            return asset;
        }

        static TMP_FontAsset EnsurePhilosopherFont()
        {
            var existing = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(PhilosopherFontAssetPath);
            if (existing != null)
                return existing;

            Font ttf = AssetDatabase.LoadAssetAtPath<Font>(PhilosopherTtfPath);
            if (ttf == null)
            {
                s_Notes.Add("Нет " + PhilosopherTtfPath + " — кириллица в подсказке может пропасть.");
                return null;
            }

            const string cyrillic =
                "АБВГДЕЁЖЗИЙКЛМНОПРСТУФХЦЧШЩЪЫЬЭЮЯабвгдеёжзийклмнопрстуфхцчшщъыьэюя—- ";
            return CreateRasterFontAsset(
                ttf,
                PhilosopherFontAssetPath,
                "Philosopher Raster",
                10,
                CutsceneSkip.DefaultHint + cyrillic);
        }

        static TMP_FontAsset CreateRasterFontAsset(Font source, string path, string name, int samplingSize, string characters)
        {
            EnsureFolder(DirOf(path));
            TMP_FontAsset asset = TMP_FontAsset.CreateFontAsset(
                source,
                samplingSize,
                1,
                GlyphRenderMode.RASTER,
                512,
                512,
                AtlasPopulationMode.Dynamic,
                true);
            if (asset == null)
                return null;

            asset.name = name;
            AssetDatabase.CreateAsset(asset, path);
            AttachFontSubAssets(asset);
            ApplyPointFilter(asset);

            if (!string.IsNullOrEmpty(characters))
            {
                string missing;
                asset.TryAddCharacters(characters, out missing);
                ApplyPointFilter(asset);
            }

            EditorUtility.SetDirty(asset);
            AssetDatabase.SaveAssets();
            s_Notes.Add("Создан растровый TMP-шрифт: " + path);
            return AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(path);
        }

        static void AttachFontSubAssets(TMP_FontAsset asset)
        {
            if (asset.material != null && string.IsNullOrEmpty(AssetDatabase.GetAssetPath(asset.material)))
            {
                asset.material.name = asset.name + " Material";
                AssetDatabase.AddObjectToAsset(asset.material, asset);
            }

            if (asset.atlasTextures == null)
                return;
            for (int i = 0; i < asset.atlasTextures.Length; i++)
            {
                Texture tex = asset.atlasTextures[i];
                if (tex != null && string.IsNullOrEmpty(AssetDatabase.GetAssetPath(tex)))
                {
                    tex.name = asset.name + " Atlas";
                    AssetDatabase.AddObjectToAsset(tex, asset);
                }
            }
        }

        static void ApplyPointFilter(TMP_FontAsset asset)
        {
            if (asset == null)
                return;
            if (asset.atlasTextures != null)
            {
                for (int i = 0; i < asset.atlasTextures.Length; i++)
                {
                    Texture tex = asset.atlasTextures[i];
                    if (tex == null)
                        continue;
                    tex.filterMode = FilterMode.Point;
                    tex.wrapMode = TextureWrapMode.Clamp;
                    EditorUtility.SetDirty(tex);
                }
            }

            if (asset.material != null && asset.material.mainTexture != null)
            {
                asset.material.mainTexture.filterMode = FilterMode.Point;
                asset.material.mainTexture.wrapMode = TextureWrapMode.Clamp;
            }
        }

                // ------------------------------------------------------------------
        // Ассеты
        // ------------------------------------------------------------------

        static RenderTexture EnsureForestRT()
        {
            var existing = AssetDatabase.LoadAssetAtPath<RenderTexture>(RenderTexturePath);
            if (existing == null)
            {
                string[] guids = AssetDatabase.FindAssets("ForestRT t:RenderTexture");
                foreach (string guid in guids)
                {
                    existing = AssetDatabase.LoadAssetAtPath<RenderTexture>(AssetDatabase.GUIDToAssetPath(guid));
                    if (existing != null)
                        break;
                }
            }

            if (existing != null)
            {
                if (existing.width != 1920 || existing.height != 1072)
                {
                    existing.Release();
                    existing.width = 1920;
                    existing.height = 1072;
                    existing.Create();
                    EditorUtility.SetDirty(existing);
                }
                return existing;
            }

            EnsureFolder("Assets/Art");
            var rt = new RenderTexture(1920, 1072, 0, RenderTextureFormat.ARGB32)
            {
                name = "ForestRT",
                filterMode = FilterMode.Bilinear,
                wrapMode = TextureWrapMode.Clamp,
                antiAliasing = 1
            };
            AssetDatabase.CreateAsset(rt, RenderTexturePath);
            s_Notes.Add("Создан Render Texture: " + RenderTexturePath);
            return AssetDatabase.LoadAssetAtPath<RenderTexture>(RenderTexturePath);
        }

        static TMP_FontAsset EnsureCyrillicFont()
        {
            var byPath = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(FontAssetPath);
            if (byPath != null)
                return byPath;

            string[] guids = AssetDatabase.FindAssets("t:TMP_FontAsset");
            foreach (string guid in guids)
            {
                string path = AssetDatabase.GUIDToAssetPath(guid);
                var font = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(path);
                if (font != null && font.name == "arial SDF")
                    return font;
            }

            Font ttf = AssetDatabase.LoadAssetAtPath<Font>(FontTtfPath);
            if (ttf == null)
            {
                string[] ttfGuids = AssetDatabase.FindAssets("arial t:Font");
                foreach (string guid in ttfGuids)
                {
                    string path = AssetDatabase.GUIDToAssetPath(guid);
                    if (Path.GetFileName(path).Equals("arial.ttf", StringComparison.OrdinalIgnoreCase))
                    {
                        ttf = AssetDatabase.LoadAssetAtPath<Font>(path);
                        break;
                    }
                }
            }

            if (ttf != null)
            {
                TMP_FontAsset created = CreateDynamicFontAsset(ttf, FontAssetPath);
                if (created != null)
                {
                    s_Notes.Add("Создан TMP-шрифт с кириллицей: " + FontAssetPath);
                    return created;
                }
            }

            // Запасной вариант: любой уже импортированный шрифт с кириллицей.
            foreach (string guid in guids)
            {
                var font = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(AssetDatabase.GUIDToAssetPath(guid));
                if (font != null && FontHasCyrillic(font))
                {
                    s_Notes.Add("arial.ttf не найден, для текста взят: " + font.name);
                    return font;
                }
            }

            s_Notes.Add(
                "Нет Assets/Art/Fonts/arial.ttf и нет TMP-шрифта с кириллицей. " +
                "Положи arial.ttf в Assets/Art/Fonts и снова вызови Karkas/Create Both Scenes, " +
                "иначе русский текст может показать квадратики.");
            return null;
        }

        static TMP_FontAsset CreateDynamicFontAsset(Font source, string path)
        {
            EnsureFolder(DirOf(path));
            TMP_FontAsset asset = TMP_FontAsset.CreateFontAsset(source);
            if (asset == null)
            {
                s_Notes.Add("TMP_FontAsset.CreateFontAsset вернул null.");
                return null;
            }

            asset.name = "arial SDF";
            AssetDatabase.CreateAsset(asset, path);

            if (asset.material != null && string.IsNullOrEmpty(AssetDatabase.GetAssetPath(asset.material)))
            {
                asset.material.name = asset.name + " Material";
                AssetDatabase.AddObjectToAsset(asset.material, asset);
            }

            if (asset.atlasTextures != null)
            {
                for (int i = 0; i < asset.atlasTextures.Length; i++)
                {
                    Texture tex = asset.atlasTextures[i];
                    if (tex != null && string.IsNullOrEmpty(AssetDatabase.GetAssetPath(tex)))
                    {
                        tex.name = asset.name + " Atlas";
                        AssetDatabase.AddObjectToAsset(tex, asset);
                    }
                }
            }

            EditorUtility.SetDirty(asset);
            AssetDatabase.SaveAssets();
            return AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(path);
        }

        static bool FontHasCyrillic(TMP_FontAsset font)
        {
            try
            {
                return font.HasCharacter('Ж');
            }
            catch
            {
                return false;
            }
        }

        static TMP_FontAsset EnsurePixelFont()
        {
            if (s_PixelFont != null)
                return s_PixelFont;

            var existing = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(PixelFontAssetPath);
            if (existing != null)
            {
                s_PixelFont = existing;
                return existing;
            }

            Font ttf = AssetDatabase.LoadAssetAtPath<Font>(PixelFontTtfPath);
            if (ttf == null)
            {
                s_Notes.Add("Нет " + PixelFontTtfPath + " — подсказка пропуска будет обычным шрифтом.");
                return s_Font;
            }

            EnsureFolder(DirOf(PixelFontAssetPath));
            TMP_FontAsset asset = TMP_FontAsset.CreateFontAsset(
                ttf,
                16,
                1,
                GlyphRenderMode.RASTER,
                512,
                512,
                AtlasPopulationMode.Dynamic,
                true);
            if (asset == null)
            {
                s_Notes.Add("Не удалось создать растровый TMP из Press Start 2P.");
                return s_Font;
            }

            asset.name = "PressStart2P Raster";
            AssetDatabase.CreateAsset(asset, PixelFontAssetPath);
            if (asset.material != null && string.IsNullOrEmpty(AssetDatabase.GetAssetPath(asset.material)))
            {
                asset.material.name = asset.name + " Material";
                AssetDatabase.AddObjectToAsset(asset.material, asset);
            }

            if (asset.atlasTextures != null)
            {
                for (int i = 0; i < asset.atlasTextures.Length; i++)
                {
                    Texture tex = asset.atlasTextures[i];
                    if (tex == null)
                        continue;
                    tex.filterMode = FilterMode.Point;
                    tex.wrapMode = TextureWrapMode.Clamp;
                    if (string.IsNullOrEmpty(AssetDatabase.GetAssetPath(tex)))
                    {
                        tex.name = asset.name + " Atlas";
                        AssetDatabase.AddObjectToAsset(tex, asset);
                    }
                    else
                    {
                        EditorUtility.SetDirty(tex);
                    }
                }
            }

            EditorUtility.SetDirty(asset);
            AssetDatabase.SaveAssets();
            s_PixelFont = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(PixelFontAssetPath);
            s_Notes.Add("Создан пиксельный TMP-шрифт: " + PixelFontAssetPath + " (Press Start 2P, SIL OFL 1.1).");
            return s_PixelFont;
        }

        static Material EnsureBlurMaterial()
        {
            var existing = AssetDatabase.LoadAssetAtPath<Material>(BlurMaterialPath);
            if (existing != null)
                return existing;

            Shader shader = Shader.Find(BlurShaderName);
            if (shader == null)
            {
                s_Notes.Add("Шейдер " + BlurShaderName + " не найден. Дождись компиляции и снова вызови меню.");
                return null;
            }

            EnsureFolder(DirOf(BlurMaterialPath));
            var mat = new Material(shader);
            mat.name = "ForestBlur";
            AssetDatabase.CreateAsset(mat, BlurMaterialPath);
            s_Notes.Add("Создан материал размытия: " + BlurMaterialPath);
            return AssetDatabase.LoadAssetAtPath<Material>(BlurMaterialPath);
        }

        static Button EnsureChoicePrefab()
        {
            EnsureFolder("Assets/Prefabs");
            var existing = AssetDatabase.LoadAssetAtPath<GameObject>(ChoicePrefabPath);
            if (existing != null)
            {
                var button = existing.GetComponent<Button>();
                if (button != null)
                    return button;
            }

            GameObject temp = new GameObject("ChoiceButton", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image), typeof(Button), typeof(LayoutElement));
            var image = temp.GetComponent<Image>();
            image.sprite = BuiltinSprite("UI/Skin/UISprite.psd");
            image.type = Image.Type.Sliced;
            image.color = new Color(0.12f, 0.12f, 0.16f, 0.92f);
            temp.GetComponent<Button>().targetGraphic = image;

            var le = temp.GetComponent<LayoutElement>();
            le.minHeight = 48f;
            le.preferredHeight = 56f;
            le.flexibleWidth = 1f;
            temp.GetComponent<RectTransform>().sizeDelta = new Vector2(800f, 56f);

            TextMeshProUGUI tmp = CreateTmp(temp.transform, "Text", "Выбор", 28, TextAlignmentOptions.Center);
            tmp.color = Color.white;
            tmp.raycastTarget = false;
            StretchAll(tmp.rectTransform, 16f, 16f, 0f, 0f);

            GameObject prefab = PrefabUtility.SaveAsPrefabAsset(temp, ChoicePrefabPath);
            UnityEngine.Object.DestroyImmediate(temp);
            s_Notes.Add("Создан префаб кнопки выбора: " + ChoicePrefabPath);
            return prefab.GetComponent<Button>();
        }

        static DialogueData EnsureDialogueData()
        {
            EnsureFolder("Assets/Data/Dialogues");
            var data = AssetDatabase.LoadAssetAtPath<DialogueData>(DialogueAssetPath);
            if (data == null)
            {
                data = ScriptableObject.CreateInstance<DialogueData>();
                AssetDatabase.CreateAsset(data, DialogueAssetPath);
                s_Notes.Add("Создан ассет диалога: " + DialogueAssetPath);
            }

            if (data.lines == null || data.lines.Count == 0)
            {
                data.lines = new List<DialogueLine>
                {
                    new DialogueLine { speaker = "Философ", text = "[заглушка] Первая реплика после пробуждения." },
                    new DialogueLine { speaker = "", text = "[заглушка] Ответ." },
                    new DialogueLine
                    {
                        speaker = "Философ",
                        text = "[заглушка] Реплика с выбором.",
                        choices = new List<DialogueChoice>
                        {
                            new DialogueChoice { text = "[заглушка] Выбор А", effect = ChoiceEffect.Neutral, nextLineIndex = -1 },
                            new DialogueChoice { text = "[заглушка] Выбор Б", effect = ChoiceEffect.Merciful, nextLineIndex = -1 }
                        }
                    }
                };
                EditorUtility.SetDirty(data);
            }

            return data;
        }

        static StoryState EnsureStoryState()
        {
            EnsureFolder("Assets/Data/Dialogues");
            var state = AssetDatabase.LoadAssetAtPath<StoryState>(StoryStateAssetPath);
            if (state != null)
                return state;
            state = ScriptableObject.CreateInstance<StoryState>();
            AssetDatabase.CreateAsset(state, StoryStateAssetPath);
            s_Notes.Add("Создан ассет Story State: " + StoryStateAssetPath);
            return state;
        }

        // ------------------------------------------------------------------
        // Build Settings и утилиты
        // ------------------------------------------------------------------

        static void SetMainBuildSettings(params string[] paths)
        {
            var incoming = new HashSet<string>(paths);
            var list = new List<EditorBuildSettingsScene>();
            foreach (string path in paths)
                list.Add(new EditorBuildSettingsScene(path, true));
            foreach (EditorBuildSettingsScene scene in EditorBuildSettings.scenes)
            {
                if (incoming.Contains(scene.path))
                    continue;
                bool enabled = scene.enabled;
                if (scene.path == Scene02Path)
                    enabled = false;
                list.Add(new EditorBuildSettingsScene(scene.path, enabled));
            }

            EditorBuildSettings.scenes = list.ToArray();
        }

        static void AddToBuildSettingsFirst(params string[] paths)
        {
            var kept = new List<EditorBuildSettingsScene>();
            var incoming = new HashSet<string>(paths);
            foreach (EditorBuildSettingsScene scene in EditorBuildSettings.scenes)
            {
                if (!incoming.Contains(scene.path))
                    kept.Add(scene);
            }

            var list = new List<EditorBuildSettingsScene>();
            foreach (string path in paths)
                list.Add(new EditorBuildSettingsScene(path, true));
            list.AddRange(kept);
            EditorBuildSettings.scenes = list.ToArray();
        }

        static void TryAddToBuildSettings(string path)
        {
            var list = new List<EditorBuildSettingsScene>(EditorBuildSettings.scenes);
            foreach (EditorBuildSettingsScene scene in list)
            {
                if (scene.path == path)
                    return;
            }

            list.Add(new EditorBuildSettingsScene(path, true));
            EditorBuildSettings.scenes = list.ToArray();
        }

        static void Wire(UnityEngine.Object target, Action<SerializedObject> fill)
        {
            var so = new SerializedObject(target);
            fill(so);
            so.ApplyModifiedProperties();
            EditorUtility.SetDirty(target);
        }

        static RectTransform CreateUi(Transform parent, string name)
        {
            var go = new GameObject(name, typeof(RectTransform));
            go.layer = parent.gameObject.layer;
            go.transform.SetParent(parent, false);
            return go.GetComponent<RectTransform>();
        }

        static TextMeshProUGUI CreateTmp(Transform parent, string name, string text, float fontSize, TextAlignmentOptions alignment)
        {
            RectTransform rt = CreateUi(parent, name);
            var tmp = rt.gameObject.AddComponent<TextMeshProUGUI>();
            if (s_Font != null)
                tmp.font = s_Font;
            tmp.text = text;
            tmp.fontSize = fontSize;
            tmp.alignment = alignment;
            tmp.color = Color.white;
            return tmp;
        }

        static RectTransform FindChild(Transform parent, string name)
        {
            if (parent == null)
                return null;
            for (int i = 0; i < parent.childCount; i++)
            {
                Transform child = parent.GetChild(i);
                if (child.name == name)
                    return child as RectTransform;
                RectTransform nested = FindChild(child, name);
                if (nested != null)
                    return nested;
            }

            return null;
        }

        static Button FindButton(RectTransform root, string name)
        {
            RectTransform child = FindChild(root, name);
            return child != null ? child.GetComponent<Button>() : null;
        }

        static TMP_Text FindTmp(Component component)
        {
            return component != null ? component.GetComponentInChildren<TMP_Text>(true) : null;
        }

        static void StretchAll(RectTransform rt, float left, float right, float top, float bottom)
        {
            rt.localScale = Vector3.one;
            rt.localRotation = Quaternion.identity;
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.one;
            rt.pivot = new Vector2(0.5f, 0.5f);
            rt.offsetMin = new Vector2(left, bottom);
            rt.offsetMax = new Vector2(-right, -top);
        }

        static void StretchBottom(RectTransform rt, float height, float bottom)
        {
            rt.localScale = Vector3.one;
            rt.localRotation = Quaternion.identity;
            rt.anchorMin = new Vector2(0f, 0f);
            rt.anchorMax = new Vector2(1f, 0f);
            rt.pivot = new Vector2(0.5f, 0f);
            rt.anchoredPosition = new Vector2(0f, bottom);
            rt.sizeDelta = new Vector2(0f, height);
        }

        static void SetAnchored(RectTransform rt, Vector2 anchorMin, Vector2 anchorMax, Vector2 pivot, Vector2 offsetMin, Vector2 offsetMax)
        {
            rt.localScale = Vector3.one;
            rt.localRotation = Quaternion.identity;
            rt.anchorMin = anchorMin;
            rt.anchorMax = anchorMax;
            rt.pivot = pivot;
            rt.offsetMin = offsetMin;
            rt.offsetMax = offsetMax;
        }

        static void EnableWrapping(TMP_Text tmp)
        {
#if UNITY_6000_0_OR_NEWER
            tmp.textWrappingMode = TextWrappingModes.Normal;
#else
            tmp.enableWordWrapping = true;
#endif
            tmp.overflowMode = TextOverflowModes.Overflow;
        }

        static Sprite BuiltinSprite(string path)
        {
            return AssetDatabase.GetBuiltinExtraResource<Sprite>(path);
        }

        static void EnsureFolder(string path)
        {
            if (string.IsNullOrEmpty(path) || path == "Assets" || AssetDatabase.IsValidFolder(path))
                return;
            string parent = DirOf(path);
            EnsureFolder(parent);
            AssetDatabase.CreateFolder(parent, Path.GetFileName(path));
        }

        static string DirOf(string path)
        {
            return Path.GetDirectoryName(path)?.Replace('\\', '/') ?? "Assets";
        }

        static void LogDone(string headline)
        {
            Debug.Log(headline + "\n" + string.Join("\n", s_Notes));
        }
    }
}
