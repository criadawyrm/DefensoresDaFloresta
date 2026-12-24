using UnityEngine;

// Roda antes dos outros scripts, para o save já estar carregado quando
// textos, loja e batalha forem ler os dados.
[DefaultExecutionOrder(-1000)]
public class SaveManager : MonoBehaviour
{
    // O Singleton: Permite acessar o save de QUALQUER script usando SaveManager.Instance
    public static SaveManager Instance;

    public DadosDoJogador dados;
    private string chaveSave = "SaveGeral";

    private void Awake()
    {
        // Garante que só exista um SaveManager no jogo inteiro
        if (Instance == null)
        {
            Instance = this;
            // DontDestroyOnLoad só funciona em objetos na raiz da cena. Se o
            // SaveManager estiver dentro de outro objeto, ele é tirado de lá.
            transform.SetParent(null);
            DontDestroyOnLoad(gameObject); // Não destrói ao mudar de cena
            CarregarJogo(); // Carrega os dados assim que o jogo abre
            LocalizationManager.ApplySavedLanguage(dados.GameLanguage);
        }
        else
        {
            Destroy(gameObject);
        }
    }

    public void SalvarJogo()
    {
        string json = JsonUtility.ToJson(dados);
        PlayerPrefs.SetString(chaveSave, json);
        PlayerPrefs.Save();
#if UNITY_EDITOR
        // Só no editor: no celular, escrever o save inteiro no log a cada
        // gravação custava processamento à toa.
        Debug.Log("Jogo Salvo: " + json); // Ajuda muito a debugar!
#endif
    }

    public void CarregarJogo()
    {
        string jsonSalvo = PlayerPrefs.GetString(chaveSave, "");

        if (jsonSalvo != "")
        {
            dados = JsonUtility.FromJson<DadosDoJogador>(jsonSalvo);
            FlechasDePoder.GarantirDados(dados); // saves antigos não tinham o Gelo nem os níveis
            Herois.GarantirDados(dados);          // saves antigos não tinham os heróis
        }
        else
        {
            // É a primeira vez do jogador. Cria os dados do zero.
            dados = CriarDadosNovos();
        }
    }

    // Apaga o progresso (diamantes, upgrades, ondas, tutorial), mas mantém
    // as configurações do jogador: volume e idioma.
    public void ResetarProgresso()
    {
        DadosDoJogador novos = CriarDadosNovos();
        novos.volumeMusic = dados.volumeMusic;
        novos.volumeSFX = dados.volumeSFX;
        novos.GameLanguage = dados.GameLanguage;
        novos.vibracaoLigada = dados.vibracaoLigada;
        novos.modoTeste = dados.modoTeste;

        dados = novos;
        SalvarJogo();
    }

    private DadosDoJogador CriarDadosNovos()
    {
        DadosDoJogador novos = new DadosDoJogador();
        novos.flechasCompradas[(int)TipoFlecha.Normal] = true; // Já começa com a normal
        return novos;
    }
}