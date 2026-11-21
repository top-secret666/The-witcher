using System.Collections.Generic;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;
using TMPro;
using Karkas.Awakening;
using Karkas.Core;
using Karkas.Dialogue;
using Karkas.UI;
using Karkas.World;

namespace Karkas.Editor
{
    public static partial class SceneBuilder
    {
        const string WorldRtPath = "Assets/Art/WorldRT.renderTexture";

        [MenuItem("Karkas/Create Scene 02_Swamp", false, 4)]
        public static void CreateSwampSceneMenu()
        {
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())
                return;
            s_Notes.Clear();
            s_Font = EnsureCyrillicFont();
            CreateSwampScene();
            TryAddToBuildSettings(Scene02SwampPath);
            LogDone("Сцена болота сохранена: " + Scene02SwampPath);
        }

        [MenuItem("Karkas/Create Scene 03_Duke", false, 5)]
        public static void CreateDukeSceneMenu()
        {
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())
                return;
            s_Notes.Clear();
            s_Font = EnsureCyrillicFont();
            CreateDukeScene();
            TryAddToBuildSettings(Scene03DukePath);
            LogDone("Сцена Герцога сохранена: " + Scene03DukePath);
        }

        static void CreateSwampScene()
        {
            var scene = BeginNewScene(Scene02SwampPath);
            EnsureEventSystem();

            StoryState storyState = EnsureStoryState();
            CreateGameFlow(storyState);
            DialogueData dialogue = EnsurePhilosopherSwampDialogue();
            DialogueStyle style = EnsurePhilosopherStyle();
            RenderTexture worldRt = EnsureWorldRT();

            Transform world = NewObject("World").transform;

            AddFloor(world, "ART_SwampFloor", new Color(0.16f, 0.18f, 0.10f, 1f), new Vector3(0f, 0f, 15f), new Vector2(80f, 120f));
            AddWalkableFloor(world, new Vector3(0f, -0.2f, 20f), new Vector2(90f, 140f));
            AddBackdrop(world, "ART_SwampBackdrop", new Color(0.10f, 0.14f, 0.11f, 1f),
                new Vector3(0f, 6f, 48f), new Vector2(80f, 16f));
            AddSwampTrees(world);

            Transform monster = AddBillboard(world, "ART_Monster", PlaceholderShape.Oval,
                new Color(0.28f, 0.08f, 0.06f, 1f),
                new Vector3(-1.7f, 0.55f, 5.2f), new Vector2(2.4f, 1.15f), 20);
            AddWorldLabel(ArtVisual(monster), "Label", "убитое чудище", new Vector3(0f, 0.9f, 0f), 2.2f);
            AddWorldBox(monster.gameObject, new Vector3(2.2f, 1.0f, 0.6f));

            Transform puddle = AddGroundDecal(world, "ART_Puddle", PlaceholderShape.Oval,
                new Color(0.08f, 0.13f, 0.16f, 1f),
                new Vector3(0.2f, 0.02f, 11f), new Vector2(2.8f, 1.6f), 5);
            AddWorldLabel(puddle, "Label", "лужа", new Vector3(0f, 0.9f, 0f), 1.8f);
            var puddleInteract = puddle.gameObject.AddComponent<Interactable>();
            AddWorldBox(puddle.gameObject, new Vector3(2.6f, 0.4f, 1.6f), isTrigger: true, onSelf: false);

            Transform fire = AddBillboard(world, "ART_Campfire", PlaceholderShape.Rect,
                new Color(0.55f, 0.22f, 0.08f, 1f),
                new Vector3(0.9f, 0.45f, 26.5f), new Vector2(0.8f, 0.9f), 21);
            AddPlaceholder(ArtVisual(fire), "ART_Flame", PlaceholderShape.Oval,
                new Color(0.95f, 0.7f, 0.2f, 1f),
                new Vector3(0f, 0.7f, 0f), new Vector2(0.6f, 0.9f), 22);
            AddWorldLabel(ArtVisual(fire), "Label", "костёр", new Vector3(0f, 1.4f, 0f), 2.0f);
            AddWorldBox(fire.gameObject, new Vector3(0.8f, 1.0f, 0.8f));

            Transform philosopher = AddBillboard(world, "ART_Philosopher", PlaceholderShape.Rect,
                new Color(0.32f, 0.25f, 0.18f, 1f),
                new Vector3(-0.7f, 0.9f, 27.6f), new Vector2(0.8f, 1.8f), 23);
            AddPlaceholder(ArtVisual(philosopher), "ART_PhilosopherHead", PlaceholderShape.Oval,
                new Color(0.72f, 0.62f, 0.5f, 1f),
                new Vector3(0f, 1.05f, 0f), new Vector2(0.62f, 0.72f), 24);
            AddWorldLabel(ArtVisual(philosopher), "Label", "Философ", new Vector3(0f, 1.5f, 0f), 2.2f);
            AddWorldBox(philosopher.gameObject, new Vector3(0.8f, 1.8f, 0.6f));
            var philosInteract = philosopher.gameObject.AddComponent<Interactable>();
            var npc = philosopher.gameObject.AddComponent<NpcDialogue>();

            Transform gate = NewObject("Gate", world).transform;
            gate.position = new Vector3(0f, 0f, 39.5f);
            Transform gateClosed = AddBillboard(gate, "ART_GateClosed", PlaceholderShape.Rect,
                new Color(0.08f, 0.08f, 0.07f, 1f),
                new Vector3(0f, 1.5f, 0f), new Vector2(3.2f, 3.0f), 25);
            AddWorldBox(gateClosed.gameObject, new Vector3(3.2f, 3.0f, 0.6f));
            Transform gateOpen = AddGroundDecal(gate, "ART_GateOpen", PlaceholderShape.Rect,
                new Color(0.16f, 0.18f, 0.12f, 0.8f),
                new Vector3(0f, 0.03f, 1.2f), new Vector2(2.4f, 3.0f), 6);
            gateOpen.gameObject.SetActive(false);
            AddWorldLabel(gate, "Label", "выход", new Vector3(0f, 3.2f, 0f), 2.2f);
            var gateInteract = gate.gameObject.AddComponent<Interactable>();
            var exitGate = gate.gameObject.AddComponent<SceneExitGate>();

            AddInvisibleWalls(world, 18f, 46f);

            FirstPersonController player = CreateFpsPlayer(
                world, new Vector3(0f, 0.05f, 2.2f), 0f, startsLying: true, worldRt,
                new Color(0.07f, 0.09f, 0.06f, 1f));
            CreateWorldPresentation(worldRt);

            Canvas canvas = CreateCanvas();
            canvas.name = "WorldCanvas";
            canvas.sortingOrder = 20;
            WorldHud hud = CreateWorldHud(canvas.transform, includeIntro: true, includePuddle: true, includeEnd: false);
            AddCrosshair(canvas.transform);

            var puddleView = puddle.gameObject.AddComponent<PuddleReflection>();
            Wire(puddleInteract, so =>
            {
                so.FindProperty("prompt").stringValue = "E — посмотреть в лужу";
                so.FindProperty("radius").floatValue = 2.4f;
                so.FindProperty("requireStanding").boolValue = true;
            });
            Wire(puddleView, so =>
            {
                so.FindProperty("interactable").objectReferenceValue = puddleInteract;
                so.FindProperty("overlayRoot").objectReferenceValue = hud.puddleOverlay;
                so.FindProperty("flagOnLook").stringValue = StoryFlags.LookedInPuddle;
            });

            DialogueStyleApplier applier;
            DialogueRunner runner = CreateWorldDialogueUi(hud.dialogueRoot.transform, storyState, dialogue, style, out applier);

            Wire(philosInteract, so =>
            {
                so.FindProperty("prompt").stringValue = "E — поговорить";
                so.FindProperty("radius").floatValue = 2.8f;
                so.FindProperty("requireStanding").boolValue = true;
            });
            Wire(npc, so =>
            {
                so.FindProperty("interactable").objectReferenceValue = philosInteract;
                so.FindProperty("runner").objectReferenceValue = runner;
                so.FindProperty("dialogue").objectReferenceValue = dialogue;
                so.FindProperty("style").objectReferenceValue = style;
                so.FindProperty("applier").objectReferenceValue = applier;
                so.FindProperty("dialogueUiRoot").objectReferenceValue = hud.dialogueRoot;
                so.FindProperty("flagOnComplete").stringValue = StoryFlags.TalkedToPhilosopher;
                so.FindProperty("gateToUnlock").objectReferenceValue = exitGate;
                so.FindProperty("onlyOnce").boolValue = true;
            });

            Wire(gateInteract, so =>
            {
                so.FindProperty("prompt").stringValue = "E — идти к Герцогу";
                so.FindProperty("lockedPrompt").stringValue = "Сначала поговори с философом";
                so.FindProperty("radius").floatValue = 3.0f;
                so.FindProperty("requireStanding").boolValue = true;
                so.FindProperty("locked").boolValue = true;
            });
            Wire(exitGate, so =>
            {
                so.FindProperty("interactable").objectReferenceValue = gateInteract;
                so.FindProperty("closedArt").objectReferenceValue = gateClosed.gameObject;
                so.FindProperty("openArt").objectReferenceValue = gateOpen.gameObject;
                so.FindProperty("requiredFlag").stringValue = StoryFlags.TalkedToPhilosopher;
            });

            WireWorldSystems(canvas.transform, player, hud, includeEnd: false);
            hud.dialogueRoot.SetActive(false);
            FinishScene(scene, Scene02SwampPath);
            s_Notes.Add("02_Swamp: вид от первого лица, 2D-спрайты в мире. Лужа, философ, выход к Герцогу.");
        }

        static void CreateDukeScene()
        {
            var scene = BeginNewScene(Scene03DukePath);
            EnsureEventSystem();

            StoryState storyState = EnsureStoryState();
            CreateGameFlow(storyState);
            DialogueData dialogue = EnsureDukeDialogue();
            DialogueStyle style = EnsureDukeStyle();
            RenderTexture worldRt = EnsureWorldRT();

            Transform world = NewObject("World").transform;
            AddFloor(world, "ART_DukeFloor", new Color(0.20f, 0.14f, 0.09f, 1f), new Vector3(0f, 0f, 4f), new Vector2(40f, 50f));
            AddWalkableFloor(world, new Vector3(0f, -0.2f, 8f), new Vector2(50f, 70f));
            AddBackdrop(world, "ART_DukeBG", new Color(0.14f, 0.10f, 0.07f, 1f),
                new Vector3(0f, 3.2f, 14.5f), new Vector2(18f, 8f));
            AddWall(world, "ART_StallLeft", new Color(0.26f, 0.17f, 0.10f, 1f),
                new Vector3(-4.2f, 2.2f, 8f), new Vector2(8f, 4.5f), 90f);
            AddWall(world, "ART_StallRight", new Color(0.24f, 0.16f, 0.09f, 1f),
                new Vector3(4.2f, 2.2f, 8f), new Vector2(8f, 4.5f), -90f);

            Transform stall = AddBillboard(world, "ART_Stall", PlaceholderShape.Rect,
                new Color(0.28f, 0.18f, 0.10f, 1f),
                new Vector3(1.6f, 1.6f, 10.4f), new Vector2(3.4f, 3.2f), 20);
            AddWorldLabel(ArtVisual(stall), "Label", "палатка Герцога", new Vector3(0f, 1.9f, 0f), 2.2f);

            Transform table = AddGroundDecal(world, "ART_Table", PlaceholderShape.Rect,
                new Color(0.3f, 0.2f, 0.12f, 1f),
                new Vector3(0.3f, 0.04f, 8.6f), new Vector2(1.8f, 1.0f), 8);
            AddWorldBox(table.gameObject, new Vector3(1.8f, 0.5f, 1.0f), onSelf: false);

            Transform duke = AddBillboard(world, "ART_Duke", PlaceholderShape.Rect,
                new Color(0.42f, 0.3f, 0.16f, 1f),
                new Vector3(0f, 1.0f, 9.4f), new Vector2(0.85f, 2.0f), 23);
            AddPlaceholder(ArtVisual(duke), "ART_DukeHead", PlaceholderShape.Oval,
                new Color(0.82f, 0.7f, 0.54f, 1f),
                new Vector3(0f, 1.15f, 0f), new Vector2(0.66f, 0.74f), 24);
            AddWorldLabel(ArtVisual(duke), "Label", "Герцог", new Vector3(0f, 1.7f, 0f), 2.2f);
            AddWorldBox(duke.gameObject, new Vector3(0.9f, 2.0f, 0.6f));
            var dukeInteract = duke.gameObject.AddComponent<Interactable>();
            var npc = duke.gameObject.AddComponent<NpcDialogue>();

            AddInvisibleWalls(world, 8f, 16f);

            FirstPersonController player = CreateFpsPlayer(
                world, new Vector3(0f, 0.05f, 2.0f), 0f, startsLying: false, worldRt,
                new Color(0.09f, 0.07f, 0.05f, 1f));
            CreateWorldPresentation(worldRt);

            Canvas canvas = CreateCanvas();
            canvas.name = "WorldCanvas";
            canvas.sortingOrder = 20;
            WorldHud hud = CreateWorldHud(canvas.transform, includeIntro: false, includePuddle: false, includeEnd: true);
            AddCrosshair(canvas.transform);

            DialogueStyleApplier applier;
            DialogueRunner runner = CreateWorldDialogueUi(hud.dialogueRoot.transform, storyState, dialogue, style, out applier);

            var reward = NewObject("DukeReward").AddComponent<DukeReward>();

            Wire(dukeInteract, so =>
            {
                so.FindProperty("prompt").stringValue = "E — поговорить";
                so.FindProperty("radius").floatValue = 3.0f;
                so.FindProperty("requireStanding").boolValue = true;
            });
            Wire(npc, so =>
            {
                so.FindProperty("interactable").objectReferenceValue = dukeInteract;
                so.FindProperty("runner").objectReferenceValue = runner;
                so.FindProperty("dialogue").objectReferenceValue = dialogue;
                so.FindProperty("style").objectReferenceValue = style;
                so.FindProperty("applier").objectReferenceValue = applier;
                so.FindProperty("dialogueUiRoot").objectReferenceValue = hud.dialogueRoot;
                so.FindProperty("flagOnComplete").stringValue = StoryFlags.MetDuke;
                so.FindProperty("dukeReward").objectReferenceValue = reward;
                so.FindProperty("onlyOnce").boolValue = true;
            });

            WorldSystems systems = WireWorldSystems(canvas.transform, player, hud, includeEnd: true);
            Wire(reward, so =>
            {
                so.FindProperty("inventory").objectReferenceValue = systems.inventory;
                so.FindProperty("toast").objectReferenceValue = systems.toast;
                so.FindProperty("endScreen").objectReferenceValue = systems.endScreen;
                so.FindProperty("toastSeconds").floatValue = 2.8f;
                so.FindProperty("pauseBeforeEnd").floatValue = 0.6f;
            });

            hud.dialogueRoot.SetActive(false);
            FinishScene(scene, Scene03DukePath);
            s_Notes.Add("03_Duke: вид от первого лица, разговор, умение и экран паузы.");
        }

        struct WorldHud
        {
            public GameObject introRoot;
            public TMP_Text introText;
            public GameObject promptRoot;
            public TMP_Text promptText;
            public GameObject inventoryRoot;
            public TMP_Text inventoryText;
            public GameObject toastRoot;
            public TMP_Text toastText;
            public GameObject puddleOverlay;
            public GameObject dialogueRoot;
            public GameObject endRoot;
            public TMP_Text endTitle;
            public TMP_Text endBody;
        }

        struct WorldSystems
        {
            public SimpleInventory inventory;
            public ToastNotice toast;
            public DemoEndScreen endScreen;
        }

        static WorldHud CreateWorldHud(Transform canvas, bool includeIntro, bool includePuddle, bool includeEnd)
        {
            var hud = new WorldHud();

            if (includeIntro)
            {
                hud.introRoot = CreatePanel(canvas, "IntroPanel", new Color(0f, 0f, 0f, 0.55f),
                    new Vector2(0.5f, 0.72f), new Vector2(900f, 180f)).gameObject;
                hud.introText = CreateHudLabel(hud.introRoot.transform, "IntroText",
                    "Грязь, кровь, убитое чудище\nПробел или E — встать", 36, TextAlignmentOptions.Center);
                StretchAll(hud.introText.rectTransform, 24f, 24f, 16f, 16f);
            }

            hud.promptRoot = CreatePanel(canvas, "Prompt", new Color(0f, 0f, 0f, 0.55f),
                new Vector2(0.5f, 0.08f), new Vector2(820f, 70f)).gameObject;
            hud.promptText = CreateHudLabel(hud.promptRoot.transform, "PromptText", "E — осмотреть", 30, TextAlignmentOptions.Center);
            StretchAll(hud.promptText.rectTransform, 16f, 16f, 8f, 8f);
            hud.promptRoot.SetActive(false);

            hud.inventoryRoot = CreatePanel(canvas, "Inventory", new Color(0f, 0f, 0f, 0.5f),
                new Vector2(0.0f, 1f), new Vector2(420f, 240f)).gameObject;
            var invRt = hud.inventoryRoot.GetComponent<RectTransform>();
            invRt.anchorMin = new Vector2(0f, 1f);
            invRt.anchorMax = new Vector2(0f, 1f);
            invRt.pivot = new Vector2(0f, 1f);
            invRt.anchoredPosition = new Vector2(24f, -24f);
            hud.inventoryText = CreateHudLabel(hud.inventoryRoot.transform, "InventoryText", "С собой", 26, TextAlignmentOptions.TopLeft);
            StretchAll(hud.inventoryText.rectTransform, 16f, 16f, 12f, 12f);
            hud.inventoryRoot.SetActive(false);

            hud.toastRoot = CreatePanel(canvas, "Toast", new Color(0.05f, 0.04f, 0.02f, 0.88f),
                new Vector2(0.5f, 0.58f), new Vector2(1000f, 120f)).gameObject;
            hud.toastText = CreateHudLabel(hud.toastRoot.transform, "ToastText", "", 34, TextAlignmentOptions.Center);
            StretchAll(hud.toastText.rectTransform, 20f, 20f, 12f, 12f);
            hud.toastRoot.SetActive(false);

            if (includePuddle)
                hud.puddleOverlay = CreatePuddleOverlay(canvas);

            hud.dialogueRoot = CreateUi(canvas, "DialogueUI").gameObject;
            StretchAll(hud.dialogueRoot.GetComponent<RectTransform>(), 0f, 0f, 0f, 0f);

            if (includeEnd)
            {
                hud.endRoot = CreatePanel(canvas, "EndScreen", new Color(0f, 0f, 0f, 0.92f),
                    new Vector2(0.5f, 0.5f), new Vector2(1920f, 1080f)).gameObject;
                StretchAll(hud.endRoot.GetComponent<RectTransform>(), 0f, 0f, 0f, 0f);
                hud.endTitle = CreateHudLabel(hud.endRoot.transform, "EndTitle", "Конец демо-куска / пауза", 48, TextAlignmentOptions.Center);
                SetAnchored(hud.endTitle.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
                    new Vector2(-700f, 40f), new Vector2(700f, 160f));
                hud.endBody = CreateHudLabel(hud.endRoot.transform, "EndBody", "Продолжение следует", 34, TextAlignmentOptions.Center);
                SetAnchored(hud.endBody.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
                    new Vector2(-700f, -80f), new Vector2(700f, 20f));
                hud.endRoot.SetActive(false);
            }

            return hud;
        }

        static GameObject CreatePuddleOverlay(Transform canvas)
        {
            RectTransform root = CreateUi(canvas, "PuddleOverlay");
            StretchAll(root, 0f, 0f, 0f, 0f);
            var dim = root.gameObject.AddComponent<Image>();
            dim.color = new Color(0f, 0f, 0f, 0.84f);
            dim.raycastTarget = false;

            RectTransform face = CreateUi(root, "FaceOval");
            face.anchorMin = new Vector2(0.5f, 0.5f);
            face.anchorMax = new Vector2(0.5f, 0.5f);
            face.pivot = new Vector2(0.5f, 0.5f);
            face.anchoredPosition = new Vector2(0f, 40f);
            face.sizeDelta = new Vector2(280f, 360f);
            var faceImage = face.gameObject.AddComponent<Image>();
            faceImage.raycastTarget = false;
            var faceGraphic = face.gameObject.AddComponent<PlaceholderUiImage>();
            faceGraphic.Configure(PlaceholderShape.Oval, new Color(0.76f, 0.66f, 0.55f, 1f));

            TextMeshProUGUI title = CreateHudLabel(root, "Title", "В отражении нет лица", 44, TextAlignmentOptions.Center);
            SetAnchored(title.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
                new Vector2(-700f, -280f), new Vector2(700f, -180f));

            TextMeshProUGUI hint = CreateHudLabel(root, "Hint", "Пробел или E — закрыть", 28, TextAlignmentOptions.Center);
            hint.color = new Color(0.85f, 0.85f, 0.88f, 0.9f);
            SetAnchored(hint.rectTransform, new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0.5f, 0f),
                new Vector2(-500f, 40f), new Vector2(500f, 100f));

            root.gameObject.SetActive(false);
            return root.gameObject;
        }

        static DialogueRunner CreateWorldDialogueUi(
            Transform dialogueRoot,
            StoryState storyState,
            DialogueData dialogue,
            DialogueStyle style,
            out DialogueStyleApplier applier)
        {
            RectTransform box = CreateDialogueBox(dialogueRoot);
            RectTransform buttonRow = CreateButtonRow(dialogueRoot);
            RectTransform choices = CreateChoices(dialogueRoot);
            RectTransform historyPanel = CreateHistoryPanel(dialogueRoot);

            Button backButton = FindButton(buttonRow, "BackButton");
            Button historyButton = FindButton(buttonRow, "HistoryButton");
            Button autoButton = FindButton(buttonRow, "AutoButton");
            Button choicePrefab = EnsureChoicePrefab();

            var runner = box.gameObject.AddComponent<DialogueRunner>();
            var history = box.gameObject.AddComponent<DialogueHistory>();
            var buttons = buttonRow.gameObject.AddComponent<DialogueButtons>();
            applier = dialogueRoot.gameObject.AddComponent<DialogueStyleApplier>();

            Wire(runner, so =>
            {
                so.FindProperty("dialogueData").objectReferenceValue = dialogue;
                so.FindProperty("storyState").objectReferenceValue = storyState;
                so.FindProperty("startOnAwake").boolValue = false;
                so.FindProperty("speakerText").objectReferenceValue = FindTmp(FindChild(box, "NameText"));
                so.FindProperty("bodyText").objectReferenceValue = FindTmp(FindChild(box, "LineText"));
                so.FindProperty("portraitImage").objectReferenceValue = FindChild(box, "Portrait").GetComponent<Image>();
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

            Wire(applier, so =>
            {
                so.FindProperty("defaultStyle").objectReferenceValue = style;
                so.FindProperty("boxImage").objectReferenceValue = box.GetComponent<Image>();
                so.FindProperty("buttonRowImage").objectReferenceValue = buttonRow.GetComponent<Image>();
                so.FindProperty("portraitImage").objectReferenceValue = FindChild(box, "Portrait").GetComponent<Image>();
                so.FindProperty("speakerText").objectReferenceValue = FindTmp(FindChild(box, "NameText"));
                so.FindProperty("bodyText").objectReferenceValue = FindTmp(FindChild(box, "LineText"));
                so.FindProperty("choicesRoot").objectReferenceValue = choices;
            });

            historyPanel.gameObject.SetActive(false);
            if (style != null)
                applier.Apply(style);
            return runner;
        }

        static WorldSystems WireWorldSystems(Transform canvas, FirstPersonController player, WorldHud hud, bool includeEnd)
        {
            var systemsGo = NewObject("Systems");
            var interaction = systemsGo.AddComponent<InteractionSystem>();
            Wire(interaction, so =>
            {
                so.FindProperty("player").objectReferenceValue = player;
                so.FindProperty("promptText").objectReferenceValue = hud.promptText;
                so.FindProperty("promptRoot").objectReferenceValue = hud.promptRoot;
                so.FindProperty("maxLookAngle").floatValue = 28f;
            });

            if (hud.introRoot != null)
            {
                var ground = systemsGo.AddComponent<GroundStart>();
                Wire(ground, so =>
                {
                    so.FindProperty("player").objectReferenceValue = player;
                    so.FindProperty("introRoot").objectReferenceValue = hud.introRoot;
                    so.FindProperty("introText").objectReferenceValue = hud.introText;
                    so.FindProperty("body").stringValue = "Грязь, кровь, убитое чудище";
                    so.FindProperty("hint").stringValue = "Пробел или E — встать";
                });
            }

            var inventory = systemsGo.AddComponent<SimpleInventory>();
            Wire(inventory, so =>
            {
                so.FindProperty("root").objectReferenceValue = hud.inventoryRoot;
                so.FindProperty("listText").objectReferenceValue = hud.inventoryText;
            });

            var toast = systemsGo.AddComponent<ToastNotice>();
            Wire(toast, so =>
            {
                so.FindProperty("root").objectReferenceValue = hud.toastRoot;
                so.FindProperty("label").objectReferenceValue = hud.toastText;
                so.FindProperty("defaultSeconds").floatValue = 2.6f;
            });

            DemoEndScreen end = null;
            if (includeEnd && hud.endRoot != null)
            {
                end = systemsGo.AddComponent<DemoEndScreen>();
                Wire(end, so =>
                {
                    so.FindProperty("root").objectReferenceValue = hud.endRoot;
                    so.FindProperty("titleText").objectReferenceValue = hud.endTitle;
                    so.FindProperty("bodyText").objectReferenceValue = hud.endBody;
                    so.FindProperty("title").stringValue = "Конец демо-куска / пауза";
                    so.FindProperty("body").stringValue = "Продолжение следует";
                });
            }

            return new WorldSystems { inventory = inventory, toast = toast, endScreen = end };
        }

        static FirstPersonController CreateFpsPlayer(Transform world, Vector3 position, float yaw, bool startsLying, RenderTexture worldRt, Color bg)
        {
            var root = NewObject("Player", world);
            root.transform.position = position;
            root.transform.rotation = Quaternion.Euler(0f, yaw, 0f);

            var cc = root.AddComponent<CharacterController>();
            cc.height = 1.8f;
            cc.radius = 0.28f;
            cc.center = new Vector3(0f, 0.9f, 0f);
            cc.skinWidth = 0.08f;
            cc.minMoveDistance = 0f;
            cc.slopeLimit = 45f;
            cc.stepOffset = 0.3f;

            var eye = NewObject("Eye", root.transform).transform;
            eye.localPosition = new Vector3(0f, startsLying ? 0.28f : 1.6f, 0f);
            CreateWorldCamera(eye, worldRt, bg);

            var mover = root.AddComponent<FirstPersonController>();
            Wire(mover, so =>
            {
                so.FindProperty("character").objectReferenceValue = cc;
                so.FindProperty("eye").objectReferenceValue = eye;
                so.FindProperty("moveSpeed").floatValue = 3.4f;
                so.FindProperty("mouseSensitivity").floatValue = 2.2f;
                so.FindProperty("minPitch").floatValue = -75f;
                so.FindProperty("maxPitch").floatValue = 75f;
                so.FindProperty("eyeHeight").floatValue = 1.6f;
                so.FindProperty("lieHeight").floatValue = 0.28f;
                so.FindProperty("liePitch").floatValue = 38f;
                so.FindProperty("startsLying").boolValue = startsLying;
                so.FindProperty("standSeconds").floatValue = 0.45f;
                so.FindProperty("lockCursorOnStart").boolValue = true;
            });
            return mover;
        }

        static Camera CreateWorldCamera(Transform parent, RenderTexture target, Color background)
        {
            var go = NewObject("WorldCamera", parent);
            go.tag = "MainCamera";
            go.transform.localPosition = Vector3.zero;
            go.transform.localRotation = Quaternion.identity;
            if (go.GetComponent<AudioListener>() == null)
                go.AddComponent<AudioListener>();

            var cam = go.AddComponent<Camera>();
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = background;
            cam.orthographic = false;
            cam.fieldOfView = 55f;
            cam.nearClipPlane = 0.12f;
            cam.farClipPlane = 80f;
            cam.depth = -100f;
            cam.targetTexture = target;
            cam.allowHDR = false;
            cam.allowMSAA = false;
            cam.transparencySortMode = TransparencySortMode.Perspective;
            TryAddUrpCameraData(go);
            return cam;
        }

        static void CreateWorldPresentation(RenderTexture worldRt)
        {
            Canvas display = CreateDisplayCanvas();
            display.sortingOrder = 0;

            RectTransform letterbox = CreateUi(display.transform, "Letterbox");
            StretchAll(letterbox, 0f, 0f, 0f, 0f);
            var letterboxImage = letterbox.gameObject.AddComponent<Image>();
            letterboxImage.color = Color.black;
            letterboxImage.raycastTarget = false;

            RectTransform present = CreateUi(display.transform, "WorldPresent");
            var presentImage = present.gameObject.AddComponent<RawImage>();
            presentImage.color = Color.white;
            presentImage.texture = worldRt;
            presentImage.raycastTarget = false;
            presentImage.material = null;
            present.gameObject.AddComponent<IntegerLetterbox>();

            CreateCinematicBars(display.transform);
        }

        static RenderTexture EnsureWorldRT()
        {
            return EnsureRenderTexture(WorldRtPath, "WorldRT", WakeTimeline.VirtualWidth, WakeTimeline.VirtualHeight, FilterMode.Point, 16);
        }

        static void AddCrosshair(Transform canvas)
        {
            TextMeshProUGUI tmp = CreateHudLabel(canvas, "Crosshair", "+", 22, TextAlignmentOptions.Center);
            tmp.color = new Color(1f, 1f, 1f, 0.45f);
            var rt = tmp.rectTransform;
            rt.anchorMin = new Vector2(0.5f, 0.5f);
            rt.anchorMax = new Vector2(0.5f, 0.5f);
            rt.pivot = new Vector2(0.5f, 0.5f);
            rt.anchoredPosition = Vector2.zero;
            rt.sizeDelta = new Vector2(40f, 40f);
        }

        static Transform AddFloor(Transform parent, string name, Color color, Vector3 center, Vector2 size)
        {
            Transform floor = AddPlaceholder(parent, name, PlaceholderShape.Rect, color, center, size, -200);
            floor.localRotation = Quaternion.Euler(90f, 0f, 0f);
            AddWorldBox(floor.gameObject, new Vector3(size.x, 0.2f, size.y), centerOffset: new Vector3(0f, -0.1f, 0f), onSelf: false);
            return floor;
        }

        static void AddWalkableFloor(Transform parent, Vector3 center, Vector2 size)
        {
            var go = NewObject("WalkableFloor", parent);
            go.transform.position = center;
            var box = go.AddComponent<BoxCollider>();
            box.size = new Vector3(size.x, 0.6f, size.y);
        }

        static Transform AddBackdrop(Transform parent, string name, Color color, Vector3 pos, Vector2 size)
        {
            Transform t = AddPlaceholder(parent, name, PlaceholderShape.Rect, color, pos, size, -100);
            t.rotation = Quaternion.Euler(0f, 180f, 0f);
            return t;
        }

        static Transform AddWall(Transform parent, string name, Color color, Vector3 pos, Vector2 size, float yaw)
        {
            Transform t = AddPlaceholder(parent, name, PlaceholderShape.Rect, color, pos, size, -50);
            t.rotation = Quaternion.Euler(0f, yaw, 0f);
            AddBoxCollider(t.gameObject, new Vector3(size.x, size.y, 0.3f));
            return t;
        }

        static Transform AddGroundDecal(Transform parent, string name, PlaceholderShape shape, Color color, Vector3 pos, Vector2 size, int order)
        {
            var root = NewObject(name, parent);
            root.transform.localPosition = pos;
            Transform decal = AddPlaceholder(root.transform, "Sprite", shape, color, Vector3.zero, size, order);
            decal.localRotation = Quaternion.Euler(90f, 0f, 0f);
            return root.transform;
        }

        static Transform AddBillboard(Transform parent, string name, PlaceholderShape shape, Color color, Vector3 pos, Vector2 size, int order)
        {
            var root = NewObject(name, parent);
            root.transform.localPosition = pos;
            Transform visual = AddPlaceholder(root.transform, "Sprite", shape, color, Vector3.zero, size, order);
            var billboard = visual.gameObject.AddComponent<BillboardSprite>();
            billboard.Configure(BillboardMode.YawOnly, order * 10);
            return root.transform;
        }

        static Transform ArtVisual(Transform root)
        {
            Transform visual = root.Find("Sprite");
            return visual != null ? visual : root;
        }

        static void AddWorldBox(GameObject go, Vector3 worldSize, bool isTrigger = false, Vector3 centerOffset = default(Vector3), bool onSelf = true)
        {
            GameObject host = go;
            if (!onSelf)
            {
                host = NewObject(go.name + "_Collider", go.transform.parent);
                host.transform.position = go.transform.position;
            }
            var box = host.GetComponent<BoxCollider>();
            if (box == null)
                box = host.AddComponent<BoxCollider>();
            box.size = worldSize;
            box.center = centerOffset;
            box.isTrigger = isTrigger;
        }

        static void AddBoxCollider(GameObject go, Vector3 size, bool isTrigger = false, Vector3 centerOffset = default(Vector3))
        {
            AddWorldBox(go, size, isTrigger, centerOffset, onSelf: true);
        }

        static void AddInvisibleWalls(Transform parent, float halfX, float maxZ)
        {
            AddWallBox(parent, "WallLeft", new Vector3(-halfX, 2f, maxZ * 0.5f), new Vector3(0.4f, 6f, maxZ + 4f));
            AddWallBox(parent, "WallRight", new Vector3(halfX, 2f, maxZ * 0.5f), new Vector3(0.4f, 6f, maxZ + 4f));
            AddWallBox(parent, "WallBack", new Vector3(0f, 2f, -2f), new Vector3(halfX * 2f, 6f, 0.4f));
            AddWallBox(parent, "WallFar", new Vector3(0f, 2f, maxZ), new Vector3(halfX * 2f, 6f, 0.4f));
        }

        static void AddWallBox(Transform parent, string name, Vector3 pos, Vector3 size)
        {
            var go = NewObject(name, parent);
            go.transform.position = pos;
            var box = go.AddComponent<BoxCollider>();
            box.size = size;
        }

        static void AddSwampTrees(Transform parent)
        {
            Color trunk = new Color(0.12f, 0.18f, 0.10f, 1f);
            Color reed = new Color(0.18f, 0.22f, 0.11f, 1f);
            // Фиксированные места, чтобы сцена каждый раз собиралась одинаково.
            Vector3[] trees =
            {
                new Vector3(-3.6f, 1.7f, 7f), new Vector3(3.8f, 1.8f, 8.2f),
                new Vector3(-5.0f, 2.0f, 12f), new Vector3(4.6f, 1.6f, 13.5f),
                new Vector3(-4.2f, 1.9f, 17f), new Vector3(5.1f, 2.1f, 18.5f),
                new Vector3(-5.4f, 2.0f, 22f), new Vector3(4.3f, 1.7f, 23.8f),
                new Vector3(-4.8f, 1.8f, 29f), new Vector3(5.0f, 2.0f, 30.5f),
                new Vector3(-5.6f, 2.1f, 34f), new Vector3(4.7f, 1.9f, 35.5f)
            };
            for (int i = 0; i < trees.Length; i++)
            {
                string name = "ART_Tree_" + (i + 1).ToString("00");
                Vector2 size = i % 3 == 0 ? new Vector2(1.1f, 4.2f) : new Vector2(1.4f, 3.6f);
                Transform t = AddBillboard(parent, name, PlaceholderShape.Oval, trunk, trees[i], size, 12);
                AddWorldBox(t.gameObject, new Vector3(0.8f, size.y, 0.8f));
            }

            Vector3[] reeds =
            {
                new Vector3(-2.2f, 0.7f, 9.5f), new Vector3(2.4f, 0.65f, 10.8f),
                new Vector3(-2.8f, 0.7f, 15.5f), new Vector3(2.1f, 0.7f, 20.2f),
                new Vector3(-2.4f, 0.65f, 32.0f)
            };
            for (int i = 0; i < reeds.Length; i++)
            {
                AddBillboard(parent, "ART_Reed_" + (i + 1).ToString("00"), PlaceholderShape.Rect,
                    reed, reeds[i], new Vector2(0.4f, 1.3f), 11);
            }
        }

        static Transform AddPlaceholder(Transform parent, string name, PlaceholderShape shape, Color color, Vector3 localPos, Vector2 size, int order)
        {
            var go = NewObject(name, parent);
            if (parent != null && localPos != Vector3.zero)
                go.transform.localPosition = localPos;
            else
                go.transform.position = localPos;
            // If parent is world at origin, localPos is world pos. NewObject with parent uses local.
            go.transform.localPosition = localPos;
            var rend = go.AddComponent<SpriteRenderer>();
            rend.sprite = shape == PlaceholderShape.Oval ? PlaceholderArt.OvalSprite() : PlaceholderArt.RectSprite();
            var visual = go.AddComponent<PlaceholderVisual>();
            visual.Configure(shape, color, size, order);
            return go.transform;
        }

        static TextMeshPro AddWorldLabel(Transform parent, string name, string text, Vector3 localPos, float fontSize)
        {
            var go = NewObject(name, parent);
            go.transform.localPosition = localPos;
            var tmp = go.AddComponent<TextMeshPro>();
            if (s_Font != null)
                tmp.font = s_Font;
            tmp.text = text;
            tmp.fontSize = fontSize;
            tmp.color = new Color(0.95f, 0.93f, 0.88f, 1f);
            tmp.alignment = TextAlignmentOptions.Center;
            tmp.rectTransform.sizeDelta = new Vector2(12f, 2f);
            MeshRenderer mr = go.GetComponent<MeshRenderer>();
            if (mr != null)
            {
                mr.sortingOrder = 25;
                mr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                mr.receiveShadows = false;
            }
            return tmp;
        }

        static RectTransform CreatePanel(Transform parent, string name, Color color, Vector2 anchor, Vector2 size)
        {
            RectTransform rt = CreateUi(parent, name);
            rt.anchorMin = anchor;
            rt.anchorMax = anchor;
            rt.pivot = new Vector2(0.5f, 0.5f);
            rt.anchoredPosition = Vector2.zero;
            rt.sizeDelta = size;
            var image = rt.gameObject.AddComponent<Image>();
            image.sprite = BuiltinSprite("UI/Skin/Background.psd");
            image.type = Image.Type.Sliced;
            image.color = color;
            image.raycastTarget = false;
            return rt;
        }

        static TextMeshProUGUI CreateHudLabel(Transform parent, string name, string text, float size, TextAlignmentOptions align)
        {
            TextMeshProUGUI tmp = CreateTmp(parent, name, text, size, align);
            if (s_Font != null)
                tmp.font = s_Font;
            tmp.color = Color.white;
            tmp.raycastTarget = false;
            EnableWrapping(tmp);
            return tmp;
        }

        static GameObject NewObject(string name, Transform parent = null)
        {
            var go = new GameObject(name);
            if (parent != null)
                go.transform.SetParent(parent, false);
            return go;
        }

        static DialogueData EnsureDialogueAsset(string path, List<DialogueLine> linesIfEmpty, string note)
        {
            EnsureFolder("Assets/Data/Dialogues");
            var data = AssetDatabase.LoadAssetAtPath<DialogueData>(path);
            if (data == null)
            {
                data = ScriptableObject.CreateInstance<DialogueData>();
                AssetDatabase.CreateAsset(data, path);
                s_Notes.Add("Создан ассет диалога: " + path);
            }

            if (data.lines == null || data.lines.Count == 0)
            {
                data.lines = linesIfEmpty;
                EditorUtility.SetDirty(data);
                s_Notes.Add(note);
            }

            return data;
        }

        static DialogueStyle EnsureStyleAsset(string path, Color box, Color name, Color body, string note)
        {
            EnsureFolder("Assets/Data/Dialogues");
            var style = AssetDatabase.LoadAssetAtPath<DialogueStyle>(path);
            if (style != null)
                return style;

            style = ScriptableObject.CreateInstance<DialogueStyle>();
            style.font = s_Font;
            style.boxColor = box;
            style.buttonRowColor = new Color(box.r, box.g, box.b, Mathf.Min(0.45f, box.a));
            style.nameColor = name;
            style.bodyColor = body;
            style.choiceColor = body;
            style.portraitColor = new Color(0.16f, 0.14f, 0.12f, 1f);
            AssetDatabase.CreateAsset(style, path);
            s_Notes.Add(note);
            return style;
        }

        static DialogueStyle EnsurePhilosopherStyle()
        {
            return EnsureStyleAsset(
                PhilosopherStylePath,
                new Color(0.14f, 0.09f, 0.05f, 0.9f),
                new Color(0.95f, 0.82f, 0.55f, 1f),
                new Color(0.96f, 0.93f, 0.88f, 1f),
                "Стиль диалога философа: " + PhilosopherStylePath);
        }

        static DialogueStyle EnsureDukeStyle()
        {
            return EnsureStyleAsset(
                DukeStylePath,
                new Color(0.08f, 0.07f, 0.05f, 0.92f),
                new Color(0.92f, 0.8f, 0.42f, 1f),
                new Color(0.96f, 0.94f, 0.9f, 1f),
                "Стиль диалога Герцога: " + DukeStylePath);
        }

        static DialogueData EnsurePhilosopherSwampDialogue()
        {
            // Текста Даны в story-файлах нет — это заглушки по битам v7.
            return EnsureDialogueAsset(PhilosopherSwampDialoguePath, new List<DialogueLine>
            {
                Line("", "[заглушка] У костра сидит человек. Он смотрит на тебя не как на пустое место."),
                Line("Философ", "[заглушка] Молчишь. Это честнее многих речей."),
                Line("Философ", "[заглушка] Я буду говорить с тобой как с человеком. Больше так никто не станет."),
                Line("Философ", "[заглушка] В этом краю закон простой: «Кто без лица — того нет»."),
                Line("Философ", "[заглушка] Для мира тебя ещё нет. Для меня — есть. Пока."),
                Line("", "[заглушка] Он берёт из костра уголёк и рисует тебе рот."),
                Line("Философ", "[заглушка] Вот. Рот есть. Только он не открывается."),
                Line("Философ", "[заглушка] Углём лица не вернуть. Это всего лишь след."),
                Line("Философ", "[заглушка] Дальше по дороге встретишь Герцога. Вежливый, как петля на шее."),
                Line("Философ", "[заглушка] Он даст слова. Не свои — чужие. И не бесплатно."),
                Line("Философ", "[заглушка] Возьми, если хочешь, чтобы тебя хоть кто-то услышал. Но помни, чем платят."),
                Line("Философ", "[заглушка] Что скажешь? Хотя... ты и не скажешь.",
                    Choice("[заглушка] Кивнуть и идти дальше", ChoiceEffect.Neutral, 12),
                    Choice("[заглушка] Смотреть на нарисованный рот", ChoiceEffect.Merciful, 13)),
                EndLine("Философ", "[заглушка] Иди. Пока тебя не видят, ещё можно выбрать, кем стать."),
                EndLine("Философ", "[заглушка] Не откроется. Я же сказал. Иди к Герцогу — там дают настоящие слова. Пока тебя не видят, ещё можно выбрать, кем стать.")
            }, "Заполнены заглушки диалога философа по каркасу v7 (готового текста Даны в story не было).");
        }

        static DialogueData EnsureDukeDialogue()
        {
            return EnsureDialogueAsset(DukeDialoguePath, new List<DialogueLine>
            {
                Line("", "[заглушка] В палатке пахнет чернилами и сладкой пылью. За столом сидит вежливый человек."),
                Line("Герцог", "[заглушка] Добро пожаловать, путник. Не бойтесь. Я торгую тем, чего не хватает."),
                Line("Герцог", "[заглушка] Лица нет, голоса нет. Это поправимо. Частично."),
                Line("Герцог", "[заглушка] Мне нужна только расписка. Здесь — ваш отпечаток. Даже без лица палец остаётся пальцем.",
                    Choice("[заглушка] Протянуть палец", ChoiceEffect.Neutral, 4),
                    Choice("[заглушка] Спросить, чем придётся платить", ChoiceEffect.Merciful, 5)),
                JumpLine("Герцог", "[заглушка] Благодарю. Сделка вежливая. Долг, впрочем, тоже.", 6),
                JumpLine("Герцог", "[заглушка] Словами, которые вы ещё получите. И, когда придёт срок, — чем-то большим. Я всегда честно предупреждаю.", 6),
                Line("Герцог", "[заглушка] Первые слова — мой дар. И умение: воровать фразы у тех, кто ещё говорит."),
                Line("Герцог", "[заглушка] К расписке прилагаю карту и контракт. Дорога дальше уже не болото."),
                Line("Герцог", "[заглушка] Мы ещё встретимся. Я всегда вежлив. Это не значит, что я добрый."),
                Line("", "[заглушка] Он улыбается так, будто уже подписал за тебя.")
            }, "Заполнены заглушки диалога Герцога по каркасу v7 (готового текста Даны в story не было).");
        }

        static DialogueLine Line(string speaker, string text, params DialogueChoice[] choices)
        {
            var line = new DialogueLine { speaker = speaker, text = text, nextLineIndex = -1 };
            if (choices != null && choices.Length > 0)
                line.choices = new List<DialogueChoice>(choices);
            return line;
        }

        static DialogueLine EndLine(string speaker, string text)
        {
            return new DialogueLine { speaker = speaker, text = text, nextLineIndex = -2 };
        }

        static DialogueLine JumpLine(string speaker, string text, int next)
        {
            return new DialogueLine { speaker = speaker, text = text, nextLineIndex = next };
        }

        static DialogueChoice Choice(string text, ChoiceEffect effect, int next)
        {
            return new DialogueChoice { text = text, effect = effect, nextLineIndex = next };
        }
    }
}
