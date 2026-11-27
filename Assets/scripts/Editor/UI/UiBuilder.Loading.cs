using TMPro;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Tela de carregamento entre cenas (prefab Resources/LoadingScreen, instanciado sob demanda pelo LoadingScreen).
/// Chão `ground` cheio (não há fase por trás para mostrar), manchete "CARREGANDO" numa placa `ink` sangrando da
/// esquerda e a barra segmentada `accentAlt` logo abaixo; retícula e palavra-fantasma como textura.
/// </summary>
public static partial class UiBuilder
{
    private const string LoadingScreenPath = "Assets/Resources/LoadingScreen.prefab";

    // Acima de toda UI do jogo (RunUI, menus): a tela cobre a troca de cena inteira.
    private const int LoadingSortingOrder = 1000;

    public static void RebuildLoadingScreen()
    {
        if (Theme == null) Theme = EnsureTheme();

        var root = new GameObject("LoadingScreen", typeof(RectTransform)) { layer = UiLayer };
        try
        {
            var canvas = root.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = LoadingSortingOrder;
            ConfigureCanvas(root);
            root.AddComponent<GraphicRaycaster>();
            var screen = root.AddComponent<LoadingScreen>();

            // Camada 1: chão cheio que também bloqueia cliques na cena que está saindo.
            RectTransform panel = Fill(Node("Panel", root.transform));
            var ground = panel.gameObject.AddComponent<Image>();
            ground.color = Theme.ground;
            ground.raycastTarget = true;
            Transition(panel.gameObject);

            // Camada 2: retícula do canto inferior direito e palavra-fantasma vertical na borda direita.
            Halftone(panel, "Halftone", WithAlpha(Theme.groundLight, 0.6f), BottomRight, BottomRight, Vector2.zero, new Vector2(1040f, 560f),
                Vector2.right, Vector2.up);
            GhostWord(panel, "CARREGANDO", MidRight, new Vector2(-Theme.safeX - 40f, 0f), Theme.sizeHero, true);

            // Camadas 3–4: manchete numa placa que sangra pela esquerda, barra logo abaixo, tudo no canto inferior esquerdo.
            RectTransform group = Place(Node("TitleGroup", panel), BottomLeft, BottomLeft, Vector2.zero, Vector2.zero, Theme.tilt * 0.5f);
            Enter(group, new Vector2(-900f, 0f), 0.02f);

            const float slabHeight = 150f;
            UiSlant slab = Shadow(Slab(group, "TitleSlab", Theme.ink, slabHeight), Theme.accent);
            Place(slab, BottomLeft, BottomLeft, new Vector2(-40f, Theme.safeY + 78f), new Vector2(920f, slabHeight));
            TextMeshProUGUI title = Italic(Label(slab.transform, "TitleText", "CARREGANDO", Theme.displayFont, Theme.sizeTitle, Theme.paper));
            Fill(title, Theme.safeX + 40f, 0f, 40f, 0f);

            const float barHeight = 22f;
            const int barSegments = 28;
            UiSlant track = Slab(group, "ProgressTrack", WithAlpha(Theme.ink, 0.85f), barHeight);
            Place(track, BottomLeft, BottomLeft, new Vector2(Theme.safeX, Theme.safeY + 18f), new Vector2(820f, barHeight));
            track.Segments = barSegments;
            track.SegmentGap = 5f;
            UiSlant bar = Fill(Slab(track.transform, "ProgressBar", Theme.accentAlt, barHeight));
            bar.Segments = barSegments;
            bar.SegmentGap = 5f;
            bar.Fill = 0f;

            panel.gameObject.SetActive(false);
            SetRef(screen, "panel", panel.gameObject);
            SetRef(screen, "progressBar", bar);

            PrefabUtility.SaveAsPrefabAsset(root, LoadingScreenPath);
        }
        finally
        {
            Object.DestroyImmediate(root);
        }
    }
}
