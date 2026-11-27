using System;
using System.IO;
using System.Text;
using TMPro;
using UnityEditor;
using UnityEditor.Events;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.SceneManagement;
using UnityEngine.TextCore;
using UnityEngine.TextCore.LowLevel;
using UnityEngine.UI;

/// <summary>
/// Reconstrói a UI do jogo a partir do tema (Assets/UI/UiTheme) seguindo o designGuideline.md (raiz do projeto): HUD
/// e telas da run (prefab RunSystems), menu principal, configurações e o minimapa das fases. As views (RunHudView,
/// LevelResultView...) não mudam de lógica: o construtor só refaz a hierarquia visual e religa os campos delas.
/// Idempotente: rodar de novo depois de mexer no tema refaz tudo.
///
/// Menu: Tools → UI. Este arquivo tem o tema, as fontes e as peças comuns (§4 do guideline); as telas ficam nos
/// outros UiBuilder.*.cs.
/// </summary>
public static partial class UiBuilder
{
    public const string ThemePath = "Assets/UI/UiTheme.asset";

    private const string FontDir = "Assets/UI/Fonts";
    private const string ExampleFontDir = "Assets/TextMesh Pro/Examples & Extras/Fonts";
    private const string LogoFontPath = "Assets/TextMesh Pro/Fonts/ModernCosmo-q25Dr SDF.asset";
    private const string ShadowMaterialPath = FontDir + "/Display Shadow.mat";
    private const string OutlineMaterialPath = FontDir + "/Display Outline.mat";
    private const string LogoMaterialPath = FontDir + "/Logo.mat";
    private const int UiLayer = 5;

    private static readonly Vector2 ReferenceResolution = new Vector2(1920f, 1080f);

    private static readonly Vector2 Center = new Vector2(0.5f, 0.5f);
    private static readonly Vector2 TopLeft = new Vector2(0f, 1f);
    private static readonly Vector2 TopRight = new Vector2(1f, 1f);
    private static readonly Vector2 TopCenter = new Vector2(0.5f, 1f);
    private static readonly Vector2 MidLeft = new Vector2(0f, 0.5f);
    private static readonly Vector2 MidRight = new Vector2(1f, 0.5f);
    private static readonly Vector2 BottomLeft = new Vector2(0f, 0f);
    private static readonly Vector2 BottomRight = new Vector2(1f, 0f);
    private static readonly Vector2 BottomCenter = new Vector2(0.5f, 0f);

    // Tema em uso durante uma reconstrução.
    private static UiTheme Theme;

    // ───────────────────────────── Menu ─────────────────────────────

    [MenuItem("Tools/UI/Reconstruir tudo")]
    private static void RebuildAllMenu()
    {
        if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
        RebuildAll();
    }

    [MenuItem("Tools/UI/Reconstruir só a UI da run (HUD, resultado, upgrades, fim)")]
    private static void RebuildRunMenu()
    {
        Theme = EnsureTheme();
        RebuildRunUi();
        AssetDatabase.SaveAssets();
    }

    [MenuItem("Tools/UI/Reconstruir só a tela de carregamento")]
    private static void RebuildLoadingMenu()
    {
        Theme = EnsureTheme();
        RebuildLoadingScreen();
        AssetDatabase.SaveAssets();
    }

    [MenuItem("Tools/UI/Abrir tema")]
    private static void OpenTheme()
    {
        UiTheme theme = EnsureTheme();
        Selection.activeObject = theme;
        EditorGUIUtility.PingObject(theme);
    }

    [MenuItem("Tools/UI/Restaurar tokens do guideline")]
    private static void ResetThemeMenu()
    {
        UiTheme theme = EnsureTheme();
        if (!EditorUtility.DisplayDialog("Restaurar tokens", "Voltar cores, tamanhos, forma e movimento do tema aos valores do designGuideline.md? As fontes são mantidas.", "Restaurar", "Cancelar")) return;
        theme.ResetTokens();
        EditorUtility.SetDirty(theme);
        AssetDatabase.SaveAssetIfDirty(theme);
    }

    public static void RebuildAll()
    {
        Theme = EnsureTheme();
        RebuildRunUi();
        RebuildMainMenu();
        RebuildSettings();
        RebuildMinimap();
        RebuildLoadingScreen();
        AssetDatabase.SaveAssets();
        Debug.Log("[UI] - UI reconstruída a partir do tema (run, menu principal, configurações, minimapa e carregamento)");
    }

    // ───────────────────────────── Tema e fontes ─────────────────────────────

    public static UiTheme EnsureTheme()
    {
        Directory.CreateDirectory(FontDir);
        AssetDatabase.Refresh();

        var theme = AssetDatabase.LoadAssetAtPath<UiTheme>(ThemePath);
        if (theme == null)
        {
            theme = ScriptableObject.CreateInstance<UiTheme>();
            theme.version = UiTheme.CurrentVersion;
            AssetDatabase.CreateAsset(theme, ThemePath);
        }

        // Asset de uma versão anterior do guideline: assume os tokens novos uma vez (as fontes ficam).
        if (theme.version < UiTheme.CurrentVersion)
        {
            theme.Migrate();
            Debug.Log($"[UI] - Tema migrado para a versão {UiTheme.CurrentVersion} do designGuideline.md");
        }

        TMP_FontAsset fallback = TMP_Settings.defaultFontAsset;
        if (theme.displayFont == null) theme.displayFont = EnsureFont("Anton", fallback);
        if (theme.bodyFont == null) theme.bodyFont = EnsureFont("Oswald-Bold", fallback);
        if (theme.punchFont == null) theme.punchFont = EnsureFont("Bangers", theme.displayFont);
        if (theme.logoFont == null)
        {
            var logo = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(LogoFontPath);
            theme.logoFont = logo != null ? logo : theme.displayFont;
        }

        // O itálico sintético da fonte de títulos segue a inclinação dos blocos (um eixo só, §3.3).
        byte italic = (byte)Mathf.Clamp(Mathf.RoundToInt(theme.slant * 100f), 0, 100);
        foreach (TMP_FontAsset font in new[] { theme.displayFont, theme.punchFont })
        {
            if (font == null || font.italicStyle == italic) continue;
            font.italicStyle = italic;
            EditorUtility.SetDirty(font);
        }

        if (theme.displayFont != null)
        {
            theme.displayShadowMaterial = EnsureShadowMaterial(theme);
            theme.displayOutlineMaterial = EnsureOutlineMaterial(theme);
        }

        if (theme.logoFont != null) theme.logoMaterial = EnsureLogoMaterial(theme);

        EditorUtility.SetDirty(theme);
        AssetDatabase.SaveAssetIfDirty(theme);
        return theme;
    }

    // Copia o TTF (licença OFL) dos exemplos do TextMesh Pro para Assets/UI/Fonts e gera um font asset próprio, para a
    // UI não depender da pasta "Examples & Extras".
    private static TMP_FontAsset EnsureFont(string fontName, TMP_FontAsset fallback)
    {
        string assetPath = $"{FontDir}/{fontName} SDF.asset";
        var existing = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(assetPath);
        if (existing != null) return existing;

        string ttfPath = $"{FontDir}/{fontName}.ttf";
        if (AssetDatabase.LoadAssetAtPath<Font>(ttfPath) == null)
        {
            string source = $"{ExampleFontDir}/{fontName}.ttf";
            if (AssetDatabase.LoadAssetAtPath<Font>(source) == null || !AssetDatabase.CopyAsset(source, ttfPath))
            {
                Debug.LogWarning($"[UI] - Fonte '{fontName}.ttf' não encontrada; usando a fonte padrão do TextMesh Pro");
                return fallback;
            }

            AssetDatabase.ImportAsset(ttfPath);
        }

        var font = AssetDatabase.LoadAssetAtPath<Font>(ttfPath);
        TMP_FontAsset asset = TMP_FontAsset.CreateFontAsset(font, 96, 12, GlyphRenderMode.SDFAA, 2048, 2048, AtlasPopulationMode.Dynamic, true);
        if (asset == null) return fallback;

        asset.name = fontName + " SDF";
        AssetDatabase.CreateAsset(asset, assetPath);
        asset.material.name = fontName + " SDF Material";
        asset.atlasTexture.name = fontName + " SDF Atlas";
        AssetDatabase.AddObjectToAsset(asset.material, asset);
        AssetDatabase.AddObjectToAsset(asset.atlasTexture, asset);

        // Pré-carrega ASCII + Latin-1 (acentos do português) para o atlas não mudar a cada texto novo.
        var chars = new StringBuilder();
        for (int c = 32; c < 127; c++) chars.Append((char)c);
        for (int c = 160; c < 256; c++) chars.Append((char)c);
        chars.Append("–—…•×·");
        asset.TryAddCharacters(chars.ToString(), out _);

        EditorUtility.SetDirty(asset);
        AssetDatabase.SaveAssetIfDirty(asset);
        return asset;
    }

    // Variante da fonte de títulos com sombra dura deslocada (Underlay do shader SDF), na cor ink do tema.
    private static Material EnsureShadowMaterial(UiTheme theme)
    {
        var material = AssetDatabase.LoadAssetAtPath<Material>(ShadowMaterialPath);
        if (material == null)
        {
            material = new Material(theme.displayFont.material) { name = "Display Shadow" };
            AssetDatabase.CreateAsset(material, ShadowMaterialPath);
        }

        material.EnableKeyword("UNDERLAY_ON");
        material.SetColor("_UnderlayColor", theme.ink);
        material.SetFloat("_UnderlayOffsetX", 0.55f);
        material.SetFloat("_UnderlayOffsetY", -0.55f);
        material.SetFloat("_UnderlayDilate", 0f);
        material.SetFloat("_UnderlaySoftness", 0f);
        EditorUtility.SetDirty(material);
        return material;
    }

    // Variante só em contorno (face transparente), na cor paper: palavra-fantasma e ecos. A opacidade vem do alfa da
    // cor do texto.
    private static Material EnsureOutlineMaterial(UiTheme theme)
    {
        var material = AssetDatabase.LoadAssetAtPath<Material>(OutlineMaterialPath);
        if (material == null)
        {
            material = new Material(theme.displayFont.material) { name = "Display Outline" };
            AssetDatabase.CreateAsset(material, OutlineMaterialPath);
        }

        material.EnableKeyword("OUTLINE_ON");
        Color face = theme.paper;
        face.a = 0f;
        material.SetColor("_FaceColor", face);
        material.SetColor("_OutlineColor", theme.paper);
        material.SetFloat("_OutlineWidth", 0.14f);
        material.SetFloat("_FaceDilate", 0.1f);
        EditorUtility.SetDirty(material);
        return material;
    }

    // Logo com face sólida (a cor vem do texto), sem o contorno e o brilho do material original da fonte.
    private static Material EnsureLogoMaterial(UiTheme theme)
    {
        var material = AssetDatabase.LoadAssetAtPath<Material>(LogoMaterialPath);
        if (material == null)
        {
            material = new Material(theme.logoFont.material) { name = "Logo" };
            AssetDatabase.CreateAsset(material, LogoMaterialPath);
        }

        material.shaderKeywords = new string[0];
        material.SetColor("_FaceColor", Color.white);
        material.SetFloat("_OutlineWidth", 0f);
        material.SetColor("_OutlineColor", Color.clear);
        material.SetColor("_GlowColor", Color.clear);
        material.SetFloat("_FaceDilate", 0.05f);
        EditorUtility.SetDirty(material);
        return material;
    }

    // ───────────────────────────── Peças básicas ─────────────────────────────

    private static RectTransform Node(string name, Transform parent)
    {
        var go = new GameObject(name, typeof(RectTransform)) { layer = UiLayer };
        var rt = (RectTransform)go.transform;
        rt.SetParent(parent, false);
        return rt;
    }

    /// <summary>Ancora num ponto do pai (âncora e pivô em 0..1), com posição e tamanho em px de referência.</summary>
    private static T Place<T>(T component, Vector2 anchor, Vector2 pivot, Vector2 position, Vector2 size, float angle = 0f) where T : Component
    {
        var rt = (RectTransform)component.transform;
        rt.anchorMin = rt.anchorMax = anchor;
        rt.pivot = pivot;
        rt.anchoredPosition = position;
        rt.sizeDelta = size;
        rt.localRotation = Quaternion.Euler(0f, 0f, angle);
        return component;
    }

    /// <summary>Estica para preencher o pai, com margens (esquerda, baixo, direita, cima).</summary>
    private static T Fill<T>(T component, float left = 0f, float bottom = 0f, float right = 0f, float top = 0f) where T : Component
    {
        var rt = (RectTransform)component.transform;
        rt.anchorMin = Vector2.zero;
        rt.anchorMax = Vector2.one;
        rt.pivot = new Vector2(0.5f, 0.5f);
        rt.offsetMin = new Vector2(left, bottom);
        rt.offsetMax = new Vector2(-right, -top);
        return component;
    }

    /// <summary>Bloco inclinado. <paramref name="height"/> define a inclinação (altura × slant do tema).</summary>
    private static UiSlant Slab(Transform parent, string name, Color color, float height, float slantScale = 1f)
    {
        var slab = Node(name, parent).gameObject.AddComponent<UiSlant>();
        slab.color = color;
        slab.Skew = height * Theme.slant * slantScale;
        slab.raycastTarget = false;
        return slab;
    }

    /// <summary>Sombra dura no deslocamento do tema, multiplicado por <paramref name="scale"/> (chips 0,6; heróis 1,6).</summary>
    private static UiSlant Shadow(UiSlant slab, Color color, float scale = 1f)
    {
        slab.ShadowColor = color;
        slab.ShadowOffset = Theme.shadowOffset * scale;
        return slab;
    }

    private static TextMeshProUGUI Label(Transform parent, string name, string text, TMP_FontAsset font, float size, Color color,
        TextAlignmentOptions alignment = TextAlignmentOptions.Left, bool wrap = false, bool upper = true)
    {
        var tmp = Node(name, parent).gameObject.AddComponent<TextMeshProUGUI>();
        if (font != null) tmp.font = font;
        tmp.text = text;
        tmp.fontSize = Mathf.Max(size, Theme.sizeMin);
        tmp.color = color;
        tmp.alignment = alignment;
        tmp.textWrappingMode = wrap ? TextWrappingModes.Normal : TextWrappingModes.NoWrap;
        tmp.overflowMode = TextOverflowModes.Overflow;
        tmp.fontStyle = upper ? FontStyles.UpperCase : FontStyles.Normal;
        tmp.raycastTarget = false;
        return tmp;
    }

    /// <summary>Itálico com a inclinação do tema (itens em cascata e títulos).</summary>
    private static TextMeshProUGUI Italic(TextMeshProUGUI tmp)
    {
        tmp.fontStyle |= FontStyles.Italic;
        return tmp;
    }

    /// <summary>Sombra dura ink no texto de exibição (material Display Shadow), para display sobre arte ou retícula.</summary>
    private static TextMeshProUGUI HardShadow(TextMeshProUGUI tmp)
    {
        if (Theme.displayShadowMaterial != null && tmp.font == Theme.displayFont) tmp.fontSharedMaterial = Theme.displayShadowMaterial;
        return tmp;
    }

    /// <summary>Encolhe o texto para caber na caixa (nomes de fase e de upgrade variam). Nunca abaixo do piso do tema.</summary>
    private static TextMeshProUGUI AutoSize(TextMeshProUGUI tmp, float minSize)
    {
        tmp.enableAutoSizing = true;
        tmp.fontSizeMax = tmp.fontSize;
        tmp.fontSizeMin = Mathf.Max(minSize, Theme.sizeMin);
        return tmp;
    }

    /// <summary>Fonte de "grito" quando ela tem todos os glifos do texto (em caixa alta); senão a de títulos.</summary>
    private static TMP_FontAsset PunchFont(string text)
    {
        TMP_FontAsset punch = Theme.punchFont;
        if (punch != null && punch.HasCharacters(text.ToUpperInvariant(), out uint[] _, false, true)) return punch;
        return Theme.displayFont;
    }

    /// <summary>
    /// Largura do texto numa linha, pelas métricas da fonte. Não usa GetPreferredValues do TMP, que devolve valores
    /// errados para objetos dentro de um prefab aberto por LoadPrefabContents (o texto ainda não foi inicializado).
    /// </summary>
    private static float PreferredWidth(TextMeshProUGUI tmp)
    {
        TMP_FontAsset font = tmp.font;
        string text = (tmp.fontStyle & FontStyles.UpperCase) != 0 ? tmp.text.ToUpperInvariant() : tmp.text;
        if (font == null || string.IsNullOrEmpty(text)) return 0f;

        font.TryAddCharacters(text, out string _);
        FaceInfo face = font.faceInfo;
        float scale = tmp.fontSize / face.pointSize * face.scale;
        float width = 0f;
        foreach (char c in text)
        {
            if (font.characterLookupTable.TryGetValue(c, out TMP_Character character) && character.glyph != null)
            {
                width += character.glyph.metrics.horizontalAdvance * character.glyph.scale * scale;
            }
            else
            {
                width += tmp.fontSize * 0.5f;
            }
        }

        width += tmp.characterSpacing * 0.01f * tmp.fontSize * Mathf.Max(0, text.Length - 1);
        if ((tmp.fontStyle & FontStyles.Italic) != 0) width += tmp.fontSize * font.italicStyle * 0.005f;
        return width;
    }

    private static UiEnter Enter(Component target, Vector2 fromOffset, float delay, float duration = -1f, float scale = 1f, float angle = 0f)
    {
        var enter = target.gameObject.AddComponent<UiEnter>();
        enter.Setup(fromOffset, delay, duration > 0f ? duration : Theme.enterDuration, scale, angle);
        return enter;
    }

    private static UiDrift Drift(Component target, Vector2 move, float angle, float scale, float speed, float phase)
    {
        var drift = target.gameObject.AddComponent<UiDrift>();
        drift.Setup(move, angle, scale, speed, phase);
        return drift;
    }

    /// <summary>Atraso do elemento <paramref name="index"/> de uma cascata (§3.5).</summary>
    private static float Stagger(int index, float start = 0.1f)
    {
        return start + index * Theme.stagger;
    }

    /// <summary>Posição da linha <paramref name="index"/> de uma lista em cascata a partir de <paramref name="origin"/>.</summary>
    private static Vector2 Cascade(int index, Vector2 origin)
    {
        return origin + Theme.cascadeStep * index;
    }

    private static Color WithAlpha(Color color, float alpha)
    {
        color.a = alpha;
        return color;
    }

    // ───────────────────────────── Texturas (camada 2) ─────────────────────────────

    /// <summary>Retícula com rampa de <paramref name="from"/> (pontos cheios) a <paramref name="to"/> (somem), em 0..1 do retângulo.</summary>
    private static UiHalftone Halftone(Transform parent, string name, Color color, Vector2 anchor, Vector2 pivot, Vector2 position, Vector2 size,
        Vector2 from, Vector2 to, float spacing = 24f, float dot = 20f)
    {
        var halftone = Node(name, parent).gameObject.AddComponent<UiHalftone>();
        halftone.color = color;
        halftone.raycastTarget = false;
        halftone.Setup(spacing, dot, 0f, from, to, 1.2f);
        return Place(halftone, anchor, pivot, position, size);
    }

    /// <summary>Raios saindo de <paramref name="focus"/> (posição relativa ao centro do pai), com balanço lento.</summary>
    private static UiBurst Rays(Transform parent, Vector2 focus, Color color, int count = 18)
    {
        var rays = Node("Rays", parent).gameObject.AddComponent<UiBurst>();
        rays.color = color;
        rays.raycastTarget = false;
        rays.Setup(UiBurst.Shape.Rays, count, 0.5f, 0.3f, 11, 0.1f);
        Place(rays, Center, Center, focus, new Vector2(3400f, 3400f));
        Drift(rays, Vector2.zero, 2.5f, 0f, 0.04f, 0f);
        return rays;
    }

    /// <summary>
    /// Camadas 1–2 de uma tela que cobre o jogo (o véu já vem do ResetPanel): retícula a partir de um canto e, opcional,
    /// raios saindo de <paramref name="raysFocus"/> (posição relativa ao centro).
    /// </summary>
    private static void Backdrop(RectTransform panel, Vector2? raysFocus, Vector2 halftoneCorner)
    {
        // Texturas leves sobre o véu translúcido: a fase continua aparecendo por trás (§3.1, véu).
        if (raysFocus.HasValue) Rays(panel, raysFocus.Value, WithAlpha(Theme.groundLight, 0.35f));
        Halftone(panel, "Halftone", WithAlpha(Theme.groundLight, 0.6f), halftoneCorner, halftoneCorner, Vector2.zero, new Vector2(1040f, 560f),
            halftoneCorner, Vector2.one - halftoneCorner);
    }

    /// <summary>
    /// Entrada e saída animadas da tela/painel <paramref name="root"/> (§3.5). Quem mostra e esconde deve usar
    /// UiTransition.SetVisible / Show / Hide em vez de SetActive.
    /// </summary>
    private static UiTransition Transition(GameObject root)
    {
        var transition = root.GetComponent<UiTransition>();
        if (transition == null) transition = root.AddComponent<UiTransition>();
        transition.Setup(Theme.exitDuration);
        return transition;
    }

    /// <summary>Palavra gigante em contorno (camada 2), a ~10 % de opacidade. Vertical = girada 90° (lida de baixo para cima).</summary>
    private static TextMeshProUGUI GhostWord(Transform parent, string word, Vector2 anchor, Vector2 position, float size, bool vertical, float alpha = 0.1f)
    {
        TextMeshProUGUI ghost = Label(parent, "GhostWord", word, Theme.displayFont, size, WithAlpha(Theme.paper, alpha), TextAlignmentOptions.Center);
        if (Theme.displayOutlineMaterial != null) ghost.fontSharedMaterial = Theme.displayOutlineMaterial;
        float width = PreferredWidth(ghost) + size;
        Place(ghost, anchor, Center, position, new Vector2(width, size * 1.3f), vertical ? 90f : 0f);
        return ghost;
    }

    /// <summary>Cópia deslocada de um texto, atrás dele, numa cor só: a sombra colorida "fora de registro".</summary>
    private static TextMeshProUGUI Echo(TextMeshProUGUI source, Color color, Vector2 offset)
    {
        TextMeshProUGUI echo = Label(source.transform.parent, source.name + "Echo", source.text, source.font, source.fontSize, color, source.alignment);
        echo.fontStyle = source.fontStyle;
        echo.characterSpacing = source.characterSpacing;
        var from = (RectTransform)source.transform;
        var to = (RectTransform)echo.transform;
        to.anchorMin = from.anchorMin;
        to.anchorMax = from.anchorMax;
        to.pivot = from.pivot;
        to.sizeDelta = from.sizeDelta;
        to.localRotation = from.localRotation;
        to.anchoredPosition = from.anchoredPosition + offset;
        to.SetSiblingIndex(from.GetSiblingIndex());
        return echo;
    }

    // ───────────────────────────── Estrutura e conteúdo (camadas 3–5) ─────────────────────────────

    /// <summary>
    /// Cunha de ground na esquerda dos menus, com filete accent e retícula subindo da base (padrão 6.1).
    /// <paramref name="width"/> é a largura do retângulo da cunha (a borda direita é inclinada).
    /// </summary>
    private static void Wedge(RectTransform parent, float width)
    {
        const float height = 1500f;
        float skew = height * Theme.slant * 0.9f;

        UiSlant accent = Slab(parent, "WedgeAccent", Theme.accent, height, 0.9f);
        Place(accent, MidLeft, MidLeft, new Vector2(-250f, 0f), new Vector2(width, height));
        accent.Skew = skew;
        Drift(accent, new Vector2(10f, 0f), 0f, 0f, 0.12f, 0f);

        UiSlant ground = Slab(parent, "WedgeGround", WithAlpha(Theme.ground, 0.96f), height, 0.9f);
        Place(ground, MidLeft, MidLeft, new Vector2(-300f, 0f), new Vector2(width, height));
        ground.Skew = skew;

        // Mais estreita que a cunha: a borda direita da cunha é inclinada e a retícula não pode vazar para a arte.
        Halftone(parent, "WedgeHalftone", Theme.groundLight, BottomLeft, BottomLeft, Vector2.zero, new Vector2(width - 500f, 760f),
            new Vector2(0f, 0f), new Vector2(1f, 1f));
    }

    /// <summary>
    /// Título de tela (padrão 6.x): barra accent que sangra da esquerda, título itálico paper com sombra dura e o eco em
    /// contorno, maior, atrás. Fica no topo esquerdo, no eixo da tela.
    /// </summary>
    private static TextMeshProUGUI TitleBlock(RectTransform parent, string text)
    {
        const float barHeight = 150f;
        RectTransform header = Place(Node("Header", parent), TopLeft, TopLeft, Vector2.zero, Vector2.zero, Theme.tilt);
        Enter(header, new Vector2(-1400f, 0f), 0f, 0.34f);

        // Eco: a mesma palavra em contorno, bem maior, deslocada para a direita e cortada pela borda de cima (textura).
        TextMeshProUGUI ghost = Label(header, "TitleGhost", text, Theme.displayFont, Theme.sizeTitle * 1.8f, WithAlpha(Theme.paper, 0.1f));
        Italic(ghost);
        if (Theme.displayOutlineMaterial != null) ghost.fontSharedMaterial = Theme.displayOutlineMaterial;
        Place(ghost, TopLeft, TopLeft, new Vector2(Theme.safeX + 260f, 70f), new Vector2(3000f, 260f));

        UiSlant bar = Shadow(Slab(header, "TitleBar", Theme.accent, barHeight), Theme.ink, 1.4f);

        TextMeshProUGUI title = HardShadow(Italic(Label(header, "TitleText", text, Theme.displayFont, Theme.sizeTitle, Theme.paper)));
        Place(title, TopLeft, TopLeft, new Vector2(Theme.safeX, -Theme.safeY - 6f), new Vector2(1500f, barHeight));
        AutoSize(title, Theme.sizeTitle * 0.6f);

        float width = Mathf.Min(PreferredWidth(title), 1500f);
        Place(bar, TopLeft, TopLeft, new Vector2(-80f, -Theme.safeY - 20f), new Vector2(width + Theme.safeX + 220f, barHeight));
        bar.transform.SetSiblingIndex(ghost.transform.GetSiblingIndex() + 1);
        return title;
    }

    /// <summary>
    /// Item de menu em cascata (padrão 6.1): a palavra grande sem caixa; selecionado, ganha o estilhaço paper com sombra
    /// accent, vira ink, cresce e avança. O retângulo do item acompanha a largura da palavra.
    /// </summary>
    private static Button TypeItem(RectTransform parent, string name, string text, Vector2 position, float delay, float size = -1f)
    {
        return SkinTypeItem(Node(name, parent), text, position, delay, size > 0f ? size : Theme.sizeItem);
    }

    /// <summary>
    /// Botão de placa (ações de confirmação: CONTINUAR, VOLTAR AO MENU) dentro de <paramref name="root"/>, que já pode
    /// ter um Button com onClick configurado: placa ink com sombra accent e cunha-cursor; selecionado, placa paper com
    /// texto ink, avança e cresce.
    /// </summary>
    private static Button PlateButton(RectTransform root, string label, float fontSize, out TextMeshProUGUI text,
        TextAlignmentOptions alignment = TextAlignmentOptions.Center)
    {
        // Reconstrução: tira a pele anterior antes de montar a nova.
        Remove<UiSlantButton>(root.gameObject);

        float height = root.sizeDelta.y;
        RectTransform visual = Fill(Node("Visual", root));

        UiSlant plate = Fill(Shadow(Slab(visual, "Plate", Theme.ink, height), Theme.accent));
        plate.raycastTarget = true;

        // Cunha de destaque na ponta esquerda: o "cursor" do item selecionado.
        UiSlant cursor = Slab(visual, "Cursor", Theme.accent, height);
        Place(cursor, MidLeft, new Vector2(1f, 0.5f), new Vector2(-14f, 0f), new Vector2(26f, height));

        text = Italic(Label(visual, "Label", label, Theme.displayFont, fontSize, Theme.paper, alignment));
        Fill(text, height * 0.45f, 0f, height * 0.35f, 0f);
        AutoSize(text, fontSize * 0.6f);

        var button = root.GetComponent<Button>();
        if (button == null) button = root.gameObject.AddComponent<Button>();
        button.transition = Selectable.Transition.None;
        button.targetGraphic = plate;

        var skin = root.gameObject.AddComponent<UiSlantButton>();
        skin.Bind(button, visual, plate, text, cursor);
        skin.SetColors(Theme.ink, Theme.paper, Theme.paper, Theme.ink);
        skin.SetMotion(1.08f, new Vector2(26f, 0f), 0f, 0.06f);
        return button;
    }

    /// <summary>Etiqueta pequena (ALVO, LIMITE, NOTA). Devolve o texto; a placa é o pai dele.</summary>
    private static TextMeshProUGUI Chip(Transform parent, string name, string text, Color plate, Color ink, float height, float fontSize,
        Color? shadow = null, TMP_FontAsset font = null)
    {
        UiSlant slab = Slab(parent, name, plate, height);
        if (shadow.HasValue) Shadow(slab, shadow.Value, 0.6f);
        TextMeshProUGUI label = Label(slab.transform, "Text", text, font != null ? font : Theme.displayFont, fontSize, ink, TextAlignmentOptions.Center);
        Fill(label, height * 0.3f, 0f, height * 0.3f, 0f);
        AutoSize(label, fontSize * 0.7f);
        return label;
    }

    /// <summary>Carimbo: estrela de quadrinho com sombra dura ink e a letra em cima (padrão 6.2). Devolve a estrela.</summary>
    private static UiBurst Stamp(Transform parent, string name, Color color, Vector2 size)
    {
        var star = Node(name, parent).gameObject.AddComponent<UiBurst>();
        star.color = color;
        star.raycastTarget = false;
        star.Setup(UiBurst.Shape.Star, 13, 0.74f, 0.2f, 5);
        star.ShadowColor = Theme.ink;
        star.ShadowOffset = Theme.shadowOffset * 1.8f;
        return Fill(star);
    }

    /// <summary>Fita de isolamento atravessando o pai, com <paramref name="text"/> repetido nos vãos (§4: no máximo uma por tela).</summary>
    private static UiTape Tape(Transform parent, string text, Color band, Color stripes, Color ink, Vector2 position, float width, float height, float angle)
    {
        var tape = Node("Tape", parent).gameObject.AddComponent<UiTape>();
        tape.color = band;
        tape.raycastTarget = false;
        tape.Setup(620f, 4, height * 0.36f, height * 0.26f, 0.7f, stripes);
        Place(tape, Center, Center, position, new Vector2(width, height), angle);

        for (int i = 0; (i + 1) * tape.Period <= width + tape.Period * 0.5f; i++)
        {
            float x = tape.GapCenter(i);
            if (x > width) break;
            TextMeshProUGUI label = Italic(Label(tape.transform, "TapeText", text, PunchFont(text), height * 0.62f, ink, TextAlignmentOptions.Center));
            Place(label, MidLeft, Center, new Vector2(x, 0f), new Vector2(tape.Period - tape.GroupWidth, height));
        }

        return tape;
    }

    // ───────────────────────────── Navegação (camada 6) ─────────────────────────────

    private readonly struct Prompt
    {
        public readonly string Keyboard;
        public readonly string Gamepad;
        public readonly string Verb;

        public Prompt(string keyboard, string gamepad, string verb)
        {
            Keyboard = keyboard;
            Gamepad = gamepad;
            Verb = verb;
        }
    }

    private static readonly Prompt PromptConfirm = new Prompt("ENTER", UiPromptBar.South, "CONFIRMAR");
    private static readonly Prompt PromptBack = new Prompt("ESC", UiPromptBar.East, "VOLTAR");
    private static readonly Prompt PromptChoose = new Prompt("1 2 3", "", "ESCOLHER");

    /// <summary>Legenda de comandos no canto inferior direito, numa placa ink que cresce para a esquerda (§7).</summary>
    private static UiPromptBar PromptBar(RectTransform parent, params Prompt[] prompts)
    {
        const float chipHeight = 44f;
        RectTransform bar = Place(Node("PromptBar", parent), BottomRight, BottomRight, new Vector2(-Theme.safeX, Theme.safeY), new Vector2(0f, 64f));
        UiSlant plate = bar.gameObject.AddComponent<UiSlant>();
        plate.color = WithAlpha(Theme.ink, 0.88f);
        plate.Skew = 64f * Theme.slant;
        plate.raycastTarget = false;

        var layout = bar.gameObject.AddComponent<HorizontalLayoutGroup>();
        layout.padding = new RectOffset(34, 34, 10, 10);
        layout.spacing = 34f;
        layout.childAlignment = TextAnchor.MiddleRight;
        layout.childControlWidth = true;
        layout.childControlHeight = true;
        layout.childForceExpandWidth = false;
        layout.childForceExpandHeight = false;
        var fitter = bar.gameObject.AddComponent<ContentSizeFitter>();
        fitter.horizontalFit = ContentSizeFitter.FitMode.PreferredSize;
        fitter.verticalFit = ContentSizeFitter.FitMode.PreferredSize;

        var entries = new UiPromptBar.Entry[prompts.Length];
        for (int i = 0; i < prompts.Length; i++)
        {
            Prompt prompt = prompts[i];
            RectTransform entry = Node("Prompt" + i, bar);
            var entryLayout = entry.gameObject.AddComponent<HorizontalLayoutGroup>();
            entryLayout.spacing = 12f;
            entryLayout.childAlignment = TextAnchor.MiddleLeft;
            entryLayout.childControlWidth = true;
            entryLayout.childControlHeight = true;
            entryLayout.childForceExpandWidth = false;
            entryLayout.childForceExpandHeight = false;

            RectTransform chip = Node("Key", entry);
            UiSlant chipPlate = chip.gameObject.AddComponent<UiSlant>();
            chipPlate.color = Theme.paper;
            chipPlate.Skew = chipHeight * Theme.slant;
            chipPlate.raycastTarget = false;
            var chipLayout = chip.gameObject.AddComponent<HorizontalLayoutGroup>();
            chipLayout.padding = new RectOffset(18, 18, 0, 0);
            chipLayout.childAlignment = TextAnchor.MiddleCenter;
            chipLayout.childControlWidth = true;
            chipLayout.childControlHeight = true;
            chipLayout.childForceExpandWidth = false;
            chipLayout.childForceExpandHeight = true;
            var chipElement = chip.gameObject.AddComponent<LayoutElement>();
            chipElement.minHeight = chipElement.preferredHeight = chipHeight;
            chipElement.minWidth = chipHeight;

            TextMeshProUGUI key = Label(chip, "KeyText", prompt.Keyboard, Theme.displayFont, Theme.sizeCaption + 2f, Theme.ink, TextAlignmentOptions.Center);
            Label(entry, "Verb", prompt.Verb, Theme.bodyFont, Theme.sizeCaption, Theme.paper, TextAlignmentOptions.MidlineLeft);

            entries[i] = new UiPromptBar.Entry { root = entry.gameObject, key = key, keyboard = prompt.Keyboard, gamepad = prompt.Gamepad };
        }

        var component = bar.gameObject.AddComponent<UiPromptBar>();
        component.SetEntries(entries);
        Enter(bar, new Vector2(0f, -120f), 0.3f);
        return component;
    }

    /// <summary>Cancelar (Esc / B) chama <paramref name="action"/> enquanto <paramref name="host"/> estiver ativo (§7).</summary>
    private static UiBackAction BackAction(GameObject host, UnityAction action)
    {
        Remove<UiBackAction>(host);
        var back = host.AddComponent<UiBackAction>();
        UnityEventTools.AddPersistentListener(back.OnBack, action);
        return back;
    }

    // ───────────────────────────── Utilitários ─────────────────────────────

    private static void ClearChildren(Transform parent)
    {
        for (int i = parent.childCount - 1; i >= 0; i--)
        {
            UnityEngine.Object.DestroyImmediate(parent.GetChild(i).gameObject);
        }
    }

    private static void Remove<TComponent>(GameObject go) where TComponent : Component
    {
        var component = go.GetComponent<TComponent>();
        if (component != null) UnityEngine.Object.DestroyImmediate(component);
    }

    private static void SetRef(UnityEngine.Object target, string property, UnityEngine.Object value)
    {
        var so = new SerializedObject(target);
        SerializedProperty p = so.FindProperty(property);
        if (p == null)
        {
            Debug.LogError($"[UI] - Campo '{property}' não existe em {target.GetType().Name}");
            return;
        }

        p.objectReferenceValue = value;
        so.ApplyModifiedPropertiesWithoutUndo();
    }

    private static void SetRefs(UnityEngine.Object target, string property, params UnityEngine.Object[] values)
    {
        SetValue(target, property, p =>
        {
            p.arraySize = values.Length;
            for (int i = 0; i < values.Length; i++) p.GetArrayElementAtIndex(i).objectReferenceValue = values[i];
        });
    }

    private static void SetValue(UnityEngine.Object target, string property, Action<SerializedProperty> write)
    {
        var so = new SerializedObject(target);
        SerializedProperty p = so.FindProperty(property);
        if (p == null)
        {
            Debug.LogError($"[UI] - Campo '{property}' não existe em {target.GetType().Name}");
            return;
        }

        write(p);
        so.ApplyModifiedPropertiesWithoutUndo();
    }

    private static void ConfigureCanvas(GameObject canvasObject)
    {
        var scaler = canvasObject.GetComponent<CanvasScaler>();
        if (scaler == null) scaler = canvasObject.AddComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = ReferenceResolution;
        scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.MatchWidthOrHeight;
        scaler.matchWidthOrHeight = 0.5f;
    }

    /// <summary>Abre a cena (se ainda não estiver aberta), aplica a edição, salva e fecha de novo.</summary>
    private static void EditScene(string path, Action<Scene> edit)
    {
        Scene scene = SceneManager.GetSceneByPath(path);
        bool wasLoaded = scene.IsValid() && scene.isLoaded;
        if (!wasLoaded) scene = EditorSceneManager.OpenScene(path, OpenSceneMode.Additive);

        try
        {
            edit(scene);
            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
        }
        finally
        {
            if (!wasLoaded) EditorSceneManager.CloseScene(scene, true);
        }
    }

    private static GameObject FindRoot(Scene scene, string name)
    {
        foreach (GameObject root in scene.GetRootGameObjects())
        {
            if (root.name == name) return root;
        }

        return null;
    }
}
