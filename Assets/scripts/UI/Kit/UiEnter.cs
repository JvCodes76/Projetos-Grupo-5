using UnityEngine;

/// <summary>
/// Animação de entrada e saída de um elemento. Toda vez que o objeto é ativado (ou <see cref="PlayEnter"/> é chamado),
/// ele vem de um deslocamento/escala/rotação até a pose montada no Editor, com um leve "passa do ponto e volta".
/// <see cref="PlayExit"/> faz o caminho de volta, acelerando e sumindo, mais curto que a entrada; quem chama é a
/// <see cref="UiTransition"/> da tela, que desliga o objeto quando a saída termina.
/// Usa tempo real (as telas de resultado aparecem com o jogo pausado em timeScale 0). Parado, não faz nada por frame.
/// Com "Movimento da UI" reduzido (<see cref="UiMotion"/>), entrada e saída viram só um fade curto.
///
/// Não usar em objeto posicionado por LayoutGroup: anime um filho dele.
/// </summary>
[AddComponentMenu("UI/Kit/Enter")]
[DisallowMultipleComponent]
public sealed class UiEnter : MonoBehaviour
{
    // A saída percorre só esta fração do caminho da entrada: o elemento some antes de chegar longe.
    private const float ExitTravel = 0.55f;

    [Tooltip("De onde o objeto vem, relativo à pose final (px). A saída vai para o mesmo lado.")]
    [SerializeField] private Vector2 fromOffset = new Vector2(-120f, 0f);

    [Tooltip("Escala inicial (1 = sem efeito de escala).")]
    [SerializeField] private float fromScale = 1f;

    [Tooltip("Rotação inicial somada à pose final (graus).")]
    [SerializeField] private float fromAngle;

    [Min(0.01f)] [SerializeField] private float duration = 0.28f;

    [Tooltip("Espera antes de começar (s). Use valores crescentes para entradas em cascata.")]
    [Min(0f)] [SerializeField] private float delay;

    [Tooltip("Quanto passa do ponto antes de assentar (0 = desaceleração simples).")]
    [Range(0f, 3f)] [SerializeField] private float overshoot = 1.4f;

    [Tooltip("Aparece do transparente (usa CanvasGroup, criado se faltar).")]
    [SerializeField] private bool fade = true;

    private RectTransform rect;
    private CanvasGroup group;
    private Vector2 restPosition;
    private Vector3 restScale;
    private float restAngle;
    private float elapsed;
    private float exitDuration;
    private bool captured;
    private bool playing;
    private bool exiting;

    /// <summary>Configura por código (usado pelo construtor de telas).</summary>
    public void Setup(Vector2 offset, float delaySeconds, float durationSeconds = 0.28f, float scale = 1f, float angle = 0f)
    {
        fromOffset = offset;
        delay = delaySeconds;
        duration = Mathf.Max(0.01f, durationSeconds);
        fromScale = scale;
        fromAngle = angle;
    }

    /// <summary>Toca a entrada desde o começo (a ativação já faz isso; use ao reabrir uma tela que estava saindo).</summary>
    public void PlayEnter()
    {
        Capture();
        exiting = false;
        elapsed = 0f;
        playing = true;
        Apply(0f);
    }

    /// <summary>Toca a saída em <paramref name="seconds"/>: o elemento termina invisível, na pose de saída.</summary>
    public void PlayExit(float seconds)
    {
        Capture();
        exiting = true;
        exitDuration = Mathf.Max(0.01f, seconds);
        elapsed = 0f;
        playing = true;
    }

    private void Capture()
    {
        if (captured) return;
        captured = true;

        rect = (RectTransform)transform;
        restPosition = rect.anchoredPosition;
        restScale = rect.localScale;
        restAngle = rect.localEulerAngles.z;

        if (fade)
        {
            group = GetComponent<CanvasGroup>();
            if (group == null) group = gameObject.AddComponent<CanvasGroup>();
        }
    }

    private void OnEnable()
    {
        PlayEnter();
    }

    private void OnDisable()
    {
        // Volta à pose final: quem ler a posição com o objeto desligado vê o valor do Editor.
        exiting = false;
        if (captured) Apply(1f);
        playing = false;
    }

    private void Update()
    {
        if (!playing) return;

        elapsed += Time.unscaledDeltaTime;
        if (exiting)
        {
            float k = Mathf.Clamp01(elapsed / (UiMotion.Reduced ? UiMotion.ReducedFadeSeconds : exitDuration));
            ApplyExit(k);
            if (k >= 1f) playing = false;
            return;
        }

        float t = UiMotion.Reduced
            ? Mathf.Clamp01((elapsed - delay * 0.5f) / UiMotion.ReducedFadeSeconds)
            : Mathf.Clamp01((elapsed - delay) / duration);
        Apply(t);
        if (t >= 1f) playing = false;
    }

    private void Apply(float t)
    {
        if (UiMotion.Reduced)
        {
            SetPose(0f);
            if (group != null) group.alpha = t;
            return;
        }

        float eased = EaseOutBack(t, overshoot);
        rect.anchoredPosition = restPosition + fromOffset * (1f - eased);
        rect.localScale = restScale * Mathf.LerpUnclamped(fromScale, 1f, eased);
        rect.localRotation = Quaternion.Euler(0f, 0f, restAngle + fromAngle * (1f - eased));
        if (group != null) group.alpha = Mathf.Clamp01(t * 3f);
    }

    // Saída: acelera (ease-in) para o lado de onde veio, percorrendo só parte do caminho, e some no mesmo tempo.
    private void ApplyExit(float k)
    {
        if (UiMotion.Reduced)
        {
            SetPose(0f);
            if (group != null) group.alpha = 1f - k;
            return;
        }

        SetPose(k * k * ExitTravel);
        if (group != null) group.alpha = 1f - k;
    }

    // 0 = pose do Editor; 1 = pose de onde a entrada parte.
    private void SetPose(float away)
    {
        rect.anchoredPosition = restPosition + fromOffset * away;
        rect.localScale = restScale * Mathf.LerpUnclamped(1f, fromScale, away);
        rect.localRotation = Quaternion.Euler(0f, 0f, restAngle + fromAngle * away);
    }

    private static float EaseOutBack(float t, float s)
    {
        float u = t - 1f;
        return 1f + u * u * ((s + 1f) * u + s);
    }
}
