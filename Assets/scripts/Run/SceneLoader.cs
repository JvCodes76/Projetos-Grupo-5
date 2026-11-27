using System;
using UnityEngine;

/// <summary>
/// Carregamento de cenas da run (tarefa 3.1). Comando direto do RunManager (mesmo domínio, sem bus).
/// Fica no mesmo GameObject raiz do RunManager, que já é DDOL: não é singleton nem chama DontDestroyOnLoad.
/// Um carregamento por vez, sempre no modo Single e assíncrono, atrás da tela de carregamento (<see cref="LoadingScreen"/>).
/// </summary>
public class SceneLoader : MonoBehaviour
{
    /// <summary>Há um carregamento pedido por este loader ainda não concluído.</summary>
    public bool IsLoading { get; private set; }

    /// <summary>
    /// Começa a carregar <paramref name="sceneName"/> (LoadSceneMode.Single). <paramref name="onLoaded"/> é chamado
    /// quando a cena já está ativa e os Awake/OnEnable dos objetos dela já rodaram (os Start ainda não).
    /// Retorna false, sem carregar nada, se o nome for vazio, a cena não estiver no Build Settings ou já houver um
    /// carregamento em andamento.
    /// </summary>
    public bool Load(string sceneName, Action onLoaded)
    {
        if (IsLoading)
        {
            Debug.LogWarning($"[SceneLoader] - Já há um carregamento em andamento; pedido de '{sceneName}' ignorado");
            return false;
        }

        IsLoading = true;
        bool started = LoadingScreen.Load(sceneName, () =>
        {
            IsLoading = false;

            // O loader pode ter sido destruído durante o carregamento (ex.: saída do Play Mode).
            if (this == null) return;

            onLoaded?.Invoke();
        });

        if (!started) IsLoading = false;
        return started;
    }
}
