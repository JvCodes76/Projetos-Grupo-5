using TMPro;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Telas da run (prefab RunSystems → RunUI): HUD (§6.5), resultado da fase (§6.2), escolha de upgrade (§6.3) e fim de
/// run (§6.4); e o minimapa das fases (prefab Minimap).
/// </summary>
public static partial class UiBuilder
{
    private const string RunSystemsPath = "Assets/_Roguelike/Prefabs/RunSystems.prefab";
    private const string CardPath = "Assets/_Roguelike/Prefabs/UpgradeCard.prefab";
    private const string MinimapPath = "Assets/Prefabs/Minimap.prefab";

    public static void RebuildRunUi()
    {
        if (Theme == null) Theme = EnsureTheme();

        RebuildCardPrefab();

        GameObject root = PrefabUtility.LoadPrefabContents(RunSystemsPath);
        try
        {
            Transform canvas = root.transform.Find("RunUI");
            var hud = root.GetComponentInChildren<RunHudView>(true);
            var result = root.GetComponentInChildren<LevelResultView>(true);
            var selection = root.GetComponentInChildren<UpgradeSelectionView>(true);
            var end = root.GetComponentInChildren<RunEndView>(true);
            if (canvas == null || hud == null || result == null || selection == null || end == null)
            {
                Debug.LogError("[UI] - RunSystems sem RunUI ou sem alguma das views; nada alterado");
                return;
            }

            ConfigureCanvas(canvas.gameObject);
            BuildHud(hud);
            BuildLevelResult(result);
            BuildUpgradeSelection(selection);
            BuildRunEnd(end);
            PrefabUtility.SaveAsPrefabAsset(root, RunSystemsPath);
        }
        finally
        {
            PrefabUtility.UnloadPrefabContents(root);
        }
    }

    // Esvazia o "Panel" da view (o filho que ela liga e desliga) e o deixa pronto para receber a tela nova.
    private static RectTransform ResetPanel(MonoBehaviour view, bool dimmed, float dimAlphaScale = 1f)
    {
        Transform existing = view.transform.Find("Panel");
        RectTransform panel = existing != null ? (RectTransform)existing : Node("Panel", view.transform);
        ClearChildren(panel);
        Fill(panel);
        Fill(view);

        Remove<Image>(panel.gameObject);
        if (dimmed)
        {
            // Véu (camada 1) que também bloqueia cliques no que estiver atrás.
            var veil = panel.gameObject.AddComponent<Image>();
            Color c = Theme.dim;
            c.a = Mathf.Clamp01(c.a * dimAlphaScale);
            veil.color = c;
            veil.raycastTarget = true;
        }

        // A view mostra e esconde pelo UiTransition: entrada em cascata e saída antes de desligar.
        Transition(panel.gameObject);
        panel.gameObject.SetActive(false);
        SetRef(view, "panel", panel.gameObject);
        return panel;
    }

    // ───────────────────────────── HUD (§6.5) ─────────────────────────────

    private static void BuildHud(RunHudView view)
    {
        RectTransform panel = ResetPanel(view, false);
        float textLeft = Theme.safeX + 40f; // as placas sangram 40 px para fora; o texto começa na zona segura

        // Canto superior esquerdo: fase numa placa que sangra para fora da tela, habilidades logo abaixo.
        RectTransform levelGroup = Place(Node("LevelGroup", panel), TopLeft, TopLeft, Vector2.zero, Vector2.zero, Theme.tilt * 0.5f);
        Enter(levelGroup, new Vector2(-760f, 0f), 0.05f);

        UiSlant levelSlab = Shadow(Slab(levelGroup, "LevelSlab", Theme.ink, 76f), Theme.accent, 0.8f);
        Place(levelSlab, TopLeft, TopLeft, new Vector2(-40f, -Theme.safeY + 14f), new Vector2(660f, 76f));
        TextMeshProUGUI levelText = AutoSize(Italic(Label(levelSlab.transform, "LevelText", "FASE 1 · 1/3", Theme.displayFont, Theme.sizeLabel + 6f, Theme.paper)), Theme.sizeMin + 6f);
        Fill(levelText, textLeft, 0f, 48f, 0f);

        UiSlant abilitiesTag = Slab(levelGroup, "AbilitiesTag", Theme.accentAlt, 42f);
        Place(abilitiesTag, TopLeft, TopLeft, new Vector2(-40f, -Theme.safeY - 82f), new Vector2(600f, 42f));
        TextMeshProUGUI abilitiesText = AutoSize(Label(abilitiesTag.transform, "AbilitiesText", "PULO DUPLO · GANCHO 2/2", Theme.bodyFont, Theme.sizeCaption + 2f, Theme.ink), Theme.sizeMin);
        Fill(abilitiesText, textLeft, 0f, 30f, 0f);

        // Topo central: cronômetro grande, limite pequeno ao lado, barra segmentada e a meta numa etiqueta.
        RectTransform timerGroup = Place(Node("TimerGroup", panel), TopCenter, TopCenter, Vector2.zero, Vector2.zero);
        Enter(timerGroup, new Vector2(0f, 280f), 0.1f);

        const float slabHeight = 112f;
        UiSlant timeSlab = Shadow(Slab(timerGroup, "TimeSlab", Theme.ink, slabHeight), Theme.accent, 0.8f);
        Place(timeSlab, TopCenter, Center, new Vector2(0f, -Theme.safeY + 18f - slabHeight * 0.5f), new Vector2(560f, slabHeight));
        TextMeshProUGUI timeText = Italic(Label(timeSlab.transform, "TimeText", "00:00.0", Theme.displayFont, Theme.sizeItem, Theme.paper));
        Place(timeText, MidLeft, MidLeft, new Vector2(52f, -2f), new Vector2(360f, slabHeight));
        TextMeshProUGUI limitText = Label(timeSlab.transform, "LimitText", "/ 00:20.0", Theme.bodyFont, Theme.sizeCaption + 4f, WithAlpha(Theme.paper, 0.75f), TextAlignmentOptions.BottomRight);
        Place(limitText, BottomRight, BottomRight, new Vector2(-46f, 18f), new Vector2(170f, 40f));

        const float barHeight = 18f;
        const int barSegments = 24;
        UiSlant track = Slab(timerGroup, "TimeBarTrack", WithAlpha(Theme.ink, 0.85f), barHeight);
        Place(track, TopCenter, TopCenter, new Vector2(-18f, -Theme.safeY - 104f), new Vector2(560f, barHeight));
        track.Segments = barSegments;
        track.SegmentGap = 5f;
        UiSlant timeBar = Fill(Slab(track.transform, "TimeBar", Theme.accentAlt, barHeight));
        timeBar.Segments = barSegments;
        timeBar.SegmentGap = 5f;
        timeBar.Fill = 0f;

        TextMeshProUGUI targetText = Chip(timerGroup, "TargetChip", "ALVO 00:12.0", Theme.highlight, Theme.ink, 46f, Theme.sizeLabel - 6f);
        Place((RectTransform)targetText.transform.parent, TopCenter, TopCenter, new Vector2(180f, -Theme.safeY - 132f), new Vector2(270f, 46f), -3f);

        SetRef(view, "levelText", levelText);
        SetRef(view, "timeText", timeText);
        SetRef(view, "targetText", targetText);
        SetRef(view, "abilitiesText", abilitiesText);
        SetRef(view, "abilitiesRoot", abilitiesTag.gameObject);
        SetRef(view, "limitText", limitText);
        SetRef(view, "timeBar", timeBar);
        SetRef(view, "timePlate", timeSlab);
        SetRef(view, "warningPulseTarget", timeSlab.transform);
        SetValue(view, "digitWidthEm", p => p.floatValue = 0.46f);
        SetValue(view, "normalColor", p => p.colorValue = Theme.paper);
        SetValue(view, "warningColor", p => p.colorValue = Theme.ink);
        SetValue(view, "warningAccentColor", p => p.colorValue = Theme.accent);
    }

    // ───────────────────────────── Resultado da fase (§6.2) ─────────────────────────────

    private static void BuildLevelResult(LevelResultView view)
    {
        RectTransform panel = ResetPanel(view, true);
        var stampPosition = new Vector2(560f, 70f);

        Backdrop(panel, stampPosition, BottomLeft);

        // Tudo que é "manchete" vive num eixo inclinado: faixa clara atravessando a tela, com o tempo em cima dela.
        RectTransform tilted = Place(Node("Tilted", panel), Center, Center, new Vector2(0f, 40f), Vector2.zero, Theme.tilt * 1.5f);

        UiSlant accentBand = Slab(tilted, "AccentBand", Theme.accent, 44f);
        Place(accentBand, Center, Center, new Vector2(0f, -128f), new Vector2(2900f, 44f));
        Enter(accentBand, new Vector2(2600f, 0f), 0.06f, 0.36f);

        UiSlant band = Slab(tilted, "Band", Theme.paper, 320f);
        Place(band, Center, Center, new Vector2(0f, 70f), new Vector2(2900f, 320f));
        Enter(band, new Vector2(-2600f, 0f), 0f, 0.34f);

        TextMeshProUGUI tag = Chip(tilted, "Tag", "FASE CONCLUÍDA", Theme.accent, Theme.ink, 52f, Theme.sizeLabel - 6f);
        Place((RectTransform)tag.transform.parent, Center, MidLeft, new Vector2(-830f, 262f), new Vector2(380f, 52f));
        Enter(tag.transform.parent, new Vector2(-400f, 0f), 0.16f);

        TextMeshProUGUI titleText = AutoSize(Italic(Label(tilted, "TitleText", "FASE 1", Theme.displayFont, 100f, Theme.ink)), 48f);
        Place(titleText, Center, MidLeft, new Vector2(-800f, 156f), new Vector2(980f, 120f));
        Enter(titleText, new Vector2(-500f, 0f), 0.14f);

        TextMeshProUGUI timeText = Italic(Label(tilted, "TimeText", "00:10.0", Theme.displayFont, Theme.sizeHero, Theme.ink));
        Place(timeText, Center, MidLeft, new Vector2(-806f, 6f), new Vector2(1000f, 200f));
        Enter(timeText, new Vector2(-500f, 0f), 0.2f);

        TextMeshProUGUI targetText = Chip(tilted, "TargetChip", "ALVO 00:12.0", Theme.highlight, Theme.ink, 56f, Theme.sizeLabel - 4f);
        Place((RectTransform)targetText.transform.parent, Center, MidLeft, new Vector2(-800f, -212f), new Vector2(360f, 56f));
        Enter(targetText.transform.parent, new Vector2(-400f, 0f), 0.26f);

        TextMeshProUGUI limitText = Chip(tilted, "LimitChip", "LIMITE 00:20.0", Theme.ink, Theme.paper, 56f, Theme.sizeLabel - 4f, Theme.accentAlt);
        Place((RectTransform)limitText.transform.parent, Center, MidLeft, new Vector2(-420f, -212f), new Vector2(380f, 56f));
        Enter(limitText.transform.parent, new Vector2(-400f, 0f), 0.3f);

        // Nota: carimbo de quadrinho batido por cima, girado contra o eixo da faixa. A view tinge a estrela com a cor
        // da nota; a letra fica ink (contraste com qualquer uma das quatro cores).
        RectTransform stamp = Place(Node("GradeStamp", tilted), Center, Center, stampPosition - new Vector2(0f, 40f), new Vector2(520f, 520f), -12f);
        Enter(stamp, Vector2.zero, 0.34f, 0.26f, 2.4f, 30f);
        UiBurst star = Stamp(stamp, "Star", Theme.accent, new Vector2(520f, 520f));
        TextMeshProUGUI gradeLabel = Chip(stamp, "GradeTag", "NOTA", Theme.ink, Theme.paper, 50f, Theme.sizeLabel - 6f);
        Place((RectTransform)gradeLabel.transform.parent, TopLeft, TopLeft, new Vector2(70f, -40f), new Vector2(150f, 50f), 6f);
        TextMeshProUGUI gradeText = Label(stamp, "GradeText", "S", PunchFont("SABC"), 330f, Theme.ink, TextAlignmentOptions.Center);
        Fill(gradeText, 0f, 10f, 0f, 0f);

        RectTransform continueRoot = Place(Node("ContinueButton", panel), BottomRight, BottomRight, new Vector2(-Theme.safeX, Theme.safeY + 100f), new Vector2(480f, 100f), Theme.tilt * 0.75f);
        Enter(continueRoot, new Vector2(700f, 0f), 0.36f);
        Button continueButton = PlateButton(continueRoot, "CONTINUAR", Theme.sizeHeading - 6f, out TextMeshProUGUI continueLabel);

        PromptBar(panel, PromptConfirm);

        SetRef(view, "titleText", titleText);
        SetRef(view, "timeText", timeText);
        SetRef(view, "targetText", targetText);
        SetRef(view, "limitText", limitText);
        SetRef(view, "gradeText", gradeText);
        SetRef(view, "gradePlate", star);
        SetRef(view, "continueButton", continueButton);
        SetRef(view, "continueLabel", continueLabel);
        SetValue(view, "gradeColors", p =>
        {
            // Ordem de PerformanceGrade: C, B, A, S. A letra é o sinal principal; a cor reforça.
            Color[] colors = { Theme.paper, Theme.accentAlt, Theme.highlight, Theme.accent };
            p.arraySize = colors.Length;
            for (int i = 0; i < colors.Length; i++) p.GetArrayElementAtIndex(i).colorValue = colors[i];
        });
    }

    // ───────────────────────────── Escolha de upgrade (§6.3) ─────────────────────────────

    private static void RebuildCardPrefab()
    {
        GameObject root = PrefabUtility.LoadPrefabContents(CardPath);
        try
        {
            var view = root.GetComponent<UpgradeCardView>();
            if (view == null)
            {
                Debug.LogError("[UI] - UpgradeCard sem UpgradeCardView; carta não alterada");
                return;
            }

            const float width = 440f;
            const float height = 620f;
            const float slantScale = 0.3f;
            float skew = height * Theme.slant * slantScale;

            ClearChildren(root.transform);
            Remove<UiSlantButton>(root);
            Remove<Image>(root);

            var rootRt = (RectTransform)root.transform;
            rootRt.sizeDelta = new Vector2(width, height);
            var element = root.GetComponent<LayoutElement>();
            if (element == null) element = root.AddComponent<LayoutElement>();
            element.minWidth = element.preferredWidth = width;
            element.minHeight = element.preferredHeight = height;
            element.flexibleWidth = 0f;
            element.flexibleHeight = 0f;

            // Raiz: posicionada pelo layout. Enter: entrada. Visual: o que sobe/cresce quando a carta está selecionada.
            RectTransform enter = Fill(Node("Enter", root.transform));
            Enter(enter, new Vector2(0f, -760f), 0.12f, 0.32f);
            RectTransform visual = Fill(Node("Visual", enter));

            // Bloco de trás na cor da raridade, deslocado: a sombra dura colorida da carta.
            UiSlant back = Fill(Slab(visual, "RarityBack", Theme.paper, height, slantScale), 18f, -18f, -18f, 18f);

            // Moldura clara: só aparece na carta em foco.
            UiSlant frame = Fill(Slab(visual, "SelectFrame", Theme.paper, height, slantScale), -12f, -12f, -12f, -12f);

            UiSlant plate = Fill(Slab(visual, "Plate", Theme.ink, height, slantScale));
            plate.raycastTarget = true;

            // Retícula da raridade no canto superior direito (atrás do ícone, longe do texto pequeno).
            UiHalftone halftone = Halftone(visual, "RarityHalftone", WithAlpha(Theme.paper, 0.45f), TopRight, TopRight, new Vector2(-6f, -16f),
                new Vector2(220f, 150f), new Vector2(1f, 1f), new Vector2(0.3f, 0.2f), 15f, 13f);

            UiSlant strip = Slab(visual, "RarityStrip", Theme.paper, 16f, slantScale);
            var stripRt = (RectTransform)strip.transform;
            stripRt.anchorMin = new Vector2(0f, 1f);
            stripRt.anchorMax = new Vector2(1f, 1f);
            stripRt.pivot = new Vector2(0.5f, 1f);
            stripRt.offsetMin = new Vector2(skew * 0.5f, -16f);
            stripRt.offsetMax = new Vector2(skew * 0.5f, 0f);

            TextMeshProUGUI keyHint = Italic(Label(visual, "KeyHint", "1", Theme.displayFont, 300f, WithAlpha(Theme.paper, 0.07f), TextAlignmentOptions.BottomRight));
            Place(keyHint, BottomRight, BottomRight, new Vector2(-30f, -16f), new Vector2(260f, 320f));

            TextMeshProUGUI rarityText = Label(visual, "RarityText", "RARIDADE", Theme.bodyFont, Theme.sizeCaption + 2f, Theme.paper);
            Place(rarityText, TopLeft, TopLeft, new Vector2(60f, -40f), new Vector2(200f, 40f));

            var icon = Node("Icon", visual).gameObject.AddComponent<Image>();
            icon.raycastTarget = false;
            icon.preserveAspect = true;
            Place(icon, TopRight, TopRight, new Vector2(-40f, -40f), new Vector2(96f, 96f));

            TextMeshProUGUI nameText = AutoSize(Italic(Label(visual, "NameText", "NOME DO UPGRADE", Theme.displayFont, Theme.sizeHeading - 4f, Theme.paper, TextAlignmentOptions.TopLeft, true)), 32f);
            nameText.lineSpacing = -24f; // tipo empilhado, linhas coladas como nas referências
            Place(nameText, TopLeft, TopLeft, new Vector2(56f, -100f), new Vector2(330f, 150f));

            TextMeshProUGUI descriptionText = AutoSize(Label(visual, "DescriptionText", "Descrição do upgrade.", Theme.bodyFont, Theme.sizeBody - 2f, WithAlpha(Theme.paper, 0.88f), TextAlignmentOptions.TopLeft, true, false), Theme.sizeMin);
            Place(descriptionText, TopLeft, TopLeft, new Vector2(48f, -268f), new Vector2(350f, 250f));

            TextMeshProUGUI stackText = Label(visual, "StackText", "ATÉ 2×", Theme.displayFont, Theme.sizeCaption + 2f, Theme.highlight, TextAlignmentOptions.BottomLeft);
            Place(stackText, BottomLeft, BottomLeft, new Vector2(40f, 46f), new Vector2(300f, 36f));

            // Barra de seleção na base: aparece só na carta em foco.
            UiSlant selectBar = Slab(visual, "SelectBar", Theme.accent, 20f, slantScale);
            var barRt = (RectTransform)selectBar.transform;
            barRt.anchorMin = new Vector2(0f, 0f);
            barRt.anchorMax = new Vector2(1f, 0f);
            barRt.pivot = new Vector2(0.5f, 0f);
            barRt.offsetMin = new Vector2(-skew * 0.5f, 0f);
            barRt.offsetMax = new Vector2(-skew * 0.5f, 20f);

            var button = root.GetComponent<Button>();
            if (button == null) button = root.AddComponent<Button>();
            button.transition = Selectable.Transition.None;
            button.targetGraphic = plate;

            var skin = root.AddComponent<UiSlantButton>();
            skin.Bind(button, visual, plate, null, selectBar, frame);
            skin.SetColors(Theme.ink, Color.Lerp(Theme.ink, Theme.ground, 0.7f), Theme.paper, Theme.paper);
            skin.SetMotion(1.06f, new Vector2(0f, 30f), -1.5f, 0.05f);

            SetRef(view, "button", button);
            SetRef(view, "background", strip);
            SetRef(view, "border", back);
            SetRef(view, "icon", icon);
            SetRef(view, "nameText", nameText);
            SetRef(view, "descriptionText", descriptionText);
            SetRef(view, "rarityText", rarityText);
            SetRef(view, "stackText", stackText);
            SetRefs(view, "rarityTinted", halftone);

            PrefabUtility.SaveAsPrefabAsset(root, CardPath);
        }
        finally
        {
            PrefabUtility.UnloadPrefabContents(root);
        }
    }

    private static void BuildUpgradeSelection(UpgradeSelectionView view)
    {
        RectTransform panel = ResetPanel(view, true);

        Backdrop(panel, null, TopRight);
        TextMeshProUGUI titleText = TitleBlock(panel, "ESCOLHA UM UPGRADE");

        RectTransform cards = Place(Node("Cards", panel), Center, Center, new Vector2(0f, -70f), new Vector2(1640f, 680f));
        var layout = cards.gameObject.AddComponent<HorizontalLayoutGroup>();
        layout.spacing = 72f;
        layout.childAlignment = TextAnchor.MiddleCenter;
        layout.childControlWidth = false;
        layout.childControlHeight = false;
        layout.childForceExpandWidth = false;
        layout.childForceExpandHeight = false;

        var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(CardPath);
        var cardViews = new UpgradeCardView[3];
        for (int i = 0; i < cardViews.Length; i++)
        {
            var card = (GameObject)PrefabUtility.InstantiatePrefab(prefab, cards);
            card.name = "UpgradeCard" + (i + 1);
            cardViews[i] = card.GetComponent<UpgradeCardView>();

            // Entrada em cascata e o número da tecla que escolhe a carta.
            card.GetComponentInChildren<UiEnter>(true).Setup(new Vector2(0f, -760f), Stagger(i, 0.12f) + i * 0.02f, 0.32f);
            Transform hint = card.transform.Find("Enter/Visual/KeyHint");
            if (hint != null) hint.GetComponent<TextMeshProUGUI>().text = (i + 1).ToString();
        }

        PromptBar(panel, PromptChoose, PromptConfirm);

        SetRef(view, "titleText", titleText);
        SetValue(view, "cards", p =>
        {
            p.arraySize = cardViews.Length;
            for (int i = 0; i < cardViews.Length; i++) p.GetArrayElementAtIndex(i).objectReferenceValue = cardViews[i];
        });
    }

    // ───────────────────────────── Fim de run (§6.4) ─────────────────────────────

    private static void BuildRunEnd(RunEndView view)
    {
        RectTransform panel = ResetPanel(view, true);

        Backdrop(panel, new Vector2(-480f, 260f), TopRight);

        // Fita no eixo oposto ao da manchete: aparece à esquerda e some atrás da faixa à direita.
        Tape(panel, "CYBER DELIVERY", Theme.highlight, Theme.ink, Theme.ink, new Vector2(0f, 452f), 2600f, 64f, -3f);

        // Manchete: faixa ink inclinada com o título no tom do desfecho (a view escolhe a cor) e um filete do mesmo tom.
        RectTransform tilted = Place(Node("Tilted", panel), TopCenter, TopCenter, new Vector2(0f, -290f), Vector2.zero, Theme.tilt * 1.25f);

        // Placa chapada atrás do corpo: os raios ficam só na moldura, nunca atrás do texto pequeno (§2.5).
        UiSlant bodyPlate = Slab(tilted, "BodyPlate", WithAlpha(Theme.ground, 0.85f), 900f, 0f); // translúcida: a fase aparece de leve
        Place(bodyPlate, Center, TopCenter, new Vector2(0f, -190f), new Vector2(2900f, 900f));
        Enter(bodyPlate, new Vector2(0f, -500f), 0.1f);

        UiSlant outcomeBand = Slab(tilted, "OutcomeBand", Theme.highlight, 30f);
        Place(outcomeBand, Center, Center, new Vector2(0f, -150f), new Vector2(2900f, 30f));
        Enter(outcomeBand, new Vector2(2600f, 0f), 0.06f, 0.36f);

        UiSlant band = Slab(tilted, "Band", Theme.ink, 250f);
        Place(band, Center, Center, Vector2.zero, new Vector2(2900f, 250f));
        Enter(band, new Vector2(-2600f, 0f), 0f, 0.34f);

        TextMeshProUGUI titleText = AutoSize(Italic(Label(tilted, "TitleText", "VITÓRIA!", PunchFont("VITÓRIA! FIM DA RUN"), Theme.sizeHero, Theme.highlight)), 110f);
        Place(titleText, Center, MidLeft, new Vector2(-830f, -2f), new Vector2(1600f, 240f));
        Enter(titleText, new Vector2(-700f, 0f), 0.12f);

        TextMeshProUGUI reasonText = Chip(tilted, "ReasonSlab", "TODAS AS FASES CONCLUÍDAS!", Theme.paper, Theme.ink, 64f, Theme.sizeLabel);
        reasonText.alignment = TextAlignmentOptions.MidlineLeft;
        Fill(reasonText, 44f, 0f, 36f, 0f);
        Place((RectTransform)reasonText.transform.parent, Center, MidLeft, new Vector2(-790f, -222f), new Vector2(1040f, 64f));
        Enter(reasonText.transform.parent, new Vector2(-600f, 0f), 0.2f);

        // Corpo: resumo e fases à esquerda, upgrades à direita.
        RectTransform body = Fill(Node("Body", panel));
        Enter(body, new Vector2(0f, -120f), 0.26f);

        TextMeshProUGUI summaryText = AutoSize(Italic(Label(body, "SummaryText", "3/3 FASES · 00:45.0", Theme.displayFont, 76f, Theme.paper)), 40f);
        Place(summaryText, MidLeft, MidLeft, new Vector2(Theme.safeX + 54f, -150f), new Vector2(820f, 96f));

        UiSlant rule = Slab(body, "Rule", Theme.accentAlt, 10f);
        Place(rule, MidLeft, MidLeft, new Vector2(Theme.safeX + 54f, -208f), new Vector2(760f, 10f));

        TextMeshProUGUI levelsText = Label(body, "LevelsText", "FASE 1 · 00:10.0 · S", Theme.bodyFont, Theme.sizeBody + 4f, Theme.paper, TextAlignmentOptions.TopLeft);
        Place(levelsText, MidLeft, TopLeft, new Vector2(Theme.safeX + 58f, -236f), new Vector2(800f, 260f));
        levelsText.lineSpacing = 12f;

        TextMeshProUGUI upgradesText = AutoSize(Label(body, "UpgradesText", "Upgrades: nenhum", Theme.bodyFont, Theme.sizeBody, WithAlpha(Theme.paper, 0.9f), TextAlignmentOptions.TopLeft, true, false), Theme.sizeMin);
        Place(upgradesText, Center, TopLeft, new Vector2(100f, -236f), new Vector2(720f, 230f));

        TextMeshProUGUI seedText = Label(panel, "SeedText", "Seed 0", Theme.bodyFont, Theme.sizeCaption, WithAlpha(Theme.paper, 0.5f), TextAlignmentOptions.BottomLeft);
        Place(seedText, BottomLeft, BottomLeft, new Vector2(Theme.safeX, Theme.safeY), new Vector2(500f, 30f));

        RectTransform menuRoot = Place(Node("MenuButton", panel), BottomRight, BottomRight, new Vector2(-Theme.safeX, Theme.safeY + 100f), new Vector2(560f, 100f), Theme.tilt * 0.75f);
        Enter(menuRoot, new Vector2(700f, 0f), 0.36f);
        Button menuButton = PlateButton(menuRoot, "VOLTAR AO MENU", Theme.sizeHeading - 6f, out _);

        PromptBar(panel, PromptConfirm);

        SetRef(view, "titleText", titleText);
        SetRef(view, "reasonText", reasonText);
        SetRef(view, "summaryText", summaryText);
        SetRef(view, "levelsText", levelsText);
        SetRef(view, "upgradesText", upgradesText);
        SetRef(view, "seedText", seedText);
        SetRef(view, "menuButton", menuButton);
        SetRefs(view, "outcomeTinted", outcomeBand);
        SetValue(view, "victoryColor", p => p.colorValue = Theme.highlight);
        SetValue(view, "defeatColor", p => p.colorValue = Theme.accent);
    }

    // ───────────────────────────── Minimapa (prefab das fases) ─────────────────────────────

    public static void RebuildMinimap()
    {
        if (Theme == null) Theme = EnsureTheme();

        GameObject root = PrefabUtility.LoadPrefabContents(MinimapPath);
        try
        {
            var container = root.transform.Find("Container") as RectTransform;
            Transform frameTransform = container != null ? container.Find("Frame") : null;
            if (frameTransform == null)
            {
                Debug.LogError("[UI] - Minimap sem Container/Frame; prefab não alterado");
                return;
            }

            // Canto superior direito, dentro da zona segura (o HUD ocupa os outros dois cantos de cima).
            container.anchoredPosition = new Vector2(-Theme.safeX, -Theme.safeY);

            // Moldura: placa ink com sombra accent em vez do retângulo preto translúcido.
            GameObject frame = frameTransform.gameObject;
            Remove<Image>(frame);
            UiSlant plate = frame.GetComponent<UiSlant>();
            if (plate == null) plate = frame.AddComponent<UiSlant>();
            plate.color = WithAlpha(Theme.ink, 0.92f);
            plate.Skew = 0f;
            plate.ShadowColor = Theme.accent;
            plate.ShadowOffset = Theme.shadowOffset * 0.8f;
            plate.raycastTarget = false;
            Fill(plate, -10f, -10f, -10f, -10f);

            Transform marker = container.Find("Map/PlayerMarker");
            if (marker != null && marker.TryGetComponent(out Image markerImage)) markerImage.color = Theme.highlight;

            Transform oldTag = container.Find("MapTag");
            if (oldTag != null) Object.DestroyImmediate(oldTag.gameObject);
            TextMeshProUGUI tag = Chip(container, "MapTag", "MAPA", Theme.accentAlt, Theme.ink, 36f, Theme.sizeCaption);
            Place((RectTransform)tag.transform.parent, TopLeft, BottomLeft, new Vector2(-14f, -8f), new Vector2(110f, 36f));

            // Entra pela direita junto com o HUD e sai (animado) quando a fase termina; o Minimap esconde a moldura.
            Remove<UiEnter>(container.gameObject);
            Enter(container, new Vector2(560f, 0f), 0.15f);
            Transition(container.gameObject);
            var minimap = root.GetComponent<Minimap>();
            if (minimap != null) SetRef(minimap, "frame", container.gameObject);

            PrefabUtility.SaveAsPrefabAsset(root, MinimapPath);
        }
        finally
        {
            PrefabUtility.UnloadPrefabContents(root);
        }
    }
}
