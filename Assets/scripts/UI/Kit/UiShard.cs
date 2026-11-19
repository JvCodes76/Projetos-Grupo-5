using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Estilhaço: polígono serrilhado que marca o item selecionado numa lista de palavras (o "rasgo" claro atrás do item em
/// foco). Desenhado em código, com uma segunda camada deslocada em outra cor (a sombra dura), na mesma malha.
/// A forma vem de <see cref="points"/> (coordenadas 0..1 do retângulo, em volta do centro) e é triangulada em leque a
/// partir do centro, então os pontos precisam formar um polígono "estrelado" em relação ao centro (o padrão é).
/// </summary>
[AddComponentMenu("UI/Kit/Shard")]
[RequireComponent(typeof(CanvasRenderer))]
public sealed class UiShard : MaskableGraphic
{
    // Rasgo horizontal com pontas agudas e serrilhado irregular em cima e embaixo.
    private static readonly Vector2[] DefaultPoints =
    {
        new Vector2(0.00f, 0.42f),
        new Vector2(0.05f, 0.86f),
        new Vector2(0.22f, 0.78f),
        new Vector2(0.38f, 1.00f),
        new Vector2(0.61f, 0.86f),
        new Vector2(0.80f, 0.97f),
        new Vector2(0.97f, 0.80f),
        new Vector2(1.00f, 0.52f),
        new Vector2(0.95f, 0.10f),
        new Vector2(0.74f, 0.20f),
        new Vector2(0.52f, 0.00f),
        new Vector2(0.30f, 0.14f),
        new Vector2(0.08f, 0.04f),
    };

    [Tooltip("Contorno do estilhaço em coordenadas 0..1 do retângulo, em ordem (horária ou anti-horária).")]
    [SerializeField] private Vector2[] points = (Vector2[])DefaultPoints.Clone();

    [Tooltip("Deslocamento da camada de sombra (px). Zero = sem sombra.")]
    [SerializeField] private Vector2 shadowOffset = new Vector2(14f, -12f);

    [SerializeField] private Color shadowColor = new Color(1f, 0.18f, 0.53f, 1f);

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

    /// <summary>Troca a forma (coordenadas 0..1 do retângulo). Nulo ou com menos de 3 pontos volta ao padrão.</summary>
    public void SetPoints(Vector2[] outline)
    {
        points = outline != null && outline.Length >= 3 ? (Vector2[])outline.Clone() : (Vector2[])DefaultPoints.Clone();
        SetVerticesDirty();
    }

    protected override void OnPopulateMesh(VertexHelper vh)
    {
        vh.Clear();

        Rect r = GetPixelAdjustedRect();
        Vector2[] outline = points != null && points.Length >= 3 ? points : DefaultPoints;
        if (r.width <= 0f || r.height <= 0f) return;

        if (shadowOffset != Vector2.zero && shadowColor.a > 0f)
        {
            Color32 sc = shadowColor;
            sc.a = (byte)(sc.a * color.a);
            AddFan(vh, r, outline, shadowOffset, sc);
        }

        AddFan(vh, r, outline, Vector2.zero, color);
    }

    private static void AddFan(VertexHelper vh, Rect r, Vector2[] outline, Vector2 offset, Color32 c)
    {
        int center = vh.currentVertCount;
        vh.AddVert(r.center + offset, c, Vector2.zero);

        for (int i = 0; i < outline.Length; i++)
        {
            Vector2 p = new Vector2(r.xMin + outline[i].x * r.width, r.yMin + outline[i].y * r.height);
            vh.AddVert(p + offset, c, Vector2.zero);
        }

        for (int i = 0; i < outline.Length; i++)
        {
            int a = center + 1 + i;
            int b = center + 1 + (i + 1) % outline.Length;
            vh.AddTriangle(center, a, b);
        }
    }
}
