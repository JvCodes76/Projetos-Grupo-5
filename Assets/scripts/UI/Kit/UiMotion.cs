/// <summary>
/// Ponte entre o kit de UI e a opção de acessibilidade "Movimento da UI" (FeedbackSettings.ReduceUiMotion).
/// Todo componente do kit que anima consulta <see cref="Reduced"/>: ligado, entradas viram só fade curto, a deriva para
/// e a seleção fica só com cor e uma escala pequena (designGuideline.md §3.5). O valor fica em cache e é atualizado
/// quando as opções mudam, então ler a propriedade por frame não toca o PlayerPrefs.
/// </summary>
public static class UiMotion
{
    /// <summary>Duração do fade que substitui as entradas quando o movimento está reduzido (s).</summary>
    public const float ReducedFadeSeconds = 0.15f;

    private static bool loaded;
    private static bool reduced;

    public static bool Reduced
    {
        get
        {
            if (!loaded)
            {
                loaded = true;
                reduced = FeedbackSettings.ReduceUiMotion;
                FeedbackSettings.Changed += Refresh;
            }

            return reduced;
        }
    }

    private static void Refresh()
    {
        reduced = FeedbackSettings.ReduceUiMotion;
    }
}
