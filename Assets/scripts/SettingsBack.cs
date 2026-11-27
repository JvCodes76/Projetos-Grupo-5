using UnityEngine;

public class SettingsBack : MonoBehaviour
{
    [SerializeField] private string mainMenuScene = "MainMenu";

    [Tooltip("Opcional. Saída animada da tela antes de voltar ao menu (o construtor de telas liga a da tela).")]
    [SerializeField] private UiTransition transition;

    private bool leaving;

    public void Back()
    {
        if (leaving) return;

        if (transition == null)
        {
            LoadMenu();
            return;
        }

        leaving = true;
        transition.Hide(LoadMenu);
    }

    private void LoadMenu()
    {
        if (LoadingScreen.Load(mainMenuScene)) return;

        // Não carregou (cena fora do Build Settings, outro carregamento): a tela volta em vez de ficar vazia.
        leaving = false;
        if (transition != null) transition.Show();
    }
}
