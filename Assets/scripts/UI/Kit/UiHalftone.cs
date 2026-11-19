using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Retícula (halftone): grade de pontos redondos girada, com o diâmetro variando ao longo de uma rampa (pontos cheios
/// numa ponta, sumindo na outra). É a textura de impressão do kit: fica atrás do conteúdo, nunca atrás de texto pequeno
/// (designGuideline.md §2.5). Um único quad por ponto, com uma textura de círculo gerada em código (sem sprite).
/// </summary>
[AddComponentMenu("UI/Kit/Halftone")]
[RequireComponent(typeof(CanvasRenderer))]
public sealed class UiHalftone : MaskableGraphic
{
    private const int MaxDots = 12000; // 4 vértices por ponto; o limite de uma malha do uGUI é 65 535

    [Tooltip("Distância entre centros de pontos (px).")]
    [Min(4f)] [SerializeField] private float spacing = 22f;

    [Tooltip("Diâmetro do ponto na ponta cheia da rampa (px).")]
    [Min(0f)] [SerializeField] private float maxDot = 18f;

    [Tooltip("Diâmetro do ponto na ponta vazia da rampa (px). Abaixo de 1 px o ponto não é desenhado.")]
    [Min(0f)] [SerializeField] private float minDot;

    [Tooltip("Rotação da grade (graus). Retícula clássica: 45.")]
    [SerializeField] private float angle = 45f;

    [Tooltip("Início da rampa (pontos cheios), em coordenadas 0..1 do retângulo.")]
    [SerializeField] private Vector2 rampFrom = new Vector2(0f, 0f);

    [Tooltip("Fim da rampa (pontos mínimos), em coordenadas 0..1 do retângulo.")]
    [SerializeField] private Vector2 rampTo = new Vector2(1f, 1f);

    [Tooltip("Curva da rampa: 1 = linear, maior = os pontos encolhem mais cedo.")]
    [Range(0.2f, 4f)] [SerializeField] private float rampCurve = 1f;

    private static Texture2D dotTexture;

    public override Texture mainTexture => DotTexture;

    /// <summary>Configura por código (usado pelo construtor de telas).</summary>
    public void Setup(float dotSpacing, float fullDot, float emptyDot, Vector2 from, Vector2 to, float curve = 1f, float gridAngle = 45f)
    {
        spacing = Mathf.Max(4f, dotSpacing);
        maxDot = Mathf.Max(0f, fullDot);
        minDot = Mathf.Max(0f, emptyDot);
        rampFrom = from;
        rampTo = to;
        rampCurve = Mathf.Clamp(curve, 0.2f, 4f);
        angle = gridAngle;
        SetVerticesDirty();
    }

    private static Texture2D DotTexture
    {
        get
        {
            if (dotTexture != null) return dotTexture;

            const int size = 64;
            dotTexture = new Texture2D(size, size, TextureFormat.RGBA32, false)
            {
                name = "UiHalftone Dot",
                hideFlags = HideFlags.HideAndDontSave,
                wrapMode = TextureWrapMode.Clamp,
                filterMode = FilterMode.Bilinear,
            };

            var pixels = new Color32[size * size];
            float radius = size * 0.5f - 1f;
            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float dx = x + 0.5f - size * 0.5f;
                    float dy = y + 0.5f - size * 0.5f;
                    float d = Mathf.Sqrt(dx * dx + dy * dy);
                    byte a = (byte)(Mathf.Clamp01(radius - d + 0.5f) * 255f);
                    pixels[y * size + x] = new Color32(255, 255, 255, a);
                }
            }

            dotTexture.SetPixels32(pixels);
            dotTexture.Apply(false, true);
            return dotTexture;
        }
    }

    protected override void OnPopulateMesh(VertexHelper vh)
    {
        vh.Clear();

        Rect r = GetPixelAdjustedRect();
        if (r.width <= 0f || r.height <= 0f || maxDot < 1f && minDot < 1f) return;

        float rad = angle * Mathf.Deg2Rad;
        var u = new Vector2(Mathf.Cos(rad), Mathf.Sin(rad));
        var v = new Vector2(-u.y, u.x);
        Vector2 c = r.center;

        // Faixa de índices da grade girada que cobre o retângulo (projeção dos cantos nos dois eixos da grade).
        float halfDiag = new Vector2(r.width, r.height).magnitude * 0.5f;
        int range = Mathf.CeilToInt(halfDiag / spacing) + 1;

        Vector2 from = new Vector2(r.xMin + rampFrom.x * r.width, r.yMin + rampFrom.y * r.height);
        Vector2 to = new Vector2(r.xMin + rampTo.x * r.width, r.yMin + rampTo.y * r.height);
        Vector2 ramp = to - from;
        float rampLenSq = Mathf.Max(1f, ramp.sqrMagnitude);

        Color32 col = color;
        int dots = 0;
        for (int i = -range; i <= range && dots < MaxDots; i++)
        {
            for (int j = -range; j <= range && dots < MaxDots; j++)
            {
                Vector2 p = c + u * (i * spacing) + v * (j * spacing);
                if (p.x < r.xMin || p.x > r.xMax || p.y < r.yMin || p.y > r.yMax) continue;

                float t = Mathf.Clamp01(Vector2.Dot(p - from, ramp) / rampLenSq);
                float d = Mathf.Lerp(maxDot, minDot, Mathf.Pow(t, rampCurve));
                if (d < 1f) continue;

                AddDot(vh, p, d * 0.5f, col);
                dots++;
            }
        }
    }

    private static void AddDot(VertexHelper vh, Vector2 p, float half, Color32 c)
    {
        int start = vh.currentVertCount;
        vh.AddVert(new Vector3(p.x - half, p.y - half), c, new Vector2(0f, 0f));
        vh.AddVert(new Vector3(p.x - half, p.y + half), c, new Vector2(0f, 1f));
        vh.AddVert(new Vector3(p.x + half, p.y + half), c, new Vector2(1f, 1f));
        vh.AddVert(new Vector3(p.x + half, p.y - half), c, new Vector2(1f, 0f));
        vh.AddTriangle(start, start + 1, start + 2);
        vh.AddTriangle(start, start + 2, start + 3);
    }
}
