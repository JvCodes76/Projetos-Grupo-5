using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Explosão de quadrinho, desenhada em código. Duas formas:
/// <list type="bullet">
/// <item><b>Star</b>: estrela de pontas irregulares preenchida (o carimbo da nota), com sombra dura opcional.</item>
/// <item><b>Rays</b>: raios saindo do centro até além dos cantos do retângulo (fundo de tela de resultado).</item>
/// </list>
/// As pontas irregulares são determinísticas (semente), então a forma não muda entre reconstruções.
/// </summary>
[AddComponentMenu("UI/Kit/Burst")]
[RequireComponent(typeof(CanvasRenderer))]
public sealed class UiBurst : MaskableGraphic
{
    public enum Shape
    {
        Star,
        Rays,
    }

    [SerializeField] private Shape shape = Shape.Star;

    [Tooltip("Número de pontas (Star) ou de raios (Rays).")]
    [Range(3, 64)] [SerializeField] private int points = 14;

    [Tooltip("Star: raio dos vales / raio das pontas. Rays: largura de cada raio como fração do passo angular.")]
    [Range(0.05f, 1f)] [SerializeField] private float inner = 0.72f;

    [Tooltip("Irregularidade do comprimento das pontas (0 = estrela regular).")]
    [Range(0f, 0.6f)] [SerializeField] private float jitter = 0.18f;

    [Tooltip("Rays: raio onde os raios começam, como fração do raio externo (0 = do centro).")]
    [Range(0f, 0.9f)] [SerializeField] private float hole;

    [SerializeField] private int seed = 7;

    [Tooltip("Deslocamento da sombra dura (px). Zero = sem sombra.")]
    [SerializeField] private Vector2 shadowOffset;

    [SerializeField] private Color shadowColor = Color.black;

    /// <summary>Configura por código (usado pelo construtor de telas).</summary>
    public void Setup(Shape burstShape, int count, float innerRatio, float irregularity, int randomSeed, float holeRatio = 0f)
    {
        shape = burstShape;
        points = Mathf.Clamp(count, 3, 64);
        inner = Mathf.Clamp(innerRatio, 0.05f, 1f);
        jitter = Mathf.Clamp(irregularity, 0f, 0.6f);
        seed = randomSeed;
        hole = Mathf.Clamp(holeRatio, 0f, 0.9f);
        SetVerticesDirty();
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
        if (r.width <= 0f || r.height <= 0f) return;

        Color32 sc = shadowColor;
        sc.a = (byte)(sc.a * color.a);
        bool shadow = shadowOffset != Vector2.zero && shadowColor.a > 0f;

        if (shape == Shape.Star)
        {
            if (shadow) AddStar(vh, r, shadowOffset, sc);
            AddStar(vh, r, Vector2.zero, color);
        }
        else
        {
            if (shadow) AddRays(vh, r, shadowOffset, sc);
            AddRays(vh, r, Vector2.zero, color);
        }
    }

    // Pseudoaleatório estável por índice (sem estado global, sem alocação).
    private float Noise(int i)
    {
        uint h = (uint)(seed * 73856093) ^ (uint)(i * 19349663);
        h ^= h >> 13;
        h *= 0x5bd1e995;
        h ^= h >> 15;
        return (h & 0xFFFF) / 65535f;
    }

    private void AddStar(VertexHelper vh, Rect r, Vector2 offset, Color32 c)
    {
        Vector2 center = r.center + offset;
        Vector2 radius = r.size * 0.5f;
        int corners = points * 2;
        float step = Mathf.PI * 2f / corners;

        int start = vh.currentVertCount;
        vh.AddVert(center, c, Vector2.zero);
        for (int i = 0; i < corners; i++)
        {
            bool tip = (i & 1) == 0;
            float k = tip ? 1f - jitter * Noise(i) : inner * (1f - jitter * 0.35f * Noise(i + 101));
            float a = Mathf.PI * 0.5f + i * step + (Noise(i + 211) - 0.5f) * step * jitter;
            vh.AddVert(center + new Vector2(Mathf.Cos(a) * radius.x, Mathf.Sin(a) * radius.y) * k, c, Vector2.zero);
        }

        for (int i = 0; i < corners; i++)
        {
            vh.AddTriangle(start, start + 1 + i, start + 1 + (i + 1) % corners);
        }
    }

    private void AddRays(VertexHelper vh, Rect r, Vector2 offset, Color32 c)
    {
        Vector2 center = r.center + offset;
        float outer = r.size.magnitude * 0.5f + 8f; // além dos cantos: os raios chegam às bordas do retângulo
        float step = Mathf.PI * 2f / points;
        float half = step * inner * 0.5f;

        for (int i = 0; i < points; i++)
        {
            float a = i * step + (Noise(i) - 0.5f) * step * jitter;
            float w = half * (1f - jitter * 0.5f * Noise(i + 37));
            var d0 = new Vector2(Mathf.Cos(a - w), Mathf.Sin(a - w));
            var d1 = new Vector2(Mathf.Cos(a + w), Mathf.Sin(a + w));

            int start = vh.currentVertCount;
            vh.AddVert(center + d0 * (outer * hole), c, Vector2.zero);
            vh.AddVert(center + d0 * outer, c, Vector2.zero);
            vh.AddVert(center + d1 * outer, c, Vector2.zero);
            vh.AddVert(center + d1 * (outer * hole), c, Vector2.zero);
            vh.AddTriangle(start, start + 1, start + 2);
            vh.AddTriangle(start, start + 2, start + 3);
        }
    }
}
