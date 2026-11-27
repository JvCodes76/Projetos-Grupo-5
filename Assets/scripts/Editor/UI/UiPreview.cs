using System;
using System.IO;
using System.Reflection;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using Object = UnityEngine.Object;

/// <summary>
/// Gera imagens das telas sem entrar em Play Mode (Tools → UI → Capturar prévias): clona o canvas para uma cena de
/// pré-visualização, liga o painel pedido e renderiza num JPG em Temp/UiPreview. Nada é salvo em cena ou prefab.
/// Serve para conferir o resultado depois de mexer no tema (checklist do designGuideline.md §11); as animações de
/// entrada aparecem na pose final. Algumas prévias preenchem textos de pior caso (nome e descrição mais longos).
///
/// Linha de comando: -executeMethod UiPreview.RebuildAndCapture reconstrói tudo e captura.
/// </summary>
public static class UiPreview
{
    public const string DefaultOutputDir = "Temp/UiPreview";

    // O Unity apaga a pasta Temp ao sair: em batchmode, passe -previewDir <pasta> para guardar as imagens.
    private static string OutputDir = DefaultOutputDir;

    private const string RunPath = "Assets/_Roguelike/Prefabs/RunSystems.prefab";
    private const string MinimapPath = "Assets/Prefabs/Minimap.prefab";
    private const string SettingsPath = "Assets/Scenes/SettingsMenu.unity";

    [MenuItem("Tools/UI/Capturar prévias (Temp/UiPreview)")]
    private static void CaptureAllMenu()
    {
        CaptureAll();
        EditorUtility.RevealInFinder(OutputDir);
    }

    /// <summary>Reconstrói a UI a partir do tema e captura todas as prévias (para rodar em batchmode).</summary>
    public static void RebuildAndCapture()
    {
        string[] args = Environment.GetCommandLineArgs();
        int index = Array.IndexOf(args, "-previewDir");
        OutputDir = index >= 0 && index + 1 < args.Length ? args[index + 1] : DefaultOutputDir;

        UiBuilder.RebuildAll();
        CaptureAll();
        Debug.Log($"[UI] - Prévias geradas em {Path.GetFullPath(OutputDir)}");
    }

    public static void CaptureAll()
    {
        // As telas da run ficam sobre a arte do jogo (no lugar da fase), para conferir o véu translúcido.
        CapturePrefab(RunPath, "RunUI", "RunHud/Panel", "hud", GameStandIn);
        CapturePrefab(RunPath, "RunUI", "RunHud/Panel", "hud-alerta", c => { GameStandIn(c); HudWarning(c); });
        CapturePrefab(RunPath, "RunUI", "LevelResult/Panel", "resultado", GameStandIn);
        CapturePrefab(RunPath, "RunUI", "UpgradeSelection/Panel", "upgrades", c => { GameStandIn(c); WorstCaseCards(c); });
        CapturePrefab(RunPath, "RunUI", "RunEnd/Panel", "fim", GameStandIn);
        CapturePrefab(MinimapPath, null, null, "minimapa", c => { GameStandIn(c); DarkMap(c); });
        CaptureScene("Assets/Scenes/MainMenu.unity", "Canvas", null, "menu");
        CaptureScene(SettingsPath, "Canvas", null, "config");
        CaptureScene(SettingsPath, "Canvas", "RebindingPanel", "config-controles", BuildPanels);
        CaptureScene(SettingsPath, "Canvas", "FeedbackOptionsPanel", "config-acessibilidade", BuildPanels);
    }

    // ───────────────────────────── Estados de prévia ─────────────────────────────

    // Fora do Play Mode não há fase atrás da RunUI: a arte do menu (mesma cidade em pixel art) faz as vezes dela.
    private static void GameStandIn(GameObject canvas)
    {
        var art = AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/Menu/CyberDelivery_MenuScreen.png");
        if (art == null) return;

        var node = new GameObject("PreviewGameStandIn", typeof(RectTransform)) { layer = canvas.layer };
        var rt = (RectTransform)node.transform;
        rt.SetParent(canvas.transform, false);
        rt.SetAsFirstSibling();
        rt.anchorMin = Vector2.zero;
        rt.anchorMax = Vector2.one;
        rt.offsetMin = rt.offsetMax = Vector2.zero;
        var image = node.AddComponent<RawImage>();
        image.texture = art;
        image.raycastTarget = false;
    }

    // HUD com o alerta de tempo ligado (o que a RunHudView faz a 5 s do fim).
    private static void HudWarning(GameObject canvas)
    {
        var theme = AssetDatabase.LoadAssetAtPath<UiTheme>(UiBuilder.ThemePath);
        Transform slab = canvas.transform.Find("RunHud/Panel/TimerGroup/TimeSlab");
        if (theme == null || slab == null) return;
        slab.GetComponent<Graphic>().color = theme.accent;
        slab.Find("TimeText").GetComponent<TMP_Text>().color = theme.ink;
        var bar = canvas.transform.Find("RunHud/Panel/TimerGroup/TimeBarTrack/TimeBar").GetComponent<UiSlant>();
        bar.color = theme.accent;
        bar.Fill = 0.8f;
        slab.Find("TimeText").GetComponent<TMP_Text>().text = "00:16.2";
        var limit = slab.Find("LimitText").GetComponent<TMP_Text>();
        Color c = theme.ink;
        c.a = limit.color.a;
        limit.color = c;
    }

    // Cartas com raridades diferentes e os textos mais longos do jogo, para conferir se cabem.
    private static void WorstCaseCards(GameObject canvas)
    {
        Transform cards = canvas.transform.Find("UpgradeSelection/Panel/Cards");
        if (cards == null) return;

        (string rarity, Color color, string name, string description, string stack)[] samples =
        {
            ("COMUM", new Color(0.78f, 0.78f, 0.78f), "Aumento grande na velocidade", "Corre 20% mais rápido.", "ATÉ 3×"),
            ("ÉPICO", new Color(0.67f, 0.33f, 0.93f), "Lançador de Teia", "Mire em qualquer parede e dispare a teia: toque para se puxar, segure para balançar e solte para se lançar com o embalo. Cima/baixo encurta/alonga a teia. 5 usos por fase. +25% de alcance.", ""),
            ("LENDÁRIO", new Color(1f, 0.76f, 0.12f), "Tênis de Rodinha", "+15% de velocidade máxima e +25% de aceleração, mas vira bem mais devagar e quase não freia.", ""),
        };

        for (int i = 0; i < cards.childCount && i < samples.Length; i++)
        {
            Transform visual = cards.GetChild(i).Find("Enter/Visual");
            if (visual == null) continue;
            var s = samples[i];
            Tint(visual, "RarityBack", s.color, 1f);
            Tint(visual, "RarityStrip", s.color, 1f);
            Tint(visual, "RarityHalftone", s.color, 0.45f);
            SetText(visual, "RarityText", s.rarity, s.color);
            SetText(visual, "NameText", s.name, null);
            SetText(visual, "DescriptionText", s.description, null);
            SetText(visual, "StackText", s.stack, null);
            Transform icon = visual.Find("Icon");
            if (icon != null) icon.gameObject.SetActive(false);
        }

    }

    // O mapa só existe em jogo (foto da fase): na prévia, um retângulo escuro no lugar.
    private static void DarkMap(GameObject canvas)
    {
        foreach (RawImage image in canvas.GetComponentsInChildren<RawImage>(true))
        {
            if (image.texture == null) image.color = new Color(0.1f, 0.12f, 0.22f, 1f);
        }
    }

    // Os painéis de opção montam as linhas em runtime (Awake/OnEnable); fora do Play Mode, chama a montagem direto.
    private static void BuildPanels(GameObject canvas)
    {
        foreach (MonoBehaviour panel in canvas.GetComponentsInChildren<MonoBehaviour>(true))
        {
            if (!(panel is RebindingPanel) && !(panel is FeedbackOptionsPanel)) continue;
            Invoke(panel, "Build");
            try
            {
                Invoke(panel, "Refresh");
            }
            catch (Exception e)
            {
                Debug.LogWarning($"[UI] - Prévia: {panel.GetType().Name}.Refresh falhou fora do Play Mode ({e.GetBaseException().Message})");
            }
        }
    }

    // Fora do Play Mode as peles de seleção não rodam: põe todas no estado normal e a primeira da tela em foco como
    // selecionada (é o item que o EventSystem seleciona ao abrir).
    private static void SnapSelection(Transform canvas, Transform focusRoot)
    {
        foreach (UiSlantButton skin in canvas.GetComponentsInChildren<UiSlantButton>(true)) skin.SnapTo(false);
        UiSlantButton first = focusRoot.GetComponentInChildren<UiSlantButton>(true);
        if (first != null) first.SnapTo(true);
    }

    private static void Invoke(object target, string method)
    {
        MethodInfo info = target.GetType().GetMethod(method, BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public);
        info?.Invoke(target, null);
    }

    private static void Tint(Transform parent, string child, Color color, float alpha, bool keepColor = false)
    {
        Transform t = parent.Find(child);
        if (t == null || !t.TryGetComponent(out Graphic graphic)) return;
        Color c = keepColor ? graphic.color : color;
        c.a = alpha;
        graphic.color = c;
    }

    private static void SetText(Transform parent, string child, string text, Color? color)
    {
        Transform t = parent.Find(child);
        if (t == null || !t.TryGetComponent(out TMP_Text tmp)) return;
        tmp.text = text;
        tmp.gameObject.SetActive(!string.IsNullOrEmpty(text));
        if (color.HasValue) tmp.color = color.Value;
    }

    // ───────────────────────────── Captura ─────────────────────────────

    /// <summary>Captura um canvas de dentro de um prefab (canvasPath nulo = a raiz), ligando o painel em <paramref name="panelPath"/>.</summary>
    public static string CapturePrefab(string prefabPath, string canvasPath, string panelPath, string fileName, Action<GameObject> prepare = null)
    {
        var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(prefabPath);
        if (prefab == null) return null;

        var instance = Object.Instantiate(prefab);
        instance.hideFlags = HideFlags.HideAndDontSave;
        try
        {
            Transform canvas = string.IsNullOrEmpty(canvasPath) ? instance.transform : instance.transform.Find(canvasPath);
            return canvas != null ? Render(canvas.gameObject, panelPath, fileName, instance, prepare) : null;
        }
        finally
        {
            Object.DestroyImmediate(instance);
        }
    }

    /// <summary>Captura um canvas de uma cena (aberta temporariamente, sem salvar).</summary>
    public static string CaptureScene(string scenePath, string canvasName, string panelPath, string fileName, Action<GameObject> prepare = null)
    {
        Scene scene = SceneManager.GetSceneByPath(scenePath);
        bool wasLoaded = scene.IsValid() && scene.isLoaded;
        if (!wasLoaded) scene = EditorSceneManager.OpenScene(scenePath, OpenSceneMode.Additive);

        GameObject clone = null;
        try
        {
            foreach (GameObject root in scene.GetRootGameObjects())
            {
                if (root.name != canvasName) continue;
                clone = Object.Instantiate(root);
                clone.hideFlags = HideFlags.HideAndDontSave;
                break;
            }

            return clone != null ? Render(clone, panelPath, fileName, clone, prepare) : null;
        }
        finally
        {
            if (clone != null) Object.DestroyImmediate(clone);
            if (!wasLoaded) EditorSceneManager.CloseScene(scene, true);
        }
    }

    private static string Render(GameObject canvasObject, string panelPath, string fileName, GameObject owner, Action<GameObject> prepare)
    {
        const int width = 1920;
        const int height = 1080;

        Scene preview = EditorSceneManager.NewPreviewScene();
        var cameraObject = new GameObject("UiPreviewCamera") { hideFlags = HideFlags.HideAndDontSave };
        var texture = new RenderTexture(width, height, 24, RenderTextureFormat.ARGB32);
        try
        {
            SceneManager.MoveGameObjectToScene(owner, preview);
            SceneManager.MoveGameObjectToScene(cameraObject, preview);

            var camera = cameraObject.AddComponent<Camera>();
            camera.scene = preview;
            camera.orthographic = true;
            camera.clearFlags = CameraClearFlags.SolidColor;
            camera.backgroundColor = new Color(0.16f, 0.2f, 0.3f, 1f); // faz as vezes do jogo atrás da UI
            camera.targetTexture = texture;
            camera.transform.position = new Vector3(0f, 0f, -100f);

            Transform focusRoot = canvasObject.transform;
            if (!string.IsNullOrEmpty(panelPath))
            {
                Transform panel = canvasObject.transform.Find(panelPath);
                if (panel != null)
                {
                    panel.gameObject.SetActive(true);
                    focusRoot = panel;
                }
            }

            prepare?.Invoke(canvasObject);
            SnapSelection(canvasObject.transform, focusRoot);

            var canvas = canvasObject.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceCamera;
            canvas.worldCamera = camera;
            canvas.planeDistance = 10f;

            // Refaz a escala do canvas para o tamanho da textura.
            var scaler = canvasObject.GetComponent<CanvasScaler>();
            if (scaler != null)
            {
                scaler.enabled = false;
                scaler.enabled = true;
            }

            // Imagem animada sem sprite inicial (ex.: RainFX) apareceria como um bloco branco fora do Play Mode.
            foreach (Animator animator in canvasObject.GetComponentsInChildren<Animator>(true))
            {
                var animated = animator.GetComponent<Image>();
                if (animated != null && animated.sprite == null) animated.enabled = false;
            }

            Canvas.ForceUpdateCanvases();
            foreach (LayoutGroup group in canvasObject.GetComponentsInChildren<LayoutGroup>(true))
            {
                LayoutRebuilder.ForceRebuildLayoutImmediate((RectTransform)group.transform);
            }

            Canvas.ForceUpdateCanvases();

            var request = new RenderPipeline.StandardRequest { destination = texture };
            if (RenderPipeline.SupportsRenderRequest(camera, request)) RenderPipeline.SubmitRenderRequest(camera, request);
            else camera.Render();

            RenderTexture previous = RenderTexture.active;
            RenderTexture.active = texture;
            var image = new Texture2D(width, height, TextureFormat.RGB24, false);
            image.ReadPixels(new Rect(0, 0, width, height), 0, 0);
            image.Apply();
            RenderTexture.active = previous;

            Directory.CreateDirectory(OutputDir);
            string path = $"{OutputDir}/{fileName}.jpg";
            File.WriteAllBytes(path, image.EncodeToJPG(85));
            Object.DestroyImmediate(image);
            return path;
        }
        finally
        {
            Cleanup(cameraObject, texture);
            EditorSceneManager.ClosePreviewScene(preview);
        }
    }

    private static void Cleanup(GameObject cameraObject, RenderTexture texture)
    {
        var camera = cameraObject.GetComponent<Camera>();
        if (camera != null) camera.targetTexture = null;
        texture.Release();
        Object.DestroyImmediate(texture);
        Object.DestroyImmediate(cameraObject);
    }
}
