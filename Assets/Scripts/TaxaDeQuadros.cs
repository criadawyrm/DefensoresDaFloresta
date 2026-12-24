using UnityEngine;
using UnityEngine.SceneManagement;

// Quadros por segundo do jogo.
// - Batalha: 60 ou 30, conforme a escolha do jogador nas Configurações ("Fluidez").
// - Menus: sempre 30 (nada se mexe rápido e economiza bateria).
// Aplicado sozinho a cada troca de cena; não precisa estar em nenhum objeto.
public static class TaxaDeQuadros
{
    private const string CenaDoMenu = "MenuScene";

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    private static void Iniciar()
    {
        SceneManager.sceneLoaded -= AoCarregarCena;
        SceneManager.sceneLoaded += AoCarregarCena;
        Aplicar();
    }

    private static void AoCarregarCena(Scene cena, LoadSceneMode modo)
    {
        Aplicar();
    }

    public static bool Fluidez60
    {
        get { return SaveManager.Instance == null || SaveManager.Instance.dados.fluidez60; }
    }

    public static void Aplicar()
    {
        bool naBatalha = SceneManager.GetActiveScene().name != CenaDoMenu;
        QualitySettings.vSyncCount = 0; // senão o targetFrameRate é ignorado (no editor e no PC)
        Application.targetFrameRate = naBatalha && Fluidez60 ? 60 : 30;
    }
}
