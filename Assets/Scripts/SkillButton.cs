using DG.Tweening;
using UnityEngine;
using UnityEngine.UI;

// Botão da Flecha de Poder na batalha.
// Pronto → (toque) → Ativo durante a Duração → Recarga → Pronto
public class SkillButton : MonoBehaviour
{
    private enum Estado { Pronto, Ativo, Recarga }

    [Header("Configurações UI")]
    [SerializeField] private Button _button;
    [Tooltip("Imagem do botão que mostra o ícone da flecha equipada.")]
    [SerializeField] private Image _icone;
    [Tooltip("Uma imagem preta com transparência (Alpha) que fica por cima do botão. O 'Image Type' dela deve ser 'Filled'.")]
    [SerializeField] private Image _cooldownOverlay;

    [Header("Ícones (na ordem: Fogo, Veneno, Raio, Gelo)")]
    [SerializeField] private Sprite _iconeFogo;
    [SerializeField] private Sprite _iconeVeneno;
    [SerializeField] private Sprite _iconeRaio;
    [SerializeField] private Sprite _iconeGelo;

    [Header("Ícones dos heróis (o botão do herói copia este botão)")]
    [SerializeField] private Sprite _iconeBoitata;
    [SerializeField] private Sprite _iconeIara;
    [SerializeField] private Sprite _iconeCurupira;

    [Header("Arte dos heróis na batalha")]
    [SerializeField] private Sprite[] _boitataCabeca;
    [SerializeField] private Sprite[] _boitataCorpo;
    [SerializeField] private Sprite[] _curupira;      // 0-1 parado, 2-4 arremesso, 5 braço esticado
    [SerializeField] private Sprite _curupiraLanca;
    [SerializeField] private Sprite[] _iara;          // surge, canta, canta forte, mergulha
    [SerializeField] private Sprite _iaraOnda;

    // Usados pelo HeroiBatalha para montar o botão do herói igual a este
    public Button Botao => _button;
    public Image Icone => _icone;
    public Image Overlay => _cooldownOverlay;
    public Sprite[] BoitataCabeca => _boitataCabeca;
    public Sprite[] BoitataCorpo => _boitataCorpo;
    public Sprite[] CurupiraQuadros => _curupira;
    public Sprite CurupiraLanca => _curupiraLanca;
    public Sprite[] IaraQuadros => _iara;
    public Sprite IaraOnda => _iaraOnda;
    public Sprite IconeHeroi(TipoHeroi h)
    {
        switch (h)
        {
            case TipoHeroi.Boitata: return _iconeBoitata;
            case TipoHeroi.Iara: return _iconeIara;
            case TipoHeroi.Curupira: return _iconeCurupira;
            default: return null;
        }
    }

    [Header("Teste")]
    [Tooltip("Enquanto a loja das flechas não está pronta: escolha aqui a flecha para testar. Normal = usa a flecha equipada no save (sem flecha, o botão some).")]
    [SerializeField] private TipoFlecha _flechaDeTeste = TipoFlecha.Normal;

    private TipoFlecha _tipo;
    private Estado _estado = Estado.Pronto;
    private float _tempo;
    private float _tempoTotal;
    private LevelManager _levelManager;
    private Tween _pulso;
    private Vector3 _escalaBase;

    private void Start()
    {
        // Normal = usa a flecha equipada na loja (só se ela foi comprada)
        if (_flechaDeTeste != TipoFlecha.Normal)
            _tipo = _flechaDeTeste;
        else
        {
            TipoFlecha equipada = FlechasDePoder.Equipada();
            _tipo = FlechasDePoder.Comprada(equipada) ? equipada : TipoFlecha.Normal;
        }

        if (_tipo == TipoFlecha.Normal)
        {
            gameObject.SetActive(false); // nenhuma flecha de poder comprada/equipada
            return;
        }

        _levelManager = FindFirstObjectByType<LevelManager>();
        _escalaBase = transform.localScale;

        // A barra de recarga e o pulso mudam a cada quadro. Com um Canvas só
        // para o botão, o celular redesenha só ele, e não a interface inteira
        // da batalha a cada quadro. O GraphicRaycaster mantém o toque funcionando.
        if (GetComponent<Canvas>() == null)
        {
            gameObject.AddComponent<Canvas>();
            gameObject.AddComponent<GraphicRaycaster>();
        }

        Sprite icone = IconeDe(_tipo);
        if (_icone != null && icone != null) _icone.sprite = icone;

        FicarPronto();
    }

    private void Update()
    {
        if (_estado == Estado.Pronto) return;

        _tempo -= Time.deltaTime; // pausa junto com o jogo (timeScale 0)

        if (_estado == Estado.Ativo)
        {
            if (_tempo <= 0f) ComecarRecarga();
        }
        else // Recarga
        {
            if (_tempo <= 0f) { FicarPronto(); return; }

            // Só mexe na imagem quando a mudança aparece na tela (1/200 do círculo)
            float fill = Mathf.Clamp01(_tempo / _tempoTotal);
            if (Mathf.Abs(_cooldownOverlay.fillAmount - fill) >= 0.005f)
                _cooldownOverlay.fillAmount = fill;
        }
    }

    // Chamado no OnClick() do botão
    public void OnSkillClicked()
    {
        if (_estado != Estado.Pronto) return;

        _estado = Estado.Ativo;
        _tempoTotal = _tempo = FlechasDePoder.Duracao(_tipo);
        _button.interactable = false;
        _cooldownOverlay.fillAmount = 0f;

        if (_levelManager != null) _levelManager.SetArcherPower(_tipo);

        // Pulsa enquanto a flecha está ativa
        _pulso?.Kill();
        transform.localScale = _escalaBase;
        _pulso = transform.DOScale(_escalaBase * 1.12f, 0.35f).SetLoops(-1, LoopType.Yoyo).SetEase(Ease.InOutSine).SetLink(gameObject);
    }

    private void ComecarRecarga()
    {
        if (_levelManager != null) _levelManager.SetArcherPower(TipoFlecha.Normal);

        _pulso?.Kill();
        transform.localScale = _escalaBase;

        _estado = Estado.Recarga;
        _tempoTotal = _tempo = FlechasDePoder.Recarga(_tipo);
        _cooldownOverlay.fillAmount = 1f;
    }

    private void FicarPronto()
    {
        _estado = Estado.Pronto;
        _button.interactable = true;
        _cooldownOverlay.fillAmount = 0f;

        // "Ploc" avisando que está pronto de novo
        transform.DOComplete();
        transform.DOPunchScale(Vector3.one * 0.15f, 0.3f, 6, 1f).SetLink(gameObject);
    }

    private Sprite IconeDe(TipoFlecha tipo)
    {
        switch (tipo)
        {
            case TipoFlecha.Fogo: return _iconeFogo;
            case TipoFlecha.Veneno: return _iconeVeneno;
            case TipoFlecha.Raio: return _iconeRaio;
            case TipoFlecha.Gelo: return _iconeGelo;
            default: return null;
        }
    }

    private void OnDestroy()
    {
        _pulso?.Kill();
    }
}
