using System;
using UnityEngine;

/// <summary>
/// Entrada e saída de uma tela ou painel inteiro (o objeto que a view liga e desliga). Mostrar liga o objeto e cada
/// <see cref="UiEnter"/> de dentro toca a entrada; esconder toca a saída de todos, apaga o conjunto (véu incluso),
/// trava a interação e só desliga o objeto no fim. Tempo real, para funcionar com o jogo pausado.
///
/// Quem não tem este componente continua funcionando: use sempre <see cref="SetVisible"/> e <see cref="IsShown"/>,
/// que caem para SetActive/activeSelf. Mostrar no meio de uma saída cancela a saída e toca a entrada de novo.
/// designGuideline.md §3.5: a saída é mais curta que a entrada e respeita "Movimento da UI" reduzido.
/// </summary>
[AddComponentMenu("UI/Kit/Transition")]
[DisallowMultipleComponent]
public sealed class UiTransition : MonoBehaviour
{
    // Fade do conjunto ao abrir: o véu e as texturas (que não têm UiEnter) não aparecem de uma vez.
    private const float FadeInSeconds = 0.12f;

    [Tooltip("Duração da saída (s). Mais curta que a entrada: quem sai não pode segurar o jogador.")]
    [Range(0.05f, 0.4f)] [SerializeField] private float exitDuration = 0.18f;

    private CanvasGroup group;
    private Action onHidden;
    private float elapsed;
    private float duration;
    private float fadeElapsed;
    private bool hiding;
    private bool fadingIn;
    private int generation;

    /// <summary>True enquanto a saída está tocando (o objeto ainda está ligado, mas já não aceita interação).</summary>
    public bool IsHiding => hiding;

    /// <summary>True enquanto o conjunto ainda está aparecendo do transparente (fade de abertura).</summary>
    public bool IsFadingIn => fadingIn;

    public float ExitDuration => UiMotion.Reduced ? UiMotion.ReducedFadeSeconds : exitDuration;

    /// <summary>Configura por código (usado pelo construtor de telas).</summary>
    public void Setup(float exitSeconds)
    {
        exitDuration = Mathf.Clamp(exitSeconds, 0.05f, 0.4f);
    }

    /// <summary>Mostra com o objeto alvo, ou esconde com a saída; sem UiTransition no alvo, só liga/desliga.</summary>
    public static void SetVisible(GameObject target, bool visible)
    {
        if (target == null) return;

        var transition = target.GetComponent<UiTransition>();
        if (transition == null)
        {
            target.SetActive(visible);
        }
        else if (visible)
        {
            transition.Show();
        }
        else
        {
            transition.Hide();
        }
    }

    /// <summary>Ligado e não saindo: o que a view deve considerar "tela aberta".</summary>
    public static bool IsShown(GameObject target)
    {
        if (target == null || !target.activeSelf) return false;
        var transition = target.GetComponent<UiTransition>();
        return transition == null || !transition.hiding;
    }

    /// <summary>Liga o objeto e toca a entrada (de novo, se estava saindo ou já aberto por cima de uma saída).</summary>
    public void Show()
    {
        generation++;
        bool wasHiding = hiding;
        hiding = false;
        onHidden = null;

        if (!gameObject.activeSelf)
        {
            gameObject.SetActive(true); // OnEnable faz o fade e cada UiEnter toca a entrada
            return;
        }

        if (wasHiding)
        {
            BeginFadeIn();
            foreach (UiEnter enter in GetComponentsInChildren<UiEnter>()) enter.PlayEnter();
        }
    }

    /// <summary>
    /// Toca a saída e desliga o objeto no fim. <paramref name="done"/> roda no fim da saída, com o objeto ainda ligado
    /// (se ele chamar <see cref="Show"/>, o objeto fica ligado). Devolve a duração da saída.
    /// </summary>
    public float Hide(Action done = null)
    {
        if (!gameObject.activeInHierarchy)
        {
            hiding = false;
            gameObject.SetActive(false);
            done?.Invoke();
            return 0f;
        }

        if (hiding)
        {
            onHidden += done;
            return Mathf.Max(0f, duration - elapsed);
        }

        generation++;
        hiding = true;
        fadingIn = false;
        elapsed = 0f;
        duration = ExitDuration;
        onHidden = done;

        EnsureGroup();
        group.interactable = false;
        group.blocksRaycasts = false;

        foreach (UiEnter enter in GetComponentsInChildren<UiEnter>()) enter.PlayExit(duration);
        return duration;
    }

    private void OnEnable()
    {
        if (!hiding) BeginFadeIn();
    }

    private void Update()
    {
        if (fadingIn)
        {
            fadeElapsed += Time.unscaledDeltaTime;
            group.alpha = Mathf.Clamp01(fadeElapsed / FadeInSeconds);
            if (fadeElapsed >= FadeInSeconds) fadingIn = false;
        }

        if (!hiding) return;

        elapsed += Time.unscaledDeltaTime;
        float k = Mathf.Clamp01(elapsed / duration);
        group.alpha = 1f - k * k;
        if (k < 1f) return;

        // O callback roda ainda "saindo": se ele chamar Show (ex.: a run não começou e o menu volta), o Show refaz o
        // fade e as entradas, e o objeto fica ligado.
        int current = generation;
        Action callback = onHidden;
        onHidden = null;
        callback?.Invoke();
        if (current != generation) return;

        hiding = false;
        gameObject.SetActive(false);
        ResetGroup();
    }

    private void OnDisable()
    {
        // Desligado por fora (troca de cena, view) no meio de uma transição: termina limpo.
        hiding = false;
        fadingIn = false;
        onHidden = null;
        ResetGroup();
    }

    private void BeginFadeIn()
    {
        ResetGroup();
        group.alpha = 0f;
        fadeElapsed = 0f;
        fadingIn = true;
    }

    private void EnsureGroup()
    {
        if (group != null) return;
        group = GetComponent<CanvasGroup>();
        if (group == null) group = gameObject.AddComponent<CanvasGroup>();
    }

    private void ResetGroup()
    {
        EnsureGroup();
        group.alpha = 1f;
        group.interactable = true;
        group.blocksRaycasts = true;
    }
}
