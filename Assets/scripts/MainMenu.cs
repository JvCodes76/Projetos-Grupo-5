using System;
using Roguelike.Events;
using UnityEngine;
using UnityEngine.UI;

public class MainMenu : MonoBehaviour
{
    [Header("Configuração de Cenas")]
    [SerializeField] private string settingsScene = "SettingsMenu";

    [Tooltip("Opcional. Saída animada do menu antes de cada ação (o construtor de telas liga a do próprio menu).")]
    [SerializeField] private UiTransition transition;

    // Ligado quando a run começa: a fase carrega de forma assíncrona e, até lá, o menu continuaria clicável
    // (Settings carregaria por cima com a run ativa fora da fase).
    private bool runStarting;

    // Ligado durante a saída animada: um segundo clique não dispara outra ação.
    private bool leaving;

    private void OnEnable()
    {
        EventBus<RunStarted>.Subscribe(HandleRunStarted);
    }

    private void OnDisable()
    {
        EventBus<RunStarted>.Unsubscribe(HandleRunStarted);
    }

    // --- BOTÃO: NOVA RUN ---
    public void PlayGame()
    {
        if (runStarting || leaving) return;

        Leave(() =>
        {
            // Quem carrega a fase é o RunManager (ouvinte deste evento): o menu só pede uma run nova.
            // Se a run começar, o RunStarted chega durante este Raise e trava o menu.
            Debug.Log("[MainMenu] - Nova run pedida");
            EventBus<NewRunRequested>.Raise(new NewRunRequested());

            // A run não começou (sem RunManager, pedido recusado): o menu volta em vez de deixar a tela vazia.
            if (!runStarting) ComeBack();
        });
    }

    public void OpenSettings()
    {
        if (runStarting || leaving) return;

        Leave(() =>
        {
            if (!LoadingScreen.Load(settingsScene)) ComeBack();
        });
    }

    private void HandleRunStarted(RunStarted evt)
    {
        runStarting = true;

        // Só os botões desta cena: a RunUI (DDOL) também tem Selectables e não pode ser desligada.
        Selectable[] selectables = FindObjectsByType<Selectable>(FindObjectsSortMode.None);
        for (int i = 0; i < selectables.Length; i++)
        {
            if (selectables[i].gameObject.scene == gameObject.scene)
            {
                selectables[i].interactable = false;
            }
        }
    }

    public void QuitGame()
    {
        if (leaving) return;

        Leave(() =>
        {
#if UNITY_EDITOR
            UnityEditor.EditorApplication.isPlaying = false;
#else
            Application.Quit();
#endif
        });
    }

    // Toca a saída do menu e só então executa a ação (troca de cena, pedido de run). Sem transição, executa na hora.
    private void Leave(Action next)
    {
        if (transition == null)
        {
            next();
            return;
        }

        leaving = true;
        transition.Hide(next);
    }

    private void ComeBack()
    {
        leaving = false;
        if (transition != null) transition.Show();
    }
}
