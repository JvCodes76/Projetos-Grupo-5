using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Bloco inclinado da UI: um paralelogramo (ou trapézio) desenhado em código, sem sprite, nítido em qualquer
/// resolução. É a peça base do visual: faixas, placas de botão, etiquetas e barras de progresso.
/// Opcionalmente desenha uma "sombra" deslocada (segundo bloco de outra cor) na mesma malha, sem draw call extra, e
/// pode ser dividido em segmentos (barras segmentadas: cronômetro do HUD, volume).
/// </summary>
[AddComponentMenu("UI/Kit/Slant")]
[RequireComponent(typeof(CanvasRenderer))]
public sealed class UiSlant : MaskableGraphic
{
    [Tooltip("Quanto o topo da borda esquerda avança em relação à base (px). Positivo inclina para a direita.")]
    [SerializeField] private float skewLeft = 24f;

    [Tooltip("Idem para a borda direita. Igual à esquerda = paralelogramo; diferente = trapézio ou cunha.")]
    [SerializeField] private float skewRight = 24f;

    [Tooltip("Fração preenchida a partir da esquerda (barras de progresso).")]
    [Range(0f, 1f)] [SerializeField] private float fill = 1f;

    [Tooltip("Divide o bloco em N segmentos iguais (0 ou 1 = bloco inteiro). Com fill < 1, o segmento parcial é cortado.")]
    [Min(0)] [SerializeField] private int segments;

    [Tooltip("Vão entre segmentos (px).")]
    [Min(0f)] [SerializeField] private float segmentGap = 6f;

    [Tooltip("Deslocamento do bloco de sombra (px). Zero = sem sombra.")]
    [SerializeField] private Vector2 shadowOffset;

    [SerializeField] private Color shadowColor = Color.black;

    public float SkewLeft
    {
        get => skewLeft;
        set { if (!Mathf.Approximately(skewLeft, value)) { skewLeft = value; SetVerticesDirty(); } }
    }

    public float SkewRight
    {
        get => skewRight;
        set { if (!Mathf.Approximately(skewRight, value)) { skewRight = value; SetVerticesDirty(); } }
    }

    /// <summary>Define as duas bordas de uma vez (paralelogramo).</summary>
    public float Skew
    {
        set { SkewLeft = value; SkewRight = value; }
    }

    public float Fill
    {
        get => fill;
        set
        {
            float clamped = Mathf.Clamp01(value);
            if (!Mathf.Approximately(fill, clamped)) { fill = clamped; SetVerticesDirty(); }
        }
    }

    public int Segments
    {
        get => segments;
        set { int v = Mathf.Max(0, value); if (segments != v) { segments = v; SetVerticesDirty(); } }
    }

    public float SegmentGap
    {
        get => segmentGap;
        set { if (!Mathf.Approximately(segmentGap, value)) { segmentGap = Mathf.Max(0f, value); SetVerticesDirty(); } }
    }

    public Vector2 ShadowOffset
    {
        get => shadowOffset;
        set { if (shadowOffset != value) { shadowOffset = value; SetVerticesDirty(); } }
    }

    public Color ShadowColor
    {
        get => shadowColor;
        set { if (shadowColor != value) { shadowColor = value; SetVerticesDirty(); } }
    }

    protected override void OnPopulateMesh(VertexHelper vh)
    {
        vh.Clear();

        Rect r = GetPixelAdjustedRect();
        if (r.width <= 0f || r.height <= 0f || fill <= 0f) return;

        // A inclinação é centrada no retângulo: a base recua metade e o topo avança metade.
        float halfL = skewLeft * 0.5f;
        float halfR = skewRight * 0.5f;
        Vector2 bl = new Vector2(r.xMin - halfL, r.yMin);
        Vector2 tl = new Vector2(r.xMin + halfL, r.yMax);
        Vector2 tr = new Vector2(r.xMax + halfR, r.yMax);
        Vector2 br = new Vector2(r.xMax - halfR, r.yMin);

        Color32 sc = shadowColor;
        sc.a = (byte)(sc.a * color.a);
        bool shadow = shadowOffset != Vector2.zero && shadowColor.a > 0f;

        if (segments <= 1)
        {
            if (fill < 1f)
            {
                tr = Vector2.LerpUnclamped(tl, tr, fill);
                br = Vector2.LerpUnclamped(bl, br, fill);
            }

            if (shadow) AddQuad(vh, bl + shadowOffset, tl + shadowOffset, tr + shadowOffset, br + shadowOffset, sc);
            AddQuad(vh, bl, tl, tr, br, color);
            return;
        }

        // Segmentos: o bloco é fatiado ao longo do comprimento, com vãos iguais; o fill corta o último segmento aceso.
        float gapT = Mathf.Clamp01(segmentGap / Mathf.Max(1f, r.width));
        float segT = Mathf.Max(0.001f, (1f - gapT * (segments - 1)) / segments);
        for (int pass = shadow ? 0 : 1; pass < 2; pass++)
        {
            Vector2 offset = pass == 0 ? shadowOffset : Vector2.zero;
            Color32 c = pass == 0 ? sc : (Color32)color;
            for (int i = 0; i < segments; i++)
            {
                float t0 = i * (segT + gapT);
                if (t0 >= fill) break;
                float t1 = Mathf.Min(t0 + segT, fill);
                Vector2 sbl = Vector2.LerpUnclamped(bl, br, t0);
                Vector2 stl = Vector2.LerpUnclamped(tl, tr, t0);
                Vector2 str = Vector2.LerpUnclamped(tl, tr, t1);
                Vector2 sbr = Vector2.LerpUnclamped(bl, br, t1);
                AddQuad(vh, sbl + offset, stl + offset, str + offset, sbr + offset, c);
            }
        }
    }

    private static void AddQuad(VertexHelper vh, Vector2 bl, Vector2 tl, Vector2 tr, Vector2 br, Color32 c)
    {
        int start = vh.currentVertCount;
        vh.AddVert(bl, c, Vector2.zero);
        vh.AddVert(tl, c, Vector2.zero);
        vh.AddVert(tr, c, Vector2.zero);
        vh.AddVert(br, c, Vector2.zero);
        vh.AddTriangle(start, start + 1, start + 2);
        vh.AddTriangle(start, start + 2, start + 3);
    }
}
