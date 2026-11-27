using System;
using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>
/// Troca de cena assíncrona com tela de carregamento. Todo carregamento de cena do jogo passa por
/// <see cref="Load"/>: a tela cobre a cena atual, a cena nova carrega em segundo plano (barra de progresso), é ativada
/// por trás da tela e só então a tela sai.
///
/// A instância é criada sob demanda a partir do prefab <c>Resources/LoadingScreen</c> (montado pelo construtor de
/// telas, Tools/UI) e vive em DontDestroyOnLoad. Sem o prefab o carregamento continua assíncrono, só sem a tela.
/// Tempo real em tudo: a run pausa o jogo (timeScale 0) enquanto a fase seguinte carrega.
/// </summary>
public sealed class LoadingScreen : MonoBehaviour
{
    private const string ResourcePath = "LoadingScreen";

    // A barra anda suave até o progresso real (a Unity informa em saltos).
    private const float BarSharpness = 12f;

    [Tooltip("Opcional. Painel ligado/desligado pela tela (com UiTransition); começa escondido.")]
    [SerializeField] private GameObject panel;

    [Tooltip("Opcional. Barra de progresso (Fill 0..1).")]
    [SerializeField] private UiSlant progressBar;

    private static LoadingScreen instance;

    private bool loading;
    private float shownProgress;

    /// <summary>Há uma troca de cena em andamento (da cobertura até o fim da saída da tela).</summary>
    public static bool IsLoading => instance != null && instance.loading;

    /// <summary>
    /// Carrega <paramref name="sceneName"/> (LoadSceneMode.Single) atrás da tela de carregamento.
    /// <paramref name="onLoaded"/> é chamado quando a cena já está ativa e os Awake/OnEnable dela já rodaram (os Start
    /// ainda não). Retorna false, sem carregar nada, se o nome for vazio, a cena não estiver no Build Settings ou já
    /// houver um carregamento em andamento.
    /// </summary>
    public static bool Load(string sceneName, Action onLoaded = null)
    {
        if (string.IsNullOrEmpty(sceneName))
        {
            Debug.LogError("[LoadingScreen] - Nome de cena vazio; nada foi carregado");
            return false;
        }

        if (!Application.CanStreamedLevelBeLoaded(sceneName))
        {
            Debug.LogError($"[LoadingScreen] - A cena '{sceneName}' não está no Build Settings; nada foi carregado");
            return false;
        }

        LoadingScreen screen = GetOrCreate();
        if (screen.loading)
        {
            Debug.LogWarning($"[LoadingScreen] - Já há um carregamento em andamento; pedido de '{sceneName}' ignorado");
            return false;
        }

        AsyncOperation operation = SceneManager.LoadSceneAsync(sceneName, LoadSceneMode.Single);
        if (operation == null)
        {
            Debug.LogError($"[LoadingScreen] - A Unity recusou o carregamento de '{sceneName}'");
            return false;
        }

        // A cena carrega enquanto a tela cobre; só é ativada (e a antiga destruída) com a tela já opaca.
        operation.allowSceneActivation = false;
        screen.StartCoroutine(screen.Run(sceneName, operation, onLoaded));
        return true;
    }

    private static LoadingScreen GetOrCreate()
    {
        if (instance != null) return instance;

        var prefab = Resources.Load<LoadingScreen>(ResourcePath);
        if (prefab != null)
        {
            instance = Instantiate(prefab);
            instance.name = prefab.name;
        }
        else
        {
            Debug.LogWarning("[LoadingScreen] - Prefab Resources/LoadingScreen não encontrado (Tools/UI/Reconstruir tudo); carregando sem tela");
            instance = new GameObject("LoadingScreen").AddComponent<LoadingScreen>();
        }

        DontDestroyOnLoad(instance.gameObject);
        return instance;
    }

    private void Awake()
    {
        if (panel != null) panel.SetActive(false);
    }

    private void OnDestroy()
    {
        if (instance == this) instance = null;
    }

    private IEnumerator Run(string sceneName, AsyncOperation operation, Action onLoaded)
    {
        loading = true;
        shownProgress = 0f;
        SetBar(0f);

        // 1. Cobre a cena atual.
        UiTransition transition = panel != null ? panel.GetComponent<UiTransition>() : null;
        if (panel != null)
        {
            UiTransition.SetVisible(panel, true);
            while (transition != null && transition.IsFadingIn) yield return null;
        }

        // 2. Carrega em segundo plano. Com allowSceneActivation desligado o progresso para em 0,9.
        while (operation.progress < 0.9f)
        {
            UpdateBar(operation.progress / 0.9f);
            yield return null;
        }

        UpdateBar(1f);

        // 3. Ativa a cena por trás da tela. O completed roda logo depois dos Awake/OnEnable da cena nova.
        bool completed = false;
        operation.completed += _ => completed = true;
        operation.allowSceneActivation = true;
        while (!completed) yield return null;

        Debug.Log($"[LoadingScreen] - Cena '{sceneName}' carregada");
        try
        {
            onLoaded?.Invoke();
        }
        catch (Exception e)
        {
            Debug.LogException(e);
        }

        // 4. Um frame para os Start da cena nova rodarem e ela ser desenhada; a tela sai por cima dela.
        yield return null;
        SetBar(1f);

        if (panel != null && UiTransition.IsShown(panel))
        {
            bool hidden = false;
            if (transition != null)
            {
                transition.Hide(() => hidden = true);
                while (!hidden) yield return null;
            }
            else
            {
                panel.SetActive(false);
            }
        }

        loading = false;
    }

    private void UpdateBar(float target)
    {
        shownProgress = Mathf.MoveTowards(shownProgress, Mathf.Clamp01(target),
            Mathf.Max(0.02f, Mathf.Abs(target - shownProgress)) * BarSharpness * Time.unscaledDeltaTime);
        SetBar(shownProgress);
    }

    private void SetBar(float value)
    {
        if (progressBar != null) progressBar.Fill = value;
    }
}
