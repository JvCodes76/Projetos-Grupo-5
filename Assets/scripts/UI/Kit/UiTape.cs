using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Fita de isolamento: faixa chapada com grupos de listras diagonais a cada <see cref="period"/> px, deixando vãos
/// livres para texto (os textos são filhos posicionados pelo construtor nos centros dos vãos, ver
/// <see cref="GapCenter"/>). No máximo uma por tela, só em telas de desfecho (designGuideline.md §4).
/// </summary>
[AddComponentMenu("UI/Kit/Tape")]
[RequireComponent(typeof(CanvasRenderer))]
public sealed class UiTape : MaskableGraphic
{
    [Tooltip("Comprimento de um ciclo listras + vão (px).")]
    [Min(40f)] [SerializeField] private float period = 560f;

    [Tooltip("Quantas listras por grupo.")]
    [Range(1, 12)] [SerializeField] private int stripes = 4;

    [Tooltip("Largura de cada listra (px, medida na base).")]
    [Min(2f)] [SerializeField] private float stripeWidth = 22f;

    [Tooltip("Distância entre listras do grupo (px).")]
    [Min(0f)] [SerializeField] private float stripeGap = 18f;

    [Tooltip("Inclinação das listras: avanço do topo como fração da altura.")]
    [Range(0f, 1.5f)] [SerializeField] private float stripeSlant = 0.6f;

    [SerializeField] private Color stripeColor = Color.black;

    public float Period => period;

    /// <summary>Largura ocupada pelas listras de um grupo (px).</summary>
    public float GroupWidth => stripes * stripeWidth + (stripes - 1) * stripeGap + stripeSlant * rectTransform.rect.height;

    /// <summary>Centro (x local, a partir da borda esquerda) do vão de texto do ciclo <paramref name="index"/>.</summary>
    public float GapCenter(int index)
    {
        return index * period + GroupWidth + (period - GroupWidth) * 0.5f;
    }

    /// <summary>Configura por código (usado pelo construtor de telas).</summary>
    public void Setup(float cycle, int count, float width, float gap, float slant, Color stripe)
    {
        period = Mathf.Max(40f, cycle);
        stripes = Mathf.Clamp(count, 1, 12);
        stripeWidth = Mathf.Max(2f, width);
        stripeGap = Mathf.Max(0f, gap);
        stripeSlant = Mathf.Clamp(slant, 0f, 1.5f);
        stripeColor = stripe;
        SetVerticesDirty();
    }

    protected override void OnPopulateMesh(VertexHelper vh)
    {
        vh.Clear();

        Rect r = GetPixelAdjustedRect();
        if (r.width <= 0f || r.height <= 0f) return;

        Color32 band = color;
        AddQuad(vh, new Vector2(r.xMin, r.yMin), new Vector2(r.xMin, r.yMax), new Vector2(r.xMax, r.yMax), new Vector2(r.xMax, r.yMin), band);

        Color32 sc = stripeColor;
        sc.a = (byte)(sc.a * color.a);
        float lean = stripeSlant * r.height;

        for (float x0 = r.xMin; x0 < r.xMax; x0 += period)
        {
            for (int s = 0; s < stripes; s++)
            {
                float bx = x0 + s * (stripeWidth + stripeGap);
                float tx = bx + lean;
                if (tx + stripeWidth > r.xMax) break; // listra cortada no fim da fita: some em vez de vazar
                AddQuad(vh, new Vector2(bx, r.yMin), new Vector2(tx, r.yMax), new Vector2(tx + stripeWidth, r.yMax), new Vector2(bx + stripeWidth, r.yMin), sc);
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
