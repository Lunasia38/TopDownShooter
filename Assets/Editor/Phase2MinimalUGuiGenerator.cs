using System.Reflection;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.TextCore.LowLevel;
using UnityEngine.UI;

public static class Phase2MinimalUGuiGenerator
{
    private const string UiRootFolder = "Assets/UI";
    private const string UiFontFolder = "Assets/UI/Fonts";
    private const string UiPrefabFolder = "Assets/Prefabs/UI";
    private const string WorldPrefabPath = "Assets/Prefabs/WorldItem.prefab";
    private const string InventorySlotPrefabPath = "Assets/Prefabs/UI/InventorySlotUI.prefab";
    private const string QuickBarSlotPrefabPath = "Assets/Prefabs/UI/QuickBarSlotUI.prefab";
    private const string AmountSelectPrefabPath = "Assets/Prefabs/UI/AmountSelectPanelUI.prefab";
    private const string ContextMenuPrefabPath = "Assets/Prefabs/UI/ContextMenuPanelUI.prefab";
    private const string FontAssetPath = "Assets/UI/Fonts/MSYH SDF.asset";
    private const string SourceFontPath = "Assets/UI/Fonts/MSYH.TTC";
    private const string PlaceholderSpritePath = "Assets/Shader/Square.png";

    [MenuItem("Tools/Phase2/生成第二期最小可用UGUI资源")]
    public static void Generate()
    {
        EnsureFolder("Assets", "UI");
        EnsureFolder(UiRootFolder, "Fonts");
        EnsureFolder("Assets/Prefabs", "UI");

        TMP_FontAsset fontAsset = EnsureFontAsset();
        Sprite uiSprite = AssetDatabase.GetBuiltinExtraResource<Sprite>("UI/Skin/UISprite.psd");
        Sprite backgroundSprite = AssetDatabase.LoadAssetAtPath<Sprite>(PlaceholderSpritePath);
        if (backgroundSprite == null)
            backgroundSprite = uiSprite;

        GameObject inventorySlotPrefab = CreateInventorySlotPrefab(uiSprite, fontAsset);
        GameObject quickBarSlotPrefab = CreateQuickBarSlotPrefab(uiSprite, fontAsset);
        GameObject amountSelectPrefab = CreateAmountSelectPanelPrefab(uiSprite, fontAsset);
        GameObject contextMenuPrefab = CreateContextMenuPanelPrefab(uiSprite, fontAsset);
        GameObject worldItemPrefab = CreateWorldItemPrefab(backgroundSprite);

        Canvas hudCanvas = FindOrCreateCanvas("HUDCanvas", 0);
        Canvas backpackCanvas = FindOrCreateCanvas("BackpackCanvas", 100);
        EventSystem eventSystem = FindOrCreateEventSystem();

        HUDHealthBar healthBar;
        QuickBarUIManager quickBarUIManager;
        GameObject fullBagHint;
        ItemUseProgressBar itemUseProgressBar;
        BuildHudCanvas(hudCanvas, uiSprite, fontAsset, quickBarSlotPrefab, out healthBar, out quickBarUIManager, out fullBagHint, out itemUseProgressBar);

        BackpackUIManager backpackUIManager;
        BuildBackpackCanvas(backpackCanvas, uiSprite, fontAsset, inventorySlotPrefab, amountSelectPrefab, contextMenuPrefab, worldItemPrefab,
            fullBagHint, itemUseProgressBar, out backpackUIManager);

        PlayerMovement playerMovement = Object.FindAnyObjectByType<PlayerMovement>();
        Health playerHealth = playerMovement != null ? playerMovement.GetComponent<Health>() : Object.FindAnyObjectByType<Health>();

        if (quickBarUIManager != null)
        {
            SetPrivateField(quickBarUIManager, "quickBarSlotPrefab", quickBarSlotPrefab);
            SetPrivateField(quickBarUIManager, "itemUseProgressBar", itemUseProgressBar);
            SetPrivateField(quickBarUIManager, "playerMovement", playerMovement);
            SetPrivateField(quickBarUIManager, "playerHealth", playerHealth);
            EditorUtility.SetDirty(quickBarUIManager);
        }

        if (healthBar != null)
        {
            SetPrivateField(healthBar, "targetHealth", playerHealth);
            EditorUtility.SetDirty(healthBar);
        }

        if (backpackUIManager != null)
        {
            SetPrivateField(backpackUIManager, "fullBagHint", fullBagHint);
            SetPrivateField(backpackUIManager, "worldItemPrefab", worldItemPrefab);
            SetPrivateField(backpackUIManager, "playerMovement", playerMovement);
            EditorUtility.SetDirty(backpackUIManager);
        }

        if (eventSystem != null)
            EditorUtility.SetDirty(eventSystem.gameObject);

        AssetDatabase.SaveAssets();
        EditorSceneManager.MarkSceneDirty(EditorSceneManager.GetActiveScene());
        EditorSceneManager.SaveOpenScenes();
        AssetDatabase.Refresh();

        Debug.Log(
            "Phase2 最小可用 UGUI 资源已生成:\n" +
            "- Assets/UI/Fonts/MSYH SDF.asset\n" +
            "- Assets/Prefabs/UI/InventorySlotUI.prefab\n" +
            "- Assets/Prefabs/UI/QuickBarSlotUI.prefab\n" +
            "- Assets/Prefabs/UI/AmountSelectPanelUI.prefab\n" +
            "- Assets/Prefabs/UI/ContextMenuPanelUI.prefab\n" +
            "- Assets/Prefabs/WorldItem.prefab\n" +
            "- SampleScene/HUDCanvas\n" +
            "- SampleScene/BackpackCanvas\n" +
            "- SampleScene/EventSystem");
    }

    private static TMP_FontAsset EnsureFontAsset()
    {
        TMP_FontAsset existing = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(FontAssetPath);
        if (existing != null)
            return existing;

        string fallbackFontPath = AssetDatabase.LoadAssetAtPath<Font>(SourceFontPath) != null
            ? SourceFontPath
            : System.IO.Path.Combine(EditorApplication.applicationContentsPath, "Resources/Fonts/Inter-Regular.ttf").Replace("\\", "/");
        TMP_FontAsset fontAsset = TMP_FontAsset.CreateFontAsset(
            fallbackFontPath,
            0,
            90,
            9,
            GlyphRenderMode.SDFAA,
            1024,
            1024);
        if (fontAsset == null)
            throw new System.Exception("无法从 Unity 安装目录字体创建 TMP 字体资产: " + fallbackFontPath);
        fontAsset.name = "MSYH SDF";
        AssetDatabase.CreateAsset(fontAsset, FontAssetPath);
        AssetDatabase.SaveAssets();
        return fontAsset;
    }

    private static void EnsureFolder(string parent, string childName)
    {
        string folder = parent + "/" + childName;
        if (!AssetDatabase.IsValidFolder(folder))
            AssetDatabase.CreateFolder(parent, childName);
    }

    private static Canvas FindOrCreateCanvas(string name, int sortOrder)
    {
        GameObject existing = GameObject.Find(name);
        GameObject root = existing != null ? existing : new GameObject(name, typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
        RectTransform rect = root.GetComponent<RectTransform>();
        rect.anchorMin = Vector2.zero;
        rect.anchorMax = Vector2.one;
        rect.offsetMin = Vector2.zero;
        rect.offsetMax = Vector2.zero;

        Canvas canvas = root.GetComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.pixelPerfect = false;
        canvas.sortingOrder = sortOrder;

        CanvasScaler scaler = root.GetComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920f, 1080f);
        scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.MatchWidthOrHeight;
        scaler.matchWidthOrHeight = 0.5f;

        GraphicRaycaster raycaster = root.GetComponent<GraphicRaycaster>();
        raycaster.ignoreReversedGraphics = true;
        return canvas;
    }

    private static EventSystem FindOrCreateEventSystem()
    {
        EventSystem eventSystem = Object.FindAnyObjectByType<EventSystem>();
        if (eventSystem == null)
        {
            GameObject eventSystemObject = new GameObject("EventSystem", typeof(EventSystem), typeof(StandaloneInputModule));
            eventSystem = eventSystemObject.GetComponent<EventSystem>();
        }

        if (eventSystem.GetComponent<StandaloneInputModule>() == null)
            eventSystem.gameObject.AddComponent<StandaloneInputModule>();

        return eventSystem;
    }

    private static void BuildHudCanvas(Canvas canvas, Sprite uiSprite, TMP_FontAsset fontAsset, GameObject quickBarSlotPrefab,
        out HUDHealthBar healthBar, out QuickBarUIManager quickBarUIManager, out GameObject fullBagHint, out ItemUseProgressBar itemUseProgressBar)
    {
        RectTransform root = canvas.transform as RectTransform;
        ClearChildren(root);

        GameObject healthBarObject = CreateUiObject("HealthBar", root);
        RectTransform healthRect = healthBarObject.GetComponent<RectTransform>();
        SetAnchors(healthRect, new Vector2(0.02f, 0.94f), new Vector2(0.22f, 0.985f), Vector2.zero, Vector2.zero);
        Image healthBackground = healthBarObject.AddComponent<Image>();
        healthBackground.sprite = uiSprite;
        healthBackground.type = Image.Type.Sliced;
        healthBackground.color = new Color(0.12f, 0.12f, 0.12f, 0.9f);
        Slider slider = healthBarObject.AddComponent<Slider>();
        slider.transition = Selectable.Transition.None;
        slider.minValue = 0f;
        slider.maxValue = 1f;
        slider.value = 1f;
        slider.direction = Slider.Direction.LeftToRight;
        GameObject fillArea = CreateUiObject("FillArea", healthRect);
        RectTransform fillAreaRect = fillArea.GetComponent<RectTransform>();
        SetAnchors(fillAreaRect, Vector2.zero, Vector2.one, new Vector2(8f, 8f), new Vector2(-8f, -8f));
        GameObject fill = CreateUiObject("Fill", fillAreaRect);
        RectTransform fillRect = fill.GetComponent<RectTransform>();
        SetAnchors(fillRect, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
        Image fillImage = fill.AddComponent<Image>();
        fillImage.sprite = uiSprite;
        fillImage.type = Image.Type.Filled;
        fillImage.fillMethod = Image.FillMethod.Horizontal;
        fillImage.color = new Color(0.83f, 0.18f, 0.18f, 0.95f);
        slider.fillRect = fillRect;
        slider.targetGraphic = fillImage;
        healthBar = healthBarObject.GetComponent<HUDHealthBar>();
        if (healthBar == null)
            healthBar = healthBarObject.AddComponent<HUDHealthBar>();
        SetPrivateField(healthBar, "fillImage", fillImage);
        SetPrivateField(healthBar, "slider", slider);

        GameObject quickBarPanel = CreateUiObject("QuickBarPanel", root);
        RectTransform quickBarRect = quickBarPanel.GetComponent<RectTransform>();
        SetAnchors(quickBarRect, new Vector2(0.35f, 0.02f), new Vector2(0.65f, 0.11f), Vector2.zero, Vector2.zero);
        Image quickBarBackground = quickBarPanel.AddComponent<Image>();
        quickBarBackground.sprite = uiSprite;
        quickBarBackground.type = Image.Type.Sliced;
        quickBarBackground.color = new Color(0.1f, 0.1f, 0.1f, 0.7f);
        HorizontalLayoutGroup quickBarLayout = quickBarPanel.AddComponent<HorizontalLayoutGroup>();
        quickBarLayout.spacing = 8f;
        quickBarLayout.padding = new RectOffset(12, 12, 12, 12);
        quickBarLayout.childAlignment = TextAnchor.MiddleCenter;
        quickBarLayout.childControlWidth = false;
        quickBarLayout.childControlHeight = false;
        quickBarLayout.childForceExpandWidth = false;
        quickBarLayout.childForceExpandHeight = false;
        ContentSizeFitter quickBarFitter = quickBarPanel.AddComponent<ContentSizeFitter>();
        quickBarFitter.horizontalFit = ContentSizeFitter.FitMode.PreferredSize;
        quickBarFitter.verticalFit = ContentSizeFitter.FitMode.PreferredSize;
        quickBarUIManager = quickBarPanel.GetComponent<QuickBarUIManager>();
        if (quickBarUIManager == null)
            quickBarUIManager = quickBarPanel.AddComponent<QuickBarUIManager>();
        SetPrivateField(quickBarUIManager, "slotRoot", quickBarRect);
        SetPrivateField(quickBarUIManager, "quickBarSlotPrefab", quickBarSlotPrefab);

        GameObject fullBagHintPanel = CreateUiObject("FullBagHint", root);
        RectTransform fullBagRect = fullBagHintPanel.GetComponent<RectTransform>();
        SetAnchors(fullBagRect, new Vector2(0.39f, 0.82f), new Vector2(0.61f, 0.89f), Vector2.zero, Vector2.zero);
        Image fullBagImage = fullBagHintPanel.AddComponent<Image>();
        fullBagImage.sprite = uiSprite;
        fullBagImage.type = Image.Type.Sliced;
        fullBagImage.color = new Color(0.6f, 0.1f, 0.1f, 0.92f);
        TextMeshProUGUI fullBagText = CreateTmpText("Text", fullBagRect, fontAsset, 26, "背包已满", TextAlignmentOptions.Center);
        RectTransform fullBagTextRect = fullBagText.rectTransform;
        SetAnchors(fullBagTextRect, Vector2.zero, Vector2.one, new Vector2(12f, 6f), new Vector2(-12f, -6f));
        fullBagHintPanel.SetActive(false);
        fullBagHint = fullBagHintPanel;

        GameObject progressPanel = CreateUiObject("ItemUseProgressBar", root);
        RectTransform progressRect = progressPanel.GetComponent<RectTransform>();
        SetAnchors(progressRect, new Vector2(0.34f, 0.14f), new Vector2(0.66f, 0.22f), Vector2.zero, Vector2.zero);
        Image progressBackground = progressPanel.AddComponent<Image>();
        progressBackground.sprite = uiSprite;
        progressBackground.type = Image.Type.Sliced;
        progressBackground.color = new Color(0.08f, 0.08f, 0.08f, 0.88f);
        GameObject progressFillArea = CreateUiObject("FillArea", progressRect);
        RectTransform progressFillAreaRect = progressFillArea.GetComponent<RectTransform>();
        SetAnchors(progressFillAreaRect, new Vector2(0.03f, 0.18f), new Vector2(0.97f, 0.56f), Vector2.zero, Vector2.zero);
        Image progressFillBg = progressFillArea.AddComponent<Image>();
        progressFillBg.sprite = uiSprite;
        progressFillBg.type = Image.Type.Sliced;
        progressFillBg.color = new Color(0.18f, 0.18f, 0.18f, 0.95f);
        GameObject progressFillObject = CreateUiObject("Fill", progressFillAreaRect);
        RectTransform progressFillRect = progressFillObject.GetComponent<RectTransform>();
        SetAnchors(progressFillRect, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
        Image progressFill = progressFillObject.AddComponent<Image>();
        progressFill.sprite = uiSprite;
        progressFill.type = Image.Type.Filled;
        progressFill.fillMethod = Image.FillMethod.Horizontal;
        progressFill.color = new Color(0.21f, 0.68f, 0.28f, 0.96f);
        TextMeshProUGUI progressText = CreateTmpText("Label", progressRect, fontAsset, 22, "使用中... 0.0s", TextAlignmentOptions.Center);
        RectTransform progressTextRect = progressText.rectTransform;
        SetAnchors(progressTextRect, new Vector2(0.03f, 0.58f), new Vector2(0.97f, 0.92f), Vector2.zero, Vector2.zero);
        itemUseProgressBar = progressPanel.GetComponent<ItemUseProgressBar>();
        if (itemUseProgressBar == null)
            itemUseProgressBar = progressPanel.AddComponent<ItemUseProgressBar>();
        SetPrivateField(itemUseProgressBar, "progressBarRoot", progressPanel);
        SetPrivateField(itemUseProgressBar, "progressFill", progressFill);
        SetPrivateField(itemUseProgressBar, "progressText", progressText);
    }

    private static void BuildBackpackCanvas(Canvas canvas, Sprite uiSprite, TMP_FontAsset fontAsset, GameObject inventorySlotPrefab,
        GameObject amountSelectPrefab, GameObject contextMenuPrefab, GameObject worldItemPrefab,
        GameObject fullBagHint, ItemUseProgressBar itemUseProgressBar, out BackpackUIManager backpackUIManager)
    {
        RectTransform root = canvas.transform as RectTransform;
        ClearChildren(root);

        GameObject backpackRootObj = CreateUiObject("BackpackRoot", root);
        RectTransform backpackRootRect = backpackRootObj.GetComponent<RectTransform>();
        SetAnchors(backpackRootRect, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);

        Image backgroundDim = CreateFullScreenImage("BackgroundDim", backpackRootRect, uiSprite, new Color(0f, 0f, 0f, 0.68f));
        Button backgroundDimButton = backgroundDim.gameObject.AddComponent<Button>();
        ColorBlock dimColors = backgroundDimButton.colors;
        dimColors.normalColor = Color.white;
        dimColors.highlightedColor = Color.white;
        dimColors.pressedColor = Color.white;
        backgroundDimButton.colors = dimColors;
        backgroundDimButton.transition = Selectable.Transition.None;

        GameObject backpackPanelObject = CreateUiObject("BackpackPanel", backpackRootRect);
        RectTransform backpackPanelRect = backpackPanelObject.GetComponent<RectTransform>();
        SetAnchors(backpackPanelRect, new Vector2(0.08f, 0.12f), new Vector2(0.62f, 0.86f), Vector2.zero, Vector2.zero);
        Image backpackBg = backpackPanelObject.AddComponent<Image>();
        backpackBg.sprite = uiSprite;
        backpackBg.type = Image.Type.Sliced;
        backpackBg.color = new Color(0.09f, 0.09f, 0.09f, 0.96f);
        BackpackPanelUI backpackPanel = backpackPanelObject.GetComponent<BackpackPanelUI>();
        if (backpackPanel == null)
            backpackPanel = backpackPanelObject.AddComponent<BackpackPanelUI>();

        TextMeshProUGUI backpackTitle = CreateTmpText("Title", backpackPanelRect, fontAsset, 28, "背包", TextAlignmentOptions.Center);
        SetAnchors(backpackTitle.rectTransform, new Vector2(0.03f, 0.92f), new Vector2(0.97f, 0.985f), Vector2.zero, Vector2.zero);

        TextMeshProUGUI equipmentTitle = CreateTmpText("EquipmentTitle", backpackPanelRect, fontAsset, 22, "装备栏", TextAlignmentOptions.Left);
        SetAnchors(equipmentTitle.rectTransform, new Vector2(0.04f, 0.82f), new Vector2(0.3f, 0.89f), Vector2.zero, Vector2.zero);
        GameObject equipmentGrid = CreateUiObject("EquipmentGridRoot", backpackPanelRect);
        RectTransform equipmentGridRect = equipmentGrid.GetComponent<RectTransform>();
        SetAnchors(equipmentGridRect, new Vector2(0.04f, 0.61f), new Vector2(0.96f, 0.80f), Vector2.zero, Vector2.zero);
        GridLayoutGroup equipmentLayout = equipmentGrid.AddComponent<GridLayoutGroup>();
        equipmentLayout.cellSize = new Vector2(72f, 72f);
        equipmentLayout.spacing = new Vector2(8f, 8f);
        equipmentLayout.constraint = GridLayoutGroup.Constraint.FixedColumnCount;
        equipmentLayout.constraintCount = 4;

        TextMeshProUGUI normalTitle = CreateTmpText("NormalStorageTitle", backpackPanelRect, fontAsset, 22, "背包存储", TextAlignmentOptions.Left);
        SetAnchors(normalTitle.rectTransform, new Vector2(0.04f, 0.53f), new Vector2(0.32f, 0.60f), Vector2.zero, Vector2.zero);
        ScrollRect normalScroll = CreateScrollView("NormalStorageScrollView", backpackPanelRect, uiSprite, new Vector2(0.04f, 0.24f), new Vector2(0.96f, 0.52f), out RectTransform normalContentRect);
        GridLayoutGroup normalLayout = normalContentRect.gameObject.AddComponent<GridLayoutGroup>();
        normalLayout.cellSize = new Vector2(72f, 72f);
        normalLayout.spacing = new Vector2(8f, 8f);
        normalLayout.constraint = GridLayoutGroup.Constraint.FixedColumnCount;
        normalLayout.constraintCount = 6;
        ContentSizeFitter normalFitter = normalContentRect.gameObject.AddComponent<ContentSizeFitter>();
        normalFitter.horizontalFit = ContentSizeFitter.FitMode.Unconstrained;
        normalFitter.verticalFit = ContentSizeFitter.FitMode.PreferredSize;
        normalContentRect.name = "NormalStorageGridRoot";

        TextMeshProUGUI safeTitle = CreateTmpText("SafeBoxTitle", backpackPanelRect, fontAsset, 22, "保险箱", TextAlignmentOptions.Left);
        SetAnchors(safeTitle.rectTransform, new Vector2(0.04f, 0.16f), new Vector2(0.28f, 0.23f), Vector2.zero, Vector2.zero);
        GameObject safeGrid = CreateUiObject("SafeBoxGridRoot", backpackPanelRect);
        RectTransform safeGridRect = safeGrid.GetComponent<RectTransform>();
        SetAnchors(safeGridRect, new Vector2(0.04f, 0.03f), new Vector2(0.96f, 0.15f), Vector2.zero, Vector2.zero);
        GridLayoutGroup safeLayout = safeGrid.AddComponent<GridLayoutGroup>();
        safeLayout.cellSize = new Vector2(72f, 72f);
        safeLayout.spacing = new Vector2(8f, 8f);
        safeLayout.constraint = GridLayoutGroup.Constraint.FixedColumnCount;
        safeLayout.constraintCount = 6;

        SetPrivateField(backpackPanel, "slotPrefab", inventorySlotPrefab);
        SetPrivateField(backpackPanel, "equipmentGridRoot", equipmentGridRect);
        SetPrivateField(backpackPanel, "normalStorageGridRoot", normalContentRect);
        SetPrivateField(backpackPanel, "safeBoxGridRoot", safeGridRect);
        SetPrivateField(backpackPanel, "normalStorageScrollRect", normalScroll);

        GameObject warehousePanelObject = CreateUiObject("WarehousePanel", backpackRootRect);
        RectTransform warehouseRect = warehousePanelObject.GetComponent<RectTransform>();
        SetAnchors(warehouseRect, new Vector2(0.66f, 0.12f), new Vector2(0.92f, 0.86f), Vector2.zero, Vector2.zero);
        Image warehouseBg = warehousePanelObject.AddComponent<Image>();
        warehouseBg.sprite = uiSprite;
        warehouseBg.type = Image.Type.Sliced;
        warehouseBg.color = new Color(0.09f, 0.09f, 0.09f, 0.96f);
        WarehousePanelUI warehousePanel = warehousePanelObject.GetComponent<WarehousePanelUI>();
        if (warehousePanel == null)
            warehousePanel = warehousePanelObject.AddComponent<WarehousePanelUI>();
        TextMeshProUGUI warehouseTitle = CreateTmpText("Title", warehouseRect, fontAsset, 28, "仓库", TextAlignmentOptions.Center);
        SetAnchors(warehouseTitle.rectTransform, new Vector2(0.03f, 0.92f), new Vector2(0.97f, 0.985f), Vector2.zero, Vector2.zero);
        ScrollRect warehouseScroll = CreateScrollView("WarehouseScrollView", warehouseRect, uiSprite, new Vector2(0.05f, 0.03f), new Vector2(0.95f, 0.90f), out RectTransform warehouseContentRect);
        GridLayoutGroup warehouseLayout = warehouseContentRect.gameObject.AddComponent<GridLayoutGroup>();
        warehouseLayout.cellSize = new Vector2(72f, 72f);
        warehouseLayout.spacing = new Vector2(8f, 8f);
        warehouseLayout.constraint = GridLayoutGroup.Constraint.FixedColumnCount;
        warehouseLayout.constraintCount = 3;
        ContentSizeFitter warehouseFitter = warehouseContentRect.gameObject.AddComponent<ContentSizeFitter>();
        warehouseFitter.horizontalFit = ContentSizeFitter.FitMode.Unconstrained;
        warehouseFitter.verticalFit = ContentSizeFitter.FitMode.PreferredSize;
        warehouseContentRect.name = "GridRoot";

        SetPrivateField(warehousePanel, "slotPrefab", inventorySlotPrefab);
        SetPrivateField(warehousePanel, "gridRoot", warehouseContentRect);
        SetPrivateField(warehousePanel, "scrollRect", warehouseScroll);

        GameObject discardZoneObject = CreateUiObject("DiscardZone", backpackRootRect);
        RectTransform discardRect = discardZoneObject.GetComponent<RectTransform>();
        SetAnchors(discardRect, new Vector2(0.69f, 0.03f), new Vector2(0.91f, 0.10f), Vector2.zero, Vector2.zero);
        Image discardImage = discardZoneObject.AddComponent<Image>();
        discardImage.sprite = uiSprite;
        discardImage.type = Image.Type.Sliced;
        discardImage.color = new Color(0.5f, 0.2f, 0.2f, 0.3f);
        DiscardZoneUI discardZone = discardZoneObject.GetComponent<DiscardZoneUI>();
        if (discardZone == null)
            discardZone = discardZoneObject.AddComponent<DiscardZoneUI>();
        SetPrivateField(discardZone, "zoneImage", discardImage);
        TextMeshProUGUI discardText = CreateTmpText("Label", discardRect, fontAsset, 22, "拖到这里丢弃", TextAlignmentOptions.Center);
        SetAnchors(discardText.rectTransform, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);

        GameObject tooltipObject = CreateTooltipPanel(backpackRootRect, uiSprite, fontAsset);
        TooltipUI tooltip = tooltipObject.GetComponent<TooltipUI>();

        GameObject amountSelectObject = PrefabUtility.InstantiatePrefab(amountSelectPrefab) as GameObject;
        if (amountSelectObject == null)
            amountSelectObject = Object.Instantiate(amountSelectPrefab);
        amountSelectObject.name = "AmountSelectPanel";
        amountSelectObject.transform.SetParent(backpackRootRect, false);
        RectTransform amountSelectRect = amountSelectObject.transform as RectTransform;
        SetAnchors(amountSelectRect, new Vector2(0.37f, 0.32f), new Vector2(0.63f, 0.55f), Vector2.zero, Vector2.zero);
        AmountSelectPanelUI amountSelect = amountSelectObject.GetComponent<AmountSelectPanelUI>();

        GameObject contextMenuObject = PrefabUtility.InstantiatePrefab(contextMenuPrefab) as GameObject;
        if (contextMenuObject == null)
            contextMenuObject = Object.Instantiate(contextMenuPrefab);
        contextMenuObject.name = "ContextMenuPanel";
        contextMenuObject.transform.SetParent(backpackRootRect, false);
        RectTransform contextMenuRect = contextMenuObject.transform as RectTransform;
        SetAnchors(contextMenuRect, new Vector2(0f, 0f), new Vector2(0f, 0f), Vector2.zero, new Vector2(220f, 160f));
        ContextMenuPanelUI contextMenu = contextMenuObject.GetComponent<ContextMenuPanelUI>();

        GameObject externalDragGhost = CreateUiObject("ExternalDragGhost", backpackRootRect);
        RectTransform externalDragRect = externalDragGhost.GetComponent<RectTransform>();
        externalDragRect.sizeDelta = new Vector2(72f, 72f);
        Image externalDragImage = externalDragGhost.AddComponent<Image>();
        externalDragImage.raycastTarget = false;
        externalDragGhost.SetActive(false);

        backpackUIManager = canvas.GetComponent<BackpackUIManager>();
        if (backpackUIManager == null)
            backpackUIManager = canvas.gameObject.AddComponent<BackpackUIManager>();
        SetPrivateField(backpackUIManager, "backpackCanvas", canvas);
        SetPrivateField(backpackUIManager, "backpackPanel", backpackPanel);
        SetPrivateField(backpackUIManager, "warehousePanel", warehousePanel);
        SetPrivateField(backpackUIManager, "discardZone", discardZone);
        SetPrivateField(backpackUIManager, "amountSelectPanel", amountSelect);
        SetPrivateField(backpackUIManager, "contextMenuPanel", contextMenu);
        SetPrivateField(backpackUIManager, "tooltipPanel", tooltip);
        SetPrivateField(backpackUIManager, "fullBagHint", fullBagHint);
        SetPrivateField(backpackUIManager, "worldItemPrefab", worldItemPrefab);
        SetPrivateField(backpackUIManager, "externalDragGhostImage", externalDragImage);
        SetPrivateField(backpackUIManager, "externalDragGhostRect", externalDragRect);
        SetPrivateField(backpackUIManager, "backgroundDimButton", backgroundDimButton);
        SetPrivateField(backpackUIManager, "backpackRoot", backpackRootObj);

        canvas.gameObject.SetActive(true);
        warehousePanelObject.SetActive(true);
        tooltipObject.SetActive(true);
        amountSelectObject.SetActive(true);
        contextMenuObject.SetActive(true);
        backgroundDim.transform.SetAsFirstSibling();
    }

    private static GameObject CreateInventorySlotPrefab(Sprite uiSprite, TMP_FontAsset fontAsset)
    {
        GameObject existing = AssetDatabase.LoadAssetAtPath<GameObject>(InventorySlotPrefabPath);
        if (existing != null)
            return existing;

        GameObject root = new GameObject("InventorySlotUI", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image), typeof(LayoutElement), typeof(InventorySlotUI));
        RectTransform rect = root.GetComponent<RectTransform>();
        rect.sizeDelta = new Vector2(72f, 72f);
        Image background = root.GetComponent<Image>();
        background.sprite = uiSprite;
        background.type = Image.Type.Sliced;
        background.color = new Color(0.22f, 0.22f, 0.22f, 0.95f);
        LayoutElement layout = root.GetComponent<LayoutElement>();
        layout.preferredWidth = 72f;
        layout.preferredHeight = 72f;
        GameObject iconObject = CreateUiObject("Icon", rect);
        RectTransform iconRect = iconObject.GetComponent<RectTransform>();
        SetAnchors(iconRect, new Vector2(0.15f, 0.15f), new Vector2(0.85f, 0.85f), Vector2.zero, Vector2.zero);
        Image iconImage = iconObject.AddComponent<Image>();
        iconImage.sprite = uiSprite;
        iconImage.preserveAspect = true;
        iconImage.enabled = false;
        TextMeshProUGUI countText = CreateTmpText("CountText", rect, fontAsset, 20, string.Empty, TextAlignmentOptions.BottomRight);
        SetAnchors(countText.rectTransform, new Vector2(0.05f, 0.05f), new Vector2(0.95f, 0.35f), Vector2.zero, Vector2.zero);
        InventorySlotUI slotUI = root.GetComponent<InventorySlotUI>();
        SetPrivateField(slotUI, "iconImage", iconImage);
        SetPrivateField(slotUI, "countText", countText);
        SetPrivateField(slotUI, "borderImage", background);
        GameObject prefab = PrefabUtility.SaveAsPrefabAsset(root, InventorySlotPrefabPath);
        Object.DestroyImmediate(root);
        return prefab;
    }

    private static GameObject CreateQuickBarSlotPrefab(Sprite uiSprite, TMP_FontAsset fontAsset)
    {
        GameObject existing = AssetDatabase.LoadAssetAtPath<GameObject>(QuickBarSlotPrefabPath);
        if (existing != null)
            return existing;

        GameObject root = new GameObject("QuickBarSlotUI", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image), typeof(LayoutElement), typeof(QuickBarSlotUI));
        RectTransform rect = root.GetComponent<RectTransform>();
        rect.sizeDelta = new Vector2(72f, 72f);
        Image background = root.GetComponent<Image>();
        background.sprite = uiSprite;
        background.type = Image.Type.Sliced;
        background.color = new Color(0.22f, 0.22f, 0.22f, 0.95f);
        LayoutElement layout = root.GetComponent<LayoutElement>();
        layout.preferredWidth = 72f;
        layout.preferredHeight = 72f;
        GameObject iconObject = CreateUiObject("Icon", rect);
        RectTransform iconRect = iconObject.GetComponent<RectTransform>();
        SetAnchors(iconRect, new Vector2(0.15f, 0.15f), new Vector2(0.85f, 0.85f), Vector2.zero, Vector2.zero);
        Image iconImage = iconObject.AddComponent<Image>();
        iconImage.sprite = uiSprite;
        iconImage.preserveAspect = true;
        iconImage.enabled = false;
        TextMeshProUGUI countText = CreateTmpText("CountText", rect, fontAsset, 20, string.Empty, TextAlignmentOptions.BottomRight);
        SetAnchors(countText.rectTransform, new Vector2(0.05f, 0.05f), new Vector2(0.95f, 0.35f), Vector2.zero, Vector2.zero);
        GameObject expiredOverlayObject = CreateUiObject("ExpiredOverlay", rect);
        RectTransform expiredRect = expiredOverlayObject.GetComponent<RectTransform>();
        SetAnchors(expiredRect, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
        Image expiredImage = expiredOverlayObject.AddComponent<Image>();
        expiredImage.sprite = uiSprite;
        expiredImage.type = Image.Type.Sliced;
        expiredImage.color = new Color(0f, 0f, 0f, 0.45f);
        TextMeshProUGUI expiredText = CreateTmpText("ExpiredText", expiredRect, fontAsset, 18, "耗尽", TextAlignmentOptions.Center);
        SetAnchors(expiredText.rectTransform, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
        expiredOverlayObject.SetActive(false);
        QuickBarSlotUI slotUI = root.GetComponent<QuickBarSlotUI>();
        SetPrivateField(slotUI, "iconImage", iconImage);
        SetPrivateField(slotUI, "countText", countText);
        SetPrivateField(slotUI, "borderImage", background);
        SetPrivateField(slotUI, "expiredOverlay", expiredOverlayObject);
        GameObject prefab = PrefabUtility.SaveAsPrefabAsset(root, QuickBarSlotPrefabPath);
        Object.DestroyImmediate(root);
        return prefab;
    }

    private static GameObject CreateAmountSelectPanelPrefab(Sprite uiSprite, TMP_FontAsset fontAsset)
    {
        GameObject existing = AssetDatabase.LoadAssetAtPath<GameObject>(AmountSelectPrefabPath);
        if (existing != null)
            return existing;

        GameObject root = new GameObject("AmountSelectPanelUI", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image), typeof(AmountSelectPanelUI));
        RectTransform rect = root.GetComponent<RectTransform>();
        rect.sizeDelta = new Vector2(520f, 280f);
        Image background = root.GetComponent<Image>();
        background.sprite = uiSprite;
        background.type = Image.Type.Sliced;
        background.color = new Color(0.1f, 0.1f, 0.1f, 0.96f);

        TextMeshProUGUI title = CreateTmpText("Title", rect, fontAsset, 26, "选择数量", TextAlignmentOptions.Center);
        SetAnchors(title.rectTransform, new Vector2(0.05f, 0.78f), new Vector2(0.95f, 0.95f), Vector2.zero, Vector2.zero);

        TMP_InputField inputField = CreateTmpInputField(rect, uiSprite, fontAsset, "AmountInput");
        RectTransform inputRect = inputField.transform as RectTransform;
        SetAnchors(inputRect, new Vector2(0.1f, 0.53f), new Vector2(0.55f, 0.72f), Vector2.zero, Vector2.zero);

        GameObject sliderRoot = CreateUiObject("AmountSlider", rect);
        RectTransform sliderRect = sliderRoot.GetComponent<RectTransform>();
        SetAnchors(sliderRect, new Vector2(0.1f, 0.33f), new Vector2(0.9f, 0.47f), Vector2.zero, Vector2.zero);
        Slider slider = CreateSlider(sliderRoot, uiSprite);

        Button maxButton = CreateButton("MaxButton", rect, uiSprite, fontAsset, "最大");
        SetAnchors(maxButton.GetComponent<RectTransform>(), new Vector2(0.62f, 0.53f), new Vector2(0.9f, 0.72f), Vector2.zero, Vector2.zero);

        Button confirmButton = CreateButton("ConfirmButton", rect, uiSprite, fontAsset, "确认");
        SetAnchors(confirmButton.GetComponent<RectTransform>(), new Vector2(0.1f, 0.08f), new Vector2(0.45f, 0.24f), Vector2.zero, Vector2.zero);
        Button cancelButton = CreateButton("CancelButton", rect, uiSprite, fontAsset, "取消");
        SetAnchors(cancelButton.GetComponent<RectTransform>(), new Vector2(0.55f, 0.08f), new Vector2(0.9f, 0.24f), Vector2.zero, Vector2.zero);

        AmountSelectPanelUI panel = root.GetComponent<AmountSelectPanelUI>();
        SetPrivateField(panel, "amountInput", inputField);
        SetPrivateField(panel, "confirmButton", confirmButton);
        SetPrivateField(panel, "cancelButton", cancelButton);
        SetPrivateField(panel, "maxButton", maxButton);
        SetPrivateField(panel, "amountSlider", slider);

        GameObject prefab = PrefabUtility.SaveAsPrefabAsset(root, AmountSelectPrefabPath);
        Object.DestroyImmediate(root);
        return prefab;
    }

    private static GameObject CreateContextMenuPanelPrefab(Sprite uiSprite, TMP_FontAsset fontAsset)
    {
        GameObject existing = AssetDatabase.LoadAssetAtPath<GameObject>(ContextMenuPrefabPath);
        if (existing != null)
            return existing;

        GameObject root = new GameObject("ContextMenuPanelUI", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image), typeof(VerticalLayoutGroup), typeof(ContentSizeFitter), typeof(ContextMenuPanelUI));
        RectTransform rect = root.GetComponent<RectTransform>();
        rect.sizeDelta = new Vector2(220f, 160f);
        Image background = root.GetComponent<Image>();
        background.sprite = uiSprite;
        background.type = Image.Type.Sliced;
        background.color = new Color(0.1f, 0.1f, 0.1f, 0.96f);
        VerticalLayoutGroup layout = root.GetComponent<VerticalLayoutGroup>();
        layout.padding = new RectOffset(10, 10, 10, 10);
        layout.spacing = 8f;
        layout.childControlWidth = true;
        layout.childControlHeight = false;
        layout.childForceExpandWidth = true;
        layout.childForceExpandHeight = false;
        ContentSizeFitter fitter = root.GetComponent<ContentSizeFitter>();
        fitter.horizontalFit = ContentSizeFitter.FitMode.Unconstrained;
        fitter.verticalFit = ContentSizeFitter.FitMode.PreferredSize;

        Button discardButton = CreateButton("DiscardButton", rect, uiSprite, fontAsset, "丢弃");
        discardButton.GetComponent<LayoutElement>().preferredHeight = 40f;
        Button useButton = CreateButton("UseButton", rect, uiSprite, fontAsset, "使用");
        useButton.GetComponent<LayoutElement>().preferredHeight = 40f;
        Button cancelButton = CreateButton("CancelButton", rect, uiSprite, fontAsset, "取消");
        cancelButton.GetComponent<LayoutElement>().preferredHeight = 40f;

        ContextMenuPanelUI panel = root.GetComponent<ContextMenuPanelUI>();
        SetPrivateField(panel, "discardButton", discardButton);
        SetPrivateField(panel, "useButton", useButton);
        SetPrivateField(panel, "cancelButton", cancelButton);
        SetPrivateField(panel, "rectTransform", rect);

        GameObject prefab = PrefabUtility.SaveAsPrefabAsset(root, ContextMenuPrefabPath);
        Object.DestroyImmediate(root);
        return prefab;
    }

    private static GameObject CreateWorldItemPrefab(Sprite sprite)
    {
        GameObject existing = AssetDatabase.LoadAssetAtPath<GameObject>(WorldPrefabPath);
        if (existing != null)
            return existing;

        GameObject root = new GameObject("WorldItem", typeof(SpriteRenderer), typeof(CircleCollider2D), typeof(Rigidbody2D), typeof(WorldItem));
        SpriteRenderer spriteRenderer = root.GetComponent<SpriteRenderer>();
        spriteRenderer.sprite = sprite;
        spriteRenderer.sortingOrder = 2;
        CircleCollider2D collider2D = root.GetComponent<CircleCollider2D>();
        collider2D.isTrigger = true;
        collider2D.radius = 1.5f;
        Rigidbody2D rigidbody2D = root.GetComponent<Rigidbody2D>();
        rigidbody2D.gravityScale = 0f;
        rigidbody2D.bodyType = RigidbodyType2D.Kinematic;
        WorldItem worldItem = root.GetComponent<WorldItem>();
        worldItem.spriteRenderer = spriteRenderer;
        worldItem.pickupRadius = 1.5f;
        GameObject prefab = PrefabUtility.SaveAsPrefabAsset(root, WorldPrefabPath);
        Object.DestroyImmediate(root);
        return prefab;
    }

    private static GameObject CreateTooltipPanel(RectTransform parent, Sprite uiSprite, TMP_FontAsset fontAsset)
    {
        GameObject root = CreateUiObject("TooltipPanel", parent);
        RectTransform rect = root.GetComponent<RectTransform>();
        rect.sizeDelta = new Vector2(340f, 220f);
        Image background = root.AddComponent<Image>();
        background.sprite = uiSprite;
        background.type = Image.Type.Sliced;
        background.color = new Color(0.08f, 0.08f, 0.08f, 0.95f);
        TooltipUI tooltip = root.GetComponent<TooltipUI>();
        if (tooltip == null)
            tooltip = root.AddComponent<TooltipUI>();

        TextMeshProUGUI nameText = CreateTmpText("NameText", rect, fontAsset, 24, "物品名", TextAlignmentOptions.Left);
        SetAnchors(nameText.rectTransform, new Vector2(0.05f, 0.78f), new Vector2(0.95f, 0.94f), Vector2.zero, Vector2.zero);
        TextMeshProUGUI typeText = CreateTmpText("TypeText", rect, fontAsset, 18, "类型", TextAlignmentOptions.Left);
        SetAnchors(typeText.rectTransform, new Vector2(0.05f, 0.64f), new Vector2(0.95f, 0.78f), Vector2.zero, Vector2.zero);
        TextMeshProUGUI descText = CreateTmpText("DescText", rect, fontAsset, 18, "描述", TextAlignmentOptions.TopLeft);
        SetAnchors(descText.rectTransform, new Vector2(0.05f, 0.34f), new Vector2(0.95f, 0.64f), Vector2.zero, Vector2.zero);
        descText.textWrappingMode = TextWrappingModes.Normal;
        TextMeshProUGUI statsText = CreateTmpText("StatsText", rect, fontAsset, 18, "属性", TextAlignmentOptions.TopLeft);
        SetAnchors(statsText.rectTransform, new Vector2(0.05f, 0.06f), new Vector2(0.95f, 0.32f), Vector2.zero, Vector2.zero);
        statsText.textWrappingMode = TextWrappingModes.Normal;

        SetPrivateField(tooltip, "nameText", nameText);
        SetPrivateField(tooltip, "typeText", typeText);
        SetPrivateField(tooltip, "descText", descText);
        SetPrivateField(tooltip, "statsText", statsText);
        SetPrivateField(tooltip, "rectTransform", rect);
        root.SetActive(false);
        return root;
    }

    private static ScrollRect CreateScrollView(string name, RectTransform parent, Sprite uiSprite, Vector2 anchorMin, Vector2 anchorMax, out RectTransform contentRect)
    {
        GameObject scrollView = CreateUiObject(name, parent);
        RectTransform scrollRect = scrollView.GetComponent<RectTransform>();
        SetAnchors(scrollRect, anchorMin, anchorMax, Vector2.zero, Vector2.zero);
        Image background = scrollView.AddComponent<Image>();
        background.sprite = uiSprite;
        background.type = Image.Type.Sliced;
        background.color = new Color(0.15f, 0.15f, 0.15f, 0.75f);
        ScrollRect component = scrollView.AddComponent<ScrollRect>();
        component.horizontal = false;
        component.vertical = true;
        component.movementType = ScrollRect.MovementType.Clamped;
        component.scrollSensitivity = 24f;

        GameObject viewport = CreateUiObject("Viewport", scrollRect);
        RectTransform viewportRect = viewport.GetComponent<RectTransform>();
        SetAnchors(viewportRect, Vector2.zero, Vector2.one, new Vector2(8f, 8f), new Vector2(-8f, -8f));
        Image viewportImage = viewport.AddComponent<Image>();
        viewportImage.sprite = uiSprite;
        viewportImage.type = Image.Type.Sliced;
        viewportImage.color = new Color(1f, 1f, 1f, 0.04f);
        viewport.AddComponent<Mask>().showMaskGraphic = false;

        GameObject content = CreateUiObject("Content", viewportRect);
        contentRect = content.GetComponent<RectTransform>();
        contentRect.anchorMin = new Vector2(0f, 1f);
        contentRect.anchorMax = new Vector2(1f, 1f);
        contentRect.pivot = new Vector2(0.5f, 1f);
        contentRect.anchoredPosition = Vector2.zero;
        contentRect.sizeDelta = new Vector2(0f, 0f);

        component.viewport = viewportRect;
        component.content = contentRect;
        return component;
    }

    private static TMP_InputField CreateTmpInputField(RectTransform parent, Sprite uiSprite, TMP_FontAsset fontAsset, string name)
    {
        GameObject root = CreateUiObject(name, parent);
        Image background = root.AddComponent<Image>();
        background.sprite = uiSprite;
        background.type = Image.Type.Sliced;
        background.color = new Color(0.19f, 0.19f, 0.19f, 0.96f);
        TMP_InputField inputField = root.AddComponent<TMP_InputField>();

        GameObject textViewport = CreateUiObject("Text Area", root.transform as RectTransform);
        RectTransform viewportRect = textViewport.GetComponent<RectTransform>();
        SetAnchors(viewportRect, Vector2.zero, Vector2.one, new Vector2(12f, 6f), new Vector2(-12f, -6f));
        RectMask2D viewportMask = textViewport.AddComponent<RectMask2D>();
        viewportMask.padding = Vector4.zero;

        TextMeshProUGUI text = CreateTmpText("Text", viewportRect, fontAsset, 24, string.Empty, TextAlignmentOptions.Left);
        SetAnchors(text.rectTransform, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
        text.textWrappingMode = TextWrappingModes.NoWrap;

        TextMeshProUGUI placeholder = CreateTmpText("Placeholder", viewportRect, fontAsset, 24, "输入数量", TextAlignmentOptions.Left);
        SetAnchors(placeholder.rectTransform, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
        placeholder.color = new Color(1f, 1f, 1f, 0.45f);

        inputField.textViewport = viewportRect;
        inputField.textComponent = text;
        inputField.placeholder = placeholder;
        inputField.pointSize = 24f;
        inputField.contentType = TMP_InputField.ContentType.IntegerNumber;
        inputField.characterValidation = TMP_InputField.CharacterValidation.Integer;
        inputField.lineType = TMP_InputField.LineType.SingleLine;
        return inputField;
    }

    private static Slider CreateSlider(GameObject root, Sprite uiSprite)
    {
        Image background = root.AddComponent<Image>();
        background.sprite = uiSprite;
        background.type = Image.Type.Sliced;
        background.color = new Color(0.2f, 0.2f, 0.2f, 0.9f);
        Slider slider = root.AddComponent<Slider>();
        slider.transition = Selectable.Transition.None;
        slider.minValue = 1f;
        slider.maxValue = 99f;
        slider.value = 1f;
        slider.wholeNumbers = true;

        GameObject fillArea = CreateUiObject("Fill Area", root.transform as RectTransform);
        RectTransform fillAreaRect = fillArea.GetComponent<RectTransform>();
        SetAnchors(fillAreaRect, new Vector2(0.03f, 0.2f), new Vector2(0.97f, 0.8f), Vector2.zero, Vector2.zero);
        GameObject fill = CreateUiObject("Fill", fillAreaRect);
        RectTransform fillRect = fill.GetComponent<RectTransform>();
        SetAnchors(fillRect, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
        Image fillImage = fill.AddComponent<Image>();
        fillImage.sprite = uiSprite;
        fillImage.type = Image.Type.Filled;
        fillImage.fillMethod = Image.FillMethod.Horizontal;
        fillImage.color = new Color(0.2f, 0.63f, 0.95f, 0.95f);
        slider.fillRect = fillRect;
        slider.targetGraphic = fillImage;
        return slider;
    }

    private static Button CreateButton(string name, RectTransform parent, Sprite uiSprite, TMP_FontAsset fontAsset, string label)
    {
        GameObject root = CreateUiObject(name, parent);
        root.AddComponent<LayoutElement>().preferredHeight = 44f;
        Image image = root.AddComponent<Image>();
        image.sprite = uiSprite;
        image.type = Image.Type.Sliced;
        image.color = new Color(0.2f, 0.2f, 0.2f, 0.96f);
        Button button = root.AddComponent<Button>();
        ColorBlock colors = button.colors;
        colors.normalColor = Color.white;
        colors.highlightedColor = new Color(0.9f, 0.9f, 0.9f, 1f);
        colors.pressedColor = new Color(0.8f, 0.8f, 0.8f, 1f);
        colors.selectedColor = Color.white;
        button.colors = colors;
        TextMeshProUGUI text = CreateTmpText("Text", root.transform as RectTransform, fontAsset, 22, label, TextAlignmentOptions.Center);
        SetAnchors(text.rectTransform, Vector2.zero, Vector2.one, new Vector2(8f, 4f), new Vector2(-8f, -4f));
        return button;
    }

    private static Image CreateFullScreenImage(string name, RectTransform parent, Sprite sprite, Color color)
    {
        GameObject root = CreateUiObject(name, parent);
        RectTransform rect = root.GetComponent<RectTransform>();
        SetAnchors(rect, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
        Image image = root.AddComponent<Image>();
        image.sprite = sprite;
        image.type = Image.Type.Sliced;
        image.color = color;
        return image;
    }

    private static TextMeshProUGUI CreateTmpText(string name, RectTransform parent, TMP_FontAsset fontAsset, float fontSize, string text, TextAlignmentOptions alignment)
    {
        GameObject root = CreateUiObject(name, parent);
        TextMeshProUGUI label = root.AddComponent<TextMeshProUGUI>();
        label.font = fontAsset;
        label.fontSize = fontSize;
        label.text = text;
        label.color = Color.white;
        label.alignment = alignment;
        return label;
    }

    private static GameObject CreateUiObject(string name, RectTransform parent)
    {
        GameObject root = new GameObject(name, typeof(RectTransform));
        RectTransform rect = root.GetComponent<RectTransform>();
        rect.SetParent(parent, false);
        rect.localScale = Vector3.one;
        rect.localRotation = Quaternion.identity;
        rect.anchoredPosition3D = Vector3.zero;
        return root;
    }

    private static void SetAnchors(RectTransform rect, Vector2 anchorMin, Vector2 anchorMax, Vector2 offsetMin, Vector2 offsetMax)
    {
        rect.anchorMin = anchorMin;
        rect.anchorMax = anchorMax;
        rect.offsetMin = offsetMin;
        rect.offsetMax = offsetMax;
    }

    private static void ClearChildren(RectTransform parent)
    {
        for (int i = parent.childCount - 1; i >= 0; i--)
            Object.DestroyImmediate(parent.GetChild(i).gameObject);
    }

    private static void SetPrivateField(object target, string fieldName, object value)
    {
        if (target == null)
            return;

        FieldInfo field = target.GetType().GetField(fieldName, BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public);
        if (field != null)
            field.SetValue(target, value);
    }
}
