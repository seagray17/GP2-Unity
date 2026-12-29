#if UNITY_EDITOR
using TMPro;
using UnityEditor;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

public static class MiningGameUIBuilder
{
    private const string MenuPath = "Tools/Mining Game UI/Build HUD From Spec";

    [MenuItem(MenuPath)]
    public static void BuildHUD()
    {
        EnsureEventSystem();

        GameObject existing = GameObject.Find("MiningHUD_Canvas");
        if (existing != null)
        {
            Undo.DestroyObjectImmediate(existing);
        }

        GameObject canvasObj = new GameObject("MiningHUD_Canvas", typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
        Undo.RegisterCreatedObjectUndo(canvasObj, "Create Mining HUD Canvas");

        Canvas canvas = canvasObj.GetComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.pixelPerfect = false;

        CanvasScaler scaler = canvasObj.GetComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1280f, 720f);
        scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.MatchWidthOrHeight;
        scaler.matchWidthOrHeight = 0.5f;

        GraphicRaycaster raycaster = canvasObj.GetComponent<GraphicRaycaster>();
        raycaster.ignoreReversedGraphics = true;
        raycaster.blockingObjects = GraphicRaycaster.BlockingObjects.None;

        BuildTopHUD(canvasObj.transform);
        BuildLeftHUD(canvasObj.transform);
        BuildRightHUD(canvasObj.transform);
        BuildBottomHUD(canvasObj.transform);
        BuildWorldUISamples();

        Selection.activeGameObject = canvasObj;
        Debug.Log("[MiningGameUIBuilder] 1280x720 Mining Game HUD 및 World Space UI 샘플 생성이 완료되었습니다.");
    }

    private static void EnsureEventSystem()
    {
        if (Object.FindObjectOfType<EventSystem>() != null)
        {
            return;
        }

        GameObject es = new GameObject("EventSystem", typeof(EventSystem), typeof(StandaloneInputModule));
        Undo.RegisterCreatedObjectUndo(es, "Create EventSystem");
    }

    private static void BuildTopHUD(Transform parent)
    {
        RectTransform hudTop = CreateRect("HUD_Top", parent);
        SetAnchors(hudTop, new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(0.5f, 1f));
        hudTop.anchoredPosition = Vector2.zero;
        hudTop.sizeDelta = new Vector2(0f, 72f);
        AddImage(hudTop.gameObject, Hex("#0B0B0C", 0.90f), false);

        RectTransform moodBar = CreateRect("MoodBar", hudTop);
        SetAnchors(moodBar, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(0f, 1f));
        moodBar.anchoredPosition = new Vector2(18f, -18f);
        moodBar.sizeDelta = new Vector2(260f, 36f);
        HorizontalLayoutGroup moodLayout = moodBar.gameObject.AddComponent<HorizontalLayoutGroup>();
        moodLayout.spacing = 20f;
        moodLayout.childAlignment = TextAnchor.MiddleLeft;
        moodLayout.childControlWidth = false;
        moodLayout.childControlHeight = false;
        moodLayout.childForceExpandWidth = false;
        moodLayout.childForceExpandHeight = false;

        for (int i = 1; i <= 5; i++)
        {
            RectTransform slot = CreateRect($"MoodSlot_0{i}", moodBar);
            slot.sizeDelta = new Vector2(36f, 36f);
            Image img = AddImage(slot.gameObject, Hex("#5C5C5C", 1f), true);
            img.preserveAspect = true;
            Button btn = slot.gameObject.AddComponent<Button>();
            btn.transition = Selectable.Transition.ColorTint;
            btn.targetGraphic = img;
        }

        RectTransform resourceBar = CreateRect("ResourceBar", hudTop);
        SetAnchors(resourceBar, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0.5f, 1f));
        resourceBar.anchoredPosition = new Vector2(40f, -15f);
        resourceBar.sizeDelta = new Vector2(520f, 42f);
        HorizontalLayoutGroup resLayout = resourceBar.gameObject.AddComponent<HorizontalLayoutGroup>();
        resLayout.spacing = 24f;
        resLayout.childAlignment = TextAnchor.MiddleCenter;
        resLayout.childControlWidth = false;
        resLayout.childControlHeight = false;
        resLayout.childForceExpandWidth = false;
        resLayout.childForceExpandHeight = false;

        CreateStatPill("Stat_MiningPower", resourceBar, 166f, Hex("#FFD24D", 1f), "채광력", "1");
        CreateStatPill("Stat_Gold", resourceBar, 148f, Hex("#F2B629", 1f), null, "0");
        CreateStatPill("Stat_Gem", resourceBar, 148f, Hex("#2994FF", 1f), null, "0");

        RectTransform sysMenu = CreateRect("SystemMenu", hudTop);
        SetAnchors(sysMenu, new Vector2(1f, 1f), new Vector2(1f, 1f), new Vector2(1f, 1f));
        sysMenu.anchoredPosition = new Vector2(-24f, -18f);
        sysMenu.sizeDelta = new Vector2(132f, 36f);
        HorizontalLayoutGroup sysLayout = sysMenu.gameObject.AddComponent<HorizontalLayoutGroup>();
        sysLayout.spacing = 14f;
        sysLayout.childAlignment = TextAnchor.MiddleRight;
        sysLayout.childControlWidth = false;
        sysLayout.childControlHeight = false;
        sysLayout.childForceExpandWidth = false;
        sysLayout.childForceExpandHeight = false;

        string[] sysNames = { "Btn_More", "Btn_Party", "Btn_Exit" };
        foreach (string name in sysNames)
        {
            RectTransform btnRect = CreateRect(name, sysMenu);
            btnRect.sizeDelta = new Vector2(34f, 34f);
            Image img = AddImage(btnRect.gameObject, Hex("#FFFFFF", 0.9f), true);
            Button btn = btnRect.gameObject.AddComponent<Button>();
            btn.targetGraphic = img;
        }
    }

    private static void CreateStatPill(string name, Transform parent, float width, Color iconColor, string label, string value)
    {
        RectTransform pill = CreateRect(name, parent);
        pill.sizeDelta = new Vector2(width, 36f);
        AddImage(pill.gameObject, Hex("#221C17", 0.95f), false);

        RectTransform icon = CreateRect("Icon", pill);
        SetAnchors(icon, new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(0.5f, 0.5f));
        float iconSize = label != null ? 36f : 32f;
        icon.sizeDelta = new Vector2(iconSize, iconSize);
        icon.anchoredPosition = new Vector2(16f, 0f);
        AddImage(icon.gameObject, iconColor, false);

        if (label != null)
        {
            RectTransform labelRect = CreateRect("Label", pill);
            SetAnchors(labelRect, new Vector2(0f, 0f), new Vector2(0f, 1f), new Vector2(0f, 0.5f));
            labelRect.anchoredPosition = new Vector2(40f, 0f);
            labelRect.sizeDelta = new Vector2(60f, 0f);
            CreateTMP("LabelText", labelRect, label, 13f, FontStyles.Bold, Hex("#D9CBB8", 1f), TextAlignmentOptions.Center);
        }

        RectTransform valRect = CreateRect("Value", pill);
        SetAnchors(valRect, new Vector2(1f, 0f), new Vector2(1f, 1f), new Vector2(1f, 0.5f));
        valRect.anchoredPosition = new Vector2(-10f, 0f);
        valRect.sizeDelta = new Vector2(label != null ? 54f : 96f, 0f);
        CreateTMP("ValueText", valRect, value, 16f, FontStyles.Bold, Color.white, TextAlignmentOptions.Center);
    }

    private static void BuildLeftHUD(Transform parent)
    {
        RectTransform hudLeft = CreateRect("HUD_Left", parent);
        SetAnchors(hudLeft, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(0f, 1f));
        hudLeft.anchoredPosition = new Vector2(22f, -86f);
        hudLeft.sizeDelta = new Vector2(260f, 156f);

        RectTransform topRow = CreateRect("TopIconRow", hudLeft);
        SetAnchors(topRow, new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(0f, 1f));
        topRow.anchoredPosition = Vector2.zero;
        topRow.sizeDelta = new Vector2(0f, 32f);
        HorizontalLayoutGroup rowLayout = topRow.gameObject.AddComponent<HorizontalLayoutGroup>();
        rowLayout.spacing = 28f;
        rowLayout.childAlignment = TextAnchor.MiddleLeft;
        rowLayout.childControlWidth = false;
        rowLayout.childControlHeight = false;
        rowLayout.childForceExpandWidth = false;
        rowLayout.childForceExpandHeight = false;

        RectTransform chatBtn = CreateRect("Btn_Chat", topRow);
        chatBtn.sizeDelta = new Vector2(34f, 26f);
        Image chatImg = AddImage(chatBtn.gameObject, Color.white, true);
        chatBtn.gameObject.AddComponent<Button>().targetGraphic = chatImg;

        RectTransform partyBtn = CreateRect("Btn_PartyCount", topRow);
        partyBtn.sizeDelta = new Vector2(28f, 28f);
        Image partyImg = AddImage(partyBtn.gameObject, Color.white, true);
        partyBtn.gameObject.AddComponent<Button>().targetGraphic = partyImg;
        RectTransform badgeRect = CreateRect("CountBadge", partyBtn);
        SetAnchors(badgeRect, new Vector2(1f, 0f), new Vector2(1f, 0f), new Vector2(0.5f, 0.5f));
        badgeRect.sizeDelta = new Vector2(28f, 16f);
        badgeRect.anchoredPosition = new Vector2(8f, 2f);
        CreateTMP("Text", badgeRect, "26", 12f, FontStyles.Bold, Color.white, TextAlignmentOptions.Center);

        RectTransform muteBtn = CreateRect("Btn_MuteDrop", topRow);
        muteBtn.sizeDelta = new Vector2(28f, 28f);
        Image muteImg = AddImage(muteBtn.gameObject, Color.white, true);
        muteBtn.gameObject.AddComponent<Button>().targetGraphic = muteImg;

        RectTransform chatBox = CreateRect("ChatLogBox", hudLeft);
        SetAnchors(chatBox, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(0f, 1f));
        chatBox.anchoredPosition = new Vector2(0f, -44f);
        chatBox.sizeDelta = new Vector2(250f, 104f);
        VerticalLayoutGroup chatLayout = chatBox.gameObject.AddComponent<VerticalLayoutGroup>();
        chatLayout.spacing = 4f;
        chatLayout.childControlWidth = true;
        chatLayout.childControlHeight = false;
        chatLayout.childForceExpandWidth = true;
        chatLayout.childForceExpandHeight = false;

        CreateChatLine(chatBox, null, "광부 시뮬레이터에 오신 걸 환영합니다.", Hex("#E5D7B8", 1f));
        CreateChatLine(chatBox, "[전체]", "호오님", Hex("#F0F0F0", 1f));
        CreateChatLine(chatBox, "[전체]", "강화 실패해서 휴식 중이에요", Hex("#F0F0F0", 1f));
        CreateChatLine(chatBox, "[전체]", "ㅎㅎㅎ", Hex("#F0F0F0", 1f));
    }

    private static void CreateChatLine(Transform parent, string channel, string body, Color bodyColor)
    {
        RectTransform line = CreateRect("ChatLine", parent);
        line.sizeDelta = new Vector2(250f, 22f);
        AddImage(line.gameObject, Hex("#0D0D0D", 0.62f), false);

        HorizontalLayoutGroup layout = line.gameObject.AddComponent<HorizontalLayoutGroup>();
        layout.padding = new RectOffset(8, 8, 0, 0);
        layout.spacing = 6f;
        layout.childAlignment = TextAnchor.MiddleLeft;
        layout.childControlWidth = false;
        layout.childControlHeight = true;
        layout.childForceExpandWidth = false;
        layout.childForceExpandHeight = true;

        if (!string.IsNullOrEmpty(channel))
        {
            RectTransform chRect = CreateRect("ChannelText", line);
            chRect.sizeDelta = new Vector2(36f, 22f);
            CreateTMP("TMP", chRect, channel, 11.5f, FontStyles.Bold, Hex("#D396FF", 1f), TextAlignmentOptions.Left);
        }

        RectTransform bodyRect = CreateRect("BodyText", line);
        bodyRect.sizeDelta = new Vector2(190f, 22f);
        CreateTMP("TMP", bodyRect, body, 11.5f, FontStyles.Normal, bodyColor, TextAlignmentOptions.Left);
    }

    private static void BuildRightHUD(Transform parent)
    {
        RectTransform hudRight = CreateRect("HUD_Right", parent);
        SetAnchors(hudRight, Vector2.zero, Vector2.one, new Vector2(0.5f, 0.5f));
        hudRight.offsetMin = Vector2.zero;
        hudRight.offsetMax = Vector2.zero;

        RectTransform questBtn = CreateRect("QuestBtn", hudRight);
        SetAnchors(questBtn, new Vector2(1f, 1f), new Vector2(1f, 1f), new Vector2(0.5f, 0.5f));
        questBtn.anchoredPosition = new Vector2(-224f, -126f);
        questBtn.sizeDelta = new Vector2(60f, 60f);
        Image questImg = AddImage(questBtn.gameObject, Hex("#2C2115", 0.95f), true);
        questImg.preserveAspect = true;
        questBtn.gameObject.AddComponent<Button>().targetGraphic = questImg;

        RectTransform minePanel = CreateRect("MineInfoPanel", hudRight);
        SetAnchors(minePanel, new Vector2(1f, 1f), new Vector2(1f, 1f), new Vector2(1f, 1f));
        minePanel.anchoredPosition = new Vector2(-14f, -94f);
        minePanel.sizeDelta = new Vector2(166f, 64f);
        AddImage(minePanel.gameObject, Hex("#17120D", 0.88f), false);

        RectTransform timerRect = CreateRect("TimerText", minePanel);
        SetAnchors(timerRect, new Vector2(0f, 0f), new Vector2(0f, 0f), new Vector2(0.5f, 0.5f));
        timerRect.anchoredPosition = new Vector2(44f, 20f);
        timerRect.sizeDelta = new Vector2(64f, 24f);
        CreateTMP("TMP", timerRect, "00:15", 13f, FontStyles.Bold, Color.white, TextAlignmentOptions.Center);

        RectTransform depthRect = CreateRect("DepthText", minePanel);
        SetAnchors(depthRect, new Vector2(0f, 0f), new Vector2(0f, 0f), new Vector2(0.5f, 0.5f));
        depthRect.anchoredPosition = new Vector2(110f, 20f);
        depthRect.sizeDelta = new Vector2(56f, 24f);
        CreateTMP("TMP", depthRect, "2 m", 13f, FontStyles.Bold, Color.white, TextAlignmentOptions.Center);

        Slider depthGauge = CreateSlider("DepthGauge", minePanel, new Vector2(14f, 48f), Slider.Direction.BottomToTop, 0f, 1f, 0.6f, Hex("#2C2217", 1f), Hex("#F0C84B", 1f));
        RectTransform gaugeRect = depthGauge.GetComponent<RectTransform>();
        SetAnchors(gaugeRect, new Vector2(1f, 0.5f), new Vector2(1f, 0.5f), new Vector2(1f, 0.5f));
        gaugeRect.anchoredPosition = new Vector2(-12f, 0f);

        RectTransform lootFeed = CreateRect("LootFeed", hudRight);
        SetAnchors(lootFeed, new Vector2(1f, 0.5f), new Vector2(1f, 0.5f), new Vector2(1f, 0.5f));
        lootFeed.anchoredPosition = new Vector2(-114f, 15f);
        lootFeed.sizeDelta = new Vector2(420f, 102f);
        CanvasGroup cg = lootFeed.gameObject.AddComponent<CanvasGroup>();
        cg.blocksRaycasts = false;
        VerticalLayoutGroup lootLayout = lootFeed.gameObject.AddComponent<VerticalLayoutGroup>();
        lootLayout.spacing = 6f;
        lootLayout.childAlignment = TextAnchor.LowerLeft;
        lootLayout.childControlWidth = false;
        lootLayout.childControlHeight = false;
        lootLayout.childForceExpandWidth = false;
        lootLayout.childForceExpandHeight = false;

        string[] lootMessages =
        {
            "[광석] 사암 파편 1개 획득",
            "[광석] 예쁜 자갈돌 1개 획득",
            "[광석] 작은 돌멩이 1개 획득"
        };
        foreach (string msg in lootMessages)
        {
            CreateLootToast(lootFeed, msg);
        }
    }

    private static void CreateLootToast(Transform parent, string message)
    {
        RectTransform toast = CreateRect("LootToast", parent);
        toast.sizeDelta = new Vector2(420f, 30f);
        AddImage(toast.gameObject, Hex("#19130D", 0.78f), false);

        RectTransform icon = CreateRect("OreIcon", toast);
        SetAnchors(icon, new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(0.5f, 0.5f));
        icon.anchoredPosition = new Vector2(16f, 0f);
        icon.sizeDelta = new Vector2(20f, 20f);
        AddImage(icon.gameObject, Hex("#B7C6D4", 1f), false);

        RectTransform textRect = CreateRect("MessageText", toast);
        SetAnchors(textRect, new Vector2(0f, 0f), new Vector2(1f, 1f), new Vector2(0f, 0.5f));
        textRect.offsetMin = new Vector2(34f, 0f);
        textRect.offsetMax = new Vector2(-8f, 0f);
        TextMeshProUGUI tmp = CreateTMP("TMP", textRect, message, 13f, FontStyles.Normal, Hex("#F5EAD4", 1f), TextAlignmentOptions.Left);
        tmp.overflowMode = TextOverflowModes.Ellipsis;
    }

    private static void BuildBottomHUD(Transform parent)
    {
        RectTransform hudBottom = CreateRect("HUD_Bottom", parent);
        SetAnchors(hudBottom, Vector2.zero, Vector2.one, new Vector2(0.5f, 0.5f));
        hudBottom.offsetMin = Vector2.zero;
        hudBottom.offsetMax = Vector2.zero;

        RectTransform quickGroup = CreateRect("QuickSlotGroup", hudBottom);
        SetAnchors(quickGroup, new Vector2(0f, 0f), new Vector2(0f, 0f), new Vector2(0f, 0f));
        quickGroup.anchoredPosition = new Vector2(26f, 30f);
        quickGroup.sizeDelta = new Vector2(320f, 74f);
        HorizontalLayoutGroup qLayout = quickGroup.gameObject.AddComponent<HorizontalLayoutGroup>();
        qLayout.spacing = 8f;
        qLayout.childAlignment = TextAnchor.MiddleLeft;
        qLayout.childControlWidth = false;
        qLayout.childControlHeight = false;
        qLayout.childForceExpandWidth = false;
        qLayout.childForceExpandHeight = false;

        for (int i = 1; i <= 4; i++)
        {
            RectTransform slot = CreateRect($"QuickSlot_{i}", quickGroup);
            slot.sizeDelta = new Vector2(74f, 74f);
            Image frame = AddImage(slot.gameObject, Hex("#2C1B10", 0.95f), true);
            slot.gameObject.AddComponent<Button>().targetGraphic = frame;

            RectTransform itemIcon = CreateRect("ItemIcon", slot);
            SetAnchors(itemIcon, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f));
            itemIcon.sizeDelta = new Vector2(48f, 48f);
            Image iconImg = AddImage(itemIcon.gameObject, Hex("#C8924D", 0.85f), false);
            iconImg.preserveAspect = true;

            RectTransform keyBadge = CreateRect("KeyBadge", slot);
            SetAnchors(keyBadge, new Vector2(1f, 1f), new Vector2(1f, 1f), new Vector2(1f, 1f));
            keyBadge.anchoredPosition = new Vector2(-2f, -2f);
            keyBadge.sizeDelta = new Vector2(20f, 20f);
            AddImage(keyBadge.gameObject, Hex("#D9CBB8", 1f), false);
            CreateTMP("KeyText", keyBadge, i.ToString(), 11f, FontStyles.Bold, Hex("#2C1D10", 1f), TextAlignmentOptions.Center);

            RectTransform countRect = CreateRect("CountText", slot);
            SetAnchors(countRect, new Vector2(1f, 0f), new Vector2(1f, 0f), new Vector2(1f, 0f));
            countRect.anchoredPosition = new Vector2(-8f, 6f);
            countRect.sizeDelta = new Vector2(36f, 22f);
            CreateTMP("TMP", countRect, "0", 15f, FontStyles.Bold, Color.white, TextAlignmentOptions.Right);
        }

        RectTransform buff = CreateRect("BuffIcon_01", hudBottom);
        SetAnchors(buff, new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0f, 0f));
        buff.anchoredPosition = new Vector2(-278f, 110f);
        buff.sizeDelta = new Vector2(32f, 32f);
        AddImage(buff.gameObject, Hex("#261F33", 1f), false);
        RectTransform cdOverlay = CreateRect("CooldownOverlay", buff);
        SetAnchors(cdOverlay, Vector2.zero, Vector2.one, new Vector2(0.5f, 0.5f));
        cdOverlay.offsetMin = Vector2.zero;
        cdOverlay.offsetMax = Vector2.zero;
        Image cdImg = AddImage(cdOverlay.gameObject, new Color(0f, 0f, 0f, 0.55f), false);
        cdImg.type = Image.Type.Filled;
        cdImg.fillMethod = Image.FillMethod.Radial360;
        cdImg.fillClockwise = true;
        cdImg.fillAmount = 0f;

        RectTransform bag = CreateRect("BagWidget", hudBottom);
        SetAnchors(bag, new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0.5f, 0.5f));
        bag.anchoredPosition = new Vector2(0f, 104f);
        bag.sizeDelta = new Vector2(76f, 76f);
        Image bagImg = AddImage(bag.gameObject, Hex("#231910", 0.96f), true);
        bag.gameObject.AddComponent<Button>().targetGraphic = bagImg;
        RectTransform bagPill = CreateRect("FillPercentBadge", bag);
        SetAnchors(bagPill, new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0.5f, 0.5f));
        bagPill.anchoredPosition = new Vector2(0f, 14f);
        bagPill.sizeDelta = new Vector2(64f, 20f);
        AddImage(bagPill.gameObject, Hex("#16100A", 0.95f), false);
        CreateTMP("FillPercentText", bagPill, "10.00%", 12f, FontStyles.Bold, Hex("#FFE7A3", 1f), TextAlignmentOptions.Center);

        Slider hpBar = CreateSlider("HPBar", hudBottom, new Vector2(232f, 26f), Slider.Direction.LeftToRight, 0f, 150f, 135f, Hex("#1B1411", 1f), Hex("#E03A3A", 1f));
        hpBar.wholeNumbers = true;
        RectTransform hpRect = hpBar.GetComponent<RectTransform>();
        SetAnchors(hpRect, new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0f, 0f));
        hpRect.anchoredPosition = new Vector2(-244f, 36f);
        CreateTMP("ValueText", hpRect, "135 / 150", 14f, FontStyles.Bold, Color.white, TextAlignmentOptions.Center);

        Slider stBar = CreateSlider("StaminaBar", hudBottom, new Vector2(212f, 26f), Slider.Direction.LeftToRight, 0f, 55f, 55f, Hex("#1B1411", 1f), Hex("#9BD94A", 1f));
        stBar.wholeNumbers = true;
        RectTransform stRect = stBar.GetComponent<RectTransform>();
        SetAnchors(stRect, new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0f, 0f));
        stRect.anchoredPosition = new Vector2(44f, 36f);
        CreateTMP("ValueText", stRect, "55 / 55", 14f, FontStyles.Bold, Hex("#172409", 1f), TextAlignmentOptions.Center);

        RectTransform dash = CreateRect("Btn_Dash", hudBottom);
        SetAnchors(dash, new Vector2(1f, 0f), new Vector2(1f, 0f), new Vector2(0.5f, 0.5f));
        dash.anchoredPosition = new Vector2(-314f, 68f);
        dash.sizeDelta = new Vector2(84f, 84f);
        Image dashImg = AddImage(dash.gameObject, Hex("#1B130C", 0.96f), true);
        dash.gameObject.AddComponent<Button>().targetGraphic = dashImg;

        RectTransform dashCd = CreateRect("CooldownRadial", dash);
        SetAnchors(dashCd, Vector2.zero, Vector2.one, new Vector2(0.5f, 0.5f));
        dashCd.offsetMin = Vector2.zero;
        dashCd.offsetMax = Vector2.zero;
        Image dashCdImg = AddImage(dashCd.gameObject, new Color(0f, 0f, 0f, 0.5f), false);
        dashCdImg.type = Image.Type.Filled;
        dashCdImg.fillMethod = Image.FillMethod.Radial360;
        dashCdImg.fillClockwise = true;
        dashCdImg.fillAmount = 0f;

        RectTransform keyLabel = CreateRect("KeyLabel", dash);
        SetAnchors(keyLabel, new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0.5f, 0.5f));
        keyLabel.anchoredPosition = new Vector2(0f, 8f);
        keyLabel.sizeDelta = new Vector2(52f, 20f);
        AddImage(keyLabel.gameObject, Hex("#17110C", 0.95f), false);
        CreateTMP("TMP", keyLabel, "shift", 12f, FontStyles.Bold, Hex("#FFE7A3", 1f), TextAlignmentOptions.Center);
    }

    private static void BuildWorldUISamples()
    {
        GameObject existing = GameObject.Find("MiningWorldUI_Samples");
        if (existing != null)
        {
            Undo.DestroyObjectImmediate(existing);
        }

        GameObject root = new GameObject("MiningWorldUI_Samples");
        Undo.RegisterCreatedObjectUndo(root, "Create World UI Samples");

        RectTransform nameplate = CreateWorldCanvas("Nameplate_HAPPY", root.transform, new Vector2(54f, 20f), new Vector3(0f, -0.4f, 0f));
        AddImage(nameplate.gameObject, Hex("#1A4E96", 0.90f), false);
        TextMeshProUGUI nameTmp = CreateTMP("TMP", nameplate, "HAPPY", 11f, FontStyles.Bold, Color.white, TextAlignmentOptions.Center);
        nameTmp.enableAutoSizing = true;
        nameTmp.fontSizeMin = 6f;
        nameTmp.fontSizeMax = 11f;

        RectTransform bubble = CreateWorldCanvas("Bubble_NPC", root.transform, new Vector2(126f, 66f), new Vector3(-2.6f, 0.2f, 0f));
        AddImage(bubble.gameObject, Hex("#D9D9D9", 0.90f), false);
        TextMeshProUGUI bubbleTmp = CreateTMP("TMP", bubble, "아래로 내려가면\n다음 광산 입구가\n보일 거야.", 11f, FontStyles.Bold, Hex("#222222", 1f), TextAlignmentOptions.Center);
        bubbleTmp.enableWordWrapping = true;
        ContentSizeFitter fitter = bubble.gameObject.AddComponent<ContentSizeFitter>();
        fitter.verticalFit = ContentSizeFitter.FitMode.PreferredSize;

        RectTransform oreTag = CreateWorldCanvas("Tag_OreVein", root.transform, new Vector2(76f, 22f), new Vector3(2.8f, 0f, 0f));
        AddImage(oreTag.gameObject, Hex("#171717", 0.82f), false);
        CreateTMP("TMP", oreTag, "Lv.1 광맥", 11f, FontStyles.Bold, Hex("#9DE85D", 1f), TextAlignmentOptions.Center);
    }

    private static RectTransform CreateWorldCanvas(string name, Transform parent, Vector2 size, Vector3 localPos)
    {
        GameObject go = new GameObject(name, typeof(RectTransform), typeof(Canvas));
        go.transform.SetParent(parent, false);
        Canvas c = go.GetComponent<Canvas>();
        c.renderMode = RenderMode.WorldSpace;
        RectTransform rt = go.GetComponent<RectTransform>();
        rt.sizeDelta = size;
        rt.localScale = new Vector3(0.01f, 0.01f, 0.01f);
        rt.localPosition = localPos;
        return rt;
    }

    private static Slider CreateSlider(string name, Transform parent, Vector2 size, Slider.Direction direction, float min, float max, float value, Color bgColor, Color fillColor)
    {
        RectTransform root = CreateRect(name, parent);
        root.sizeDelta = size;
        AddImage(root.gameObject, bgColor, false);

        RectTransform fillArea = CreateRect("Fill Area", root);
        SetAnchors(fillArea, Vector2.zero, Vector2.one, new Vector2(0.5f, 0.5f));
        fillArea.offsetMin = new Vector2(3f, 3f);
        fillArea.offsetMax = new Vector2(-3f, -3f);

        RectTransform fill = CreateRect("Fill", fillArea);
        SetAnchors(fill, Vector2.zero, Vector2.one, new Vector2(0.5f, 0.5f));
        fill.offsetMin = Vector2.zero;
        fill.offsetMax = Vector2.zero;
        AddImage(fill.gameObject, fillColor, false);

        Slider slider = root.gameObject.AddComponent<Slider>();
        slider.interactable = false;
        slider.transition = Selectable.Transition.None;
        slider.direction = direction;
        slider.fillRect = fill;
        slider.minValue = min;
        slider.maxValue = max;
        slider.value = value;
        return slider;
    }

    private static RectTransform CreateRect(string name, Transform parent)
    {
        GameObject go = new GameObject(name, typeof(RectTransform));
        go.transform.SetParent(parent, false);
        return go.GetComponent<RectTransform>();
    }

    private static void SetAnchors(RectTransform rt, Vector2 min, Vector2 max, Vector2 pivot)
    {
        rt.anchorMin = min;
        rt.anchorMax = max;
        rt.pivot = pivot;
    }

    private static Image AddImage(GameObject go, Color color, bool raycastTarget)
    {
        Image img = go.AddComponent<Image>();
        img.color = color;
        img.raycastTarget = raycastTarget;
        return img;
    }

    private static TextMeshProUGUI CreateTMP(string name, RectTransform parent, string text, float size, FontStyles style, Color color, TextAlignmentOptions align)
    {
        RectTransform rt = CreateRect(name, parent);
        SetAnchors(rt, Vector2.zero, Vector2.one, new Vector2(0.5f, 0.5f));
        rt.offsetMin = Vector2.zero;
        rt.offsetMax = Vector2.zero;

        TextMeshProUGUI tmp = rt.gameObject.AddComponent<TextMeshProUGUI>();
        tmp.text = text;
        tmp.fontSize = size;
        tmp.fontStyle = style;
        tmp.color = color;
        tmp.alignment = align;
        tmp.raycastTarget = false;
        return tmp;
    }

    private static Color Hex(string hex, float alpha)
    {
        if (ColorUtility.TryParseHtmlString(hex, out Color c))
        {
            c.a = alpha;
            return c;
        }
        return new Color(1f, 1f, 1f, alpha);
    }
}
#endif
