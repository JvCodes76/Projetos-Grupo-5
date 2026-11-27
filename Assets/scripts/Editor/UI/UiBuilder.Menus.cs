using System;
using System.Collections.Generic;
using TMPro;
using UnityEditor;
using UnityEditor.Events;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.EventSystems;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using Object = UnityEngine.Object;

/// <summary>Menu principal e configurações (cenas MainMenu e SettingsMenu): padrão "menu em cascata" (guideline §6.1).</summary>
public static partial class UiBuilder
{
    private const string MainMenuScenePath = "Assets/Scenes/MainMenu.unity";
    private const string SettingsScenePath = "Assets/Scenes/SettingsMenu.unity";
    private const string LegacyLayerName = "LegacyLayer";
    private const string ScreenName = "Screen";

    // Coluna onde começam os controles (slider, toggle) nas linhas de opção, a partir do início da linha.
    private const float OptionControlX = 420f;

    // ───────────────────────────── Menu principal ─────────────────────────────

    public static void RebuildMainMenu()
    {
        if (Theme == null) Theme = EnsureTheme();

        EditScene(MainMenuScenePath, scene =>
        {
            GameObject canvas = FindRoot(scene, "Canvas");
            MainMenu menu = canvas != null ? canvas.GetComponentInChildren<MainMenu>(true) : null;
            if (menu == null)
            {
                Debug.LogError("[UI] - MainMenu sem Canvas ou sem o componente MainMenu; cena não alterada");
                return;
            }

            WrapLegacyLayer(canvas.transform, "Background", "RainFX");
            ConfigureCanvas(canvas);

            var root = (RectTransform)menu.transform;
            ClearChildren(root);
            Remove<UiBackAction>(root.gameObject);
            Fill(root);
            root.localScale = Vector3.one;
            root.SetAsLastSibling();

            Wedge(root, 1150f);
            GhostWord(root, "CYBER DELIVERY", MidLeft, new Vector2(70f, 0f), 230f, true);

            // Nome do jogo em duas linhas, fora do eixo, com a sombra colorida fora de registro.
            RectTransform title = Place(Node("Title", root), TopLeft, TopLeft, new Vector2(Theme.safeX + 24f, -Theme.safeY - 30f), Vector2.zero, Theme.tilt * 1.5f);
            Enter(title, new Vector2(-900f, 0f), 0.05f, 0.36f);
            TextMeshProUGUI line1 = Logo(Label(title, "TitleLine1", "CYBER", Theme.logoFont, 150f, Theme.paper));
            Place(line1, TopLeft, TopLeft, Vector2.zero, new Vector2(1000f, 200f));
            Logo(Echo(line1, Theme.accent, Theme.shadowOffset * 1.3f));
            TextMeshProUGUI line2 = Logo(Label(title, "TitleLine2", "DELIVERY", Theme.logoFont, 150f, Theme.paper));
            Place(line2, TopLeft, TopLeft, new Vector2(40f, -140f), new Vector2(1000f, 200f));
            Logo(Echo(line2, Theme.accent, Theme.shadowOffset * 1.3f));

            var origin = new Vector2(Theme.safeX + 54f, -40f);
            Button play = TypeItem(root, "PlayButton", "NOVO JOGO", Cascade(0, origin), Stagger(0, 0.2f));
            Button settings = TypeItem(root, "Settings", "CONFIGURAÇÕES", Cascade(1, origin), Stagger(1, 0.2f));
            Button exit = TypeItem(root, "ExitButton", "SAIR", Cascade(2, origin), Stagger(2, 0.2f));

            UnityEventTools.AddPersistentListener(play.onClick, menu.PlayGame);
            UnityEventTools.AddPersistentListener(settings.onClick, menu.OpenSettings);
            UnityEventTools.AddPersistentListener(exit.onClick, menu.QuitGame);

            PromptBar(root, PromptConfirm);

            // O menu toca a saída antes de cada ação (nova run, configurações, sair).
            SetRef(menu, "transition", Transition(root.gameObject));
            SelectFirst(scene, play.gameObject);
        });
    }

    // ───────────────────────────── Configurações ─────────────────────────────

    public static void RebuildSettings()
    {
        if (Theme == null) Theme = EnsureTheme();

        EditScene(SettingsScenePath, scene =>
        {
            GameObject canvasObject = FindRoot(scene, "Canvas");
            if (canvasObject == null)
            {
                Debug.LogError("[UI] - SettingsMenu sem Canvas; cena não alterada");
                return;
            }

            Transform canvas = canvasObject.transform;
            Slider volume = FindNamed<Slider>(canvas, "MusicVolume");
            Toggle vsync = FindNamed<Toggle>(canvas, "VSync");
            Button back = FindNamed<Button>(canvas, "BackBtn");
            if (volume == null || vsync == null || back == null)
            {
                Debug.LogError("[UI] - SettingsMenu sem MusicVolume, VSync ou BackBtn; cena não alterada");
                return;
            }

            WrapLegacyLayer(canvas, "Background", "RainFX");
            ConfigureCanvas(canvasObject);

            // Os três controles da cena são mantidos (têm scripts e eventos ligados); o resto da tela antiga sai.
            volume.transform.SetParent(canvas, false);
            vsync.transform.SetParent(canvas, false);
            back.transform.SetParent(canvas, false);
            var keep = new HashSet<Transform> { volume.transform, vsync.transform, back.transform };
            for (int i = canvas.childCount - 1; i >= 0; i--)
            {
                Transform child = canvas.GetChild(i);
                if (child.name == LegacyLayerName || keep.Contains(child)) continue;
                Object.DestroyImmediate(child.gameObject);
            }

            RectTransform screen = Fill(Node(ScreenName, canvas));
            Wedge(screen, 1500f);
            GhostWord(screen, "CONFIG", MidLeft, new Vector2(70f, -60f), 260f, true);
            TitleBlock(screen, "CONFIGURAÇÕES");

            // Lista em cascata: duas linhas de opção (rótulo + controle) e três itens de navegação, mesmo tamanho.
            var origin = new Vector2(Theme.safeX + 40f, 150f);
            float size = Theme.sizeHeading;

            RectTransform volumeRow = OptionRow(screen, "VolumeRow", "VOLUME", Cascade(0, origin), Stagger(0), size,
                out RectTransform volumeVisual, out TextMeshProUGUI volumeLabel, out UiShard volumeShard);
            SkinSlider(volume, volumeRow, volumeVisual, volumeLabel, volumeShard);

            RectTransform vsyncRow = OptionRow(screen, "VSyncRow", "V-SYNC", Cascade(1, origin), Stagger(1), size,
                out RectTransform vsyncVisual, out TextMeshProUGUI vsyncLabel, out UiShard vsyncShard);
            SkinToggle(vsync, vsyncRow, vsyncVisual, vsyncLabel, vsyncShard);

            Button controls = TypeItem(screen, "BtnControles", "CONTROLES", Cascade(2, origin), Stagger(2), size);
            Button accessibility = TypeItem(screen, "BtnAcessibilidade", "ACESSIBILIDADE", Cascade(3, origin), Stagger(3), size);

            // VOLTAR reaproveita o botão da cena (o onClick dele já chama SettingsBack.Back).
            ResetInteractive(back.gameObject);
            back.transform.SetParent(screen, false);
            SkinTypeItem((RectTransform)back.transform, "VOLTAR", Cascade(4, origin), Stagger(4), size);

            UiTransition screenTransition = Transition(screen.gameObject);
            var controller = Object.FindFirstObjectByType<SettingsBack>(FindObjectsInactive.Include);
            if (controller != null)
            {
                if (back.onClick.GetPersistentEventCount() == 0) UnityEventTools.AddPersistentListener(back.onClick, controller.Back);
                BackAction(screen.gameObject, controller.Back);
                SetRef(controller, "transition", screenTransition); // a tela sai antes de voltar ao menu
            }
            else
            {
                Debug.LogWarning("[UI] - SettingsMenu sem SettingsBack: Esc/B não volta ao menu");
            }

            PromptBar(screen, PromptConfirm, PromptBack);

            // Janelas em escala (as linhas do MenuUi são pequenas) e subidas para não encostar na legenda de comandos.
            GameObject rebindPanel = OptionsPanel<RebindingPanel>(canvas, "RebindingPanel", new Vector2(720f, 660f), 1.38f, controls);
            GameObject feedbackPanel = OptionsPanel<FeedbackOptionsPanel>(canvas, "FeedbackOptionsPanel", new Vector2(560f, 500f), 1.75f, accessibility);
            // Abrir pelo UiTransition (e não SetActive): reabrir no meio de uma saída cancela a saída.
            UnityEventTools.AddPersistentListener(controls.onClick, rebindPanel.GetComponent<UiTransition>().Show);
            UnityEventTools.AddPersistentListener(accessibility.onClick, feedbackPanel.GetComponent<UiTransition>().Show);

            SelectFirst(scene, volume.gameObject);
        });
    }

    // Logo em face sólida (o material original da fonte é contorno verde com brilho, fora da paleta).
    private static TextMeshProUGUI Logo(TextMeshProUGUI tmp)
    {
        if (Theme.logoMaterial != null && tmp.font == Theme.logoFont) tmp.fontSharedMaterial = Theme.logoMaterial;
        return tmp;
    }

    /// <summary>Monta o visual de um item em cascata num objeto que já existe (botão da cena com eventos ligados).</summary>
    private static Button SkinTypeItem(RectTransform root, string text, Vector2 position, float delay, float size)
    {
        float height = size * 1.18f;
        Place(root, MidLeft, MidLeft, position, new Vector2(400f, height), Theme.tilt);
        Enter(root, new Vector2(-900f, 0f), delay);

        RectTransform visual = ItemVisual(root, text, size, out TextMeshProUGUI label, out UiShard shard);

        var button = root.GetComponent<Button>();
        if (button == null) button = root.gameObject.AddComponent<Button>();
        button.transition = Selectable.Transition.None;
        button.targetGraphic = shard;

        var skin = root.gameObject.AddComponent<UiSlantButton>();
        skin.Bind(button, visual, null, label, shard);
        skin.SetColors(Theme.ink, Theme.paper, Theme.paper, Theme.ink);
        skin.SetMotion(1.1f, new Vector2(30f, 0f), -1.5f, 0.08f);
        return button;
    }

    /// <summary>
    /// Visual de um item (estilhaço + palavra) dentro de <paramref name="root"/>; ajusta a largura do root à palavra.
    /// Devolve o "Visual" (o filho que se mexe ao selecionar).
    /// </summary>
    private static RectTransform ItemVisual(RectTransform root, string text, float size, out TextMeshProUGUI label, out UiShard shard)
    {
        float height = size * 1.18f;
        RectTransform visual = Fill(Node("Visual", root));

        shard = Node("Shard", visual).gameObject.AddComponent<UiShard>();
        shard.color = Theme.paper;
        shard.ShadowColor = Theme.accent;
        shard.ShadowOffset = Theme.shadowOffset * 1.4f;
        shard.raycastTarget = true; // alvo do clique/hover mesmo invisível (o uGUI não testa o alfa)

        label = Italic(Label(visual, "Label", text, Theme.displayFont, size, Theme.paper));
        float width = PreferredWidth(label) + size * 0.4f;

        root.sizeDelta = new Vector2(width, height);
        Place(label, MidLeft, MidLeft, Vector2.zero, new Vector2(width, height));
        Place(shard, MidLeft, MidLeft, new Vector2(-size * 0.45f, -size * 0.04f), new Vector2(width + size * 0.9f, height * 1.08f));
        return visual;
    }

    // Linha de opção: o rótulo é um item em cascata (estilhaço quando o controle está em foco); o controle entra à
    // direita, na coluna OptionControlX. Quem recebe o foco é o controle; a pele dele acende o rótulo.
    private static RectTransform OptionRow(RectTransform parent, string name, string text, Vector2 position, float delay, float size,
        out RectTransform visual, out TextMeshProUGUI label, out UiShard shard)
    {
        float height = size * 1.18f;
        RectTransform row = Place(Node(name, parent), MidLeft, MidLeft, position, new Vector2(1300f, height), Theme.tilt);
        Enter(row, new Vector2(-900f, 0f), delay);

        RectTransform item = Place(Node("Item", row), MidLeft, MidLeft, Vector2.zero, new Vector2(400f, height));
        visual = ItemVisual(item, text, size, out label, out shard);
        shard.raycastTarget = false;
        return row;
    }

    // Tira o visual antigo de um controle que vai ser mantido (filhos, sprite e pele anterior).
    private static void ResetInteractive(GameObject go)
    {
        ClearChildren(go.transform);
        Remove<UiSlantButton>(go);
        Remove<UiControlReadout>(go);
        Remove<UiEnter>(go);
        Remove<CanvasGroup>(go);
        Remove<Image>(go);
        Remove<UiSlant>(go);
        go.transform.localScale = Vector3.one;
    }

    // Slider: barra segmentada (trilho apagado + barra accentAlt que espelha o valor) e o valor em texto ("80%").
    private static void SkinSlider(Slider slider, RectTransform row, RectTransform visual, TextMeshProUGUI label, UiShard shard)
    {
        const float height = 44f;
        const int segments = 20;
        ResetInteractive(slider.gameObject);
        var root = (RectTransform)slider.transform;
        root.SetParent(row, false);
        Place(root, MidLeft, MidLeft, new Vector2(OptionControlX, 0f), new Vector2(480f, height));

        UiSlant track = Fill(Slab(root, "Track", WithAlpha(Theme.paper, 0.16f), height));
        track.Segments = segments;
        track.raycastTarget = true;

        UiSlant bar = Fill(Slab(root, "Bar", Theme.accentAlt, height));
        bar.Segments = segments;
        bar.Fill = slider.normalizedValue;

        // O Slider precisa de uma área de alça para o arraste com o mouse.
        RectTransform handleArea = Fill(Node("Handle Slide Area", root), 10f, 0f, 10f, 0f);
        UiSlant handle = Shadow(Slab(handleArea, "Handle", Theme.paper, height + 28f), Theme.accent, 0.5f);
        var handleRt = (RectTransform)handle.transform;
        handleRt.anchorMin = new Vector2(0f, 0f);
        handleRt.anchorMax = new Vector2(0f, 1f);
        handleRt.sizeDelta = new Vector2(16f, 28f);
        handle.raycastTarget = true;

        string current = Mathf.RoundToInt(slider.normalizedValue * 100f) + "%"; // o UiControlReadout mantém atualizado em jogo
        TextMeshProUGUI value = Italic(Label(row, "Value", current, Theme.displayFont, Theme.sizeLabel, Theme.paper));
        Place(value, MidLeft, MidLeft, new Vector2(OptionControlX + 520f, 0f), new Vector2(160f, height + 20f));

        slider.fillRect = null;
        slider.handleRect = handleRt;
        slider.targetGraphic = handle;
        slider.transition = Selectable.Transition.None;
        slider.direction = Slider.Direction.LeftToRight;

        var readout = slider.gameObject.AddComponent<UiControlReadout>();
        readout.Bind(slider, value, bar, Theme.ink, Theme.paper);

        var skin = slider.gameObject.AddComponent<UiSlantButton>();
        skin.Bind(slider, visual, null, label, shard);
        skin.SetColors(Theme.ink, Theme.paper, Theme.paper, Theme.ink);
        skin.SetMotion(1.1f, new Vector2(30f, 0f), -1.5f, 0.08f);
    }

    // Toggle: pílula com o valor em texto ("LIGADO"/"DESLIGADO"); ligado, preenche de accentAlt e o texto vira ink.
    private static void SkinToggle(Toggle toggle, RectTransform row, RectTransform visual, TextMeshProUGUI label, UiShard shard)
    {
        const float height = 64f;
        ResetInteractive(toggle.gameObject);
        var root = (RectTransform)toggle.transform;
        root.SetParent(row, false);
        Place(root, MidLeft, MidLeft, new Vector2(OptionControlX, 0f), new Vector2(300f, height));

        UiSlant box = Fill(Shadow(Slab(root, "Box", Theme.ink, height), Theme.accentAlt, 0.6f));
        box.raycastTarget = true;
        UiSlant check = Fill(Slab(root, "Check", Theme.accentAlt, height - 16f), 8f, 8f, 8f, 8f);

        TextMeshProUGUI value = Italic(Label(root, "Value", "LIGADO", Theme.displayFont, Theme.sizeLabel, Theme.ink, TextAlignmentOptions.Center));
        Fill(value);

        toggle.targetGraphic = box;
        toggle.graphic = check;
        toggle.transition = Selectable.Transition.None;

        var readout = toggle.gameObject.AddComponent<UiControlReadout>();
        readout.Bind(toggle, value, null, Theme.ink, Theme.paper);

        var skin = toggle.gameObject.AddComponent<UiSlantButton>();
        skin.Bind(toggle, visual, null, label, shard);
        skin.SetColors(Theme.ink, Theme.paper, Theme.paper, Theme.ink);
        skin.SetMotion(1.1f, new Vector2(30f, 0f), -1.5f, 0.08f);
    }

    // Painel de opções montado em runtime (controles, acessibilidade), padrão 6.6: véu em tela cheia + janela ground
    // com sombra accent e retícula no canto. As linhas de dentro são criadas pelo próprio painel com o MenuStyle
    // configurado aqui. Cancelar (Esc/B) fecha o painel e devolve a seleção para quem abriu.
    private static GameObject OptionsPanel<TPanel>(Transform canvas, string name, Vector2 windowSize, float scale, Selectable opener)
        where TPanel : MonoBehaviour
    {
        RectTransform root = Fill(Node(name, canvas));
        Image veil = root.gameObject.AddComponent<Image>();
        veil.color = Theme.dim;
        veil.raycastTarget = true;

        RectTransform frame = Place(Node("Janela", root), Center, Center, new Vector2(0f, 48f), windowSize);
        frame.localScale = new Vector3(scale, scale, 1f);
        Enter(frame, Vector2.zero, 0f, 0.22f, 0.94f);
        Fill(Shadow(Slab(frame, "Placa", Theme.ground, windowSize.y, 0.1f), Theme.accent, 0.8f), -16f, -8f, -16f, -8f);
        Halftone(frame, "Retícula", Theme.groundLight, TopRight, TopRight, new Vector2(0f, 0f), new Vector2(windowSize.x * 0.45f, 70f),
            new Vector2(1f, 1f), new Vector2(0f, 0f), 12f, 10f);
        RectTransform window = Fill(Node("Fundo", frame));

        var panel = root.gameObject.AddComponent<TPanel>();
        SetRef(panel, "window", window);
        SetRef(panel, "opener", opener);
        SetValue(panel, "style", style =>
        {
            style.FindPropertyRelative("Font").objectReferenceValue = Theme.bodyFont;
            style.FindPropertyRelative("TitleFont").objectReferenceValue = Theme.displayFont;
            style.FindPropertyRelative("TitleSize").floatValue = 36f;
            style.FindPropertyRelative("LabelSize").floatValue = 22f;
            style.FindPropertyRelative("ButtonTextSize").floatValue = 20f;
            style.FindPropertyRelative("TextColor").colorValue = Theme.paper;
            style.FindPropertyRelative("DimColor").colorValue = Theme.dim;
            style.FindPropertyRelative("Kinetic").boolValue = true;
            style.FindPropertyRelative("InkColor").colorValue = Theme.ink;
            style.FindPropertyRelative("PaperColor").colorValue = Theme.paper;
            style.FindPropertyRelative("AccentColor").colorValue = Theme.accent;
            style.FindPropertyRelative("Slant").floatValue = Theme.slant;
        });

        var close = (UnityAction)Delegate.CreateDelegate(typeof(UnityAction), panel, "Close");
        BackAction(root.gameObject, close);
        PromptBar(root, PromptConfirm, PromptBack);

        Transition(root.gameObject); // Close() do painel toca a saída antes de desligar
        root.gameObject.SetActive(false);
        return root.gameObject;
    }

    // ───────────────────────────── Utilitários das cenas ─────────────────────────────

    // As cenas de menu foram montadas num canvas de 800 px de largura. Para trocar a referência para 1920×1080 sem
    // refazer a arte de fundo, os elementos antigos vão para uma camada que reproduz o canvas antigo em escala.
    private static void WrapLegacyLayer(Transform canvas, params string[] childNames)
    {
        if (canvas.Find(LegacyLayerName) != null) return;

        var scaler = canvas.GetComponent<CanvasScaler>();
        float oldWidth = scaler != null && scaler.referenceResolution.x > 0f ? scaler.referenceResolution.x : ReferenceResolution.x;
        float scale = ReferenceResolution.x / oldWidth;

        RectTransform layer = Place(Node(LegacyLayerName, canvas), Center, Center, Vector2.zero, ReferenceResolution / scale);
        layer.localScale = new Vector3(scale, scale, 1f);
        layer.SetAsFirstSibling();

        foreach (string childName in childNames)
        {
            Transform child = canvas.Find(childName);
            if (child != null) child.SetParent(layer, false);
        }
    }

    private static TComponent FindNamed<TComponent>(Transform parent, string name) where TComponent : Component
    {
        foreach (TComponent component in parent.GetComponentsInChildren<TComponent>(true))
        {
            if (component.name == name) return component;
        }

        return null;
    }

    private static void SelectFirst(Scene scene, GameObject target)
    {
        foreach (GameObject root in scene.GetRootGameObjects())
        {
            var eventSystem = root.GetComponentInChildren<EventSystem>(true);
            if (eventSystem == null) continue;
            eventSystem.firstSelectedGameObject = target;
            EditorUtility.SetDirty(eventSystem);
            return;
        }
    }
}
