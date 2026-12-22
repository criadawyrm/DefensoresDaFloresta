using UnityEngine;
using UnityEngine.UI;
using TMPro;
using DG.Tweening;

// Tela de fim de partida: mostra a árvore derrubada por um instante, escurece
// a tela e abre um painel de madeira com o resultado (onda alcançada, recorde
// e diamantes ganhos) e os botões Menu / Loja / Jogar de novo.
// O jogo fica pausado (Time.timeScale = 0), então todas as animações usam o
// tempo real (SetUpdate(true)).
public class GameOverScreen : MonoBehaviour
{
    [Header("Partes da tela")]
    [SerializeField] private Image _overlay;          // fundo escuro (o próprio painel)
    [SerializeField] private RectTransform _board;    // painel de madeira
    [SerializeField] private TMP_Text _title;
    [SerializeField] private TMP_Text _waveText;
    [SerializeField] private TMP_Text _recordText;
    [SerializeField] private TMP_Text _diamondsText;
    [SerializeField] private RectTransform[] _buttons;
    [SerializeField] private TMP_Text[] _buttonLabels; // na ordem: Menu, Loja, Jogar de novo

    [Header("Ritmo")]
    [Tooltip("Quanto tempo a árvore derrubada fica à vista antes de a tela escurecer (segundos).")]
    [SerializeField] private float _delayInicial = 0.9f;
    [SerializeField] private float _alphaFundo = 0.78f;

    [Header("Cores")]
    [SerializeField] private Color _corTitulo = new Color(0.96f, 0.78f, 0.32f);
    [SerializeField] private Color _corTexto = new Color(0.96f, 0.94f, 0.87f);
    [SerializeField] private Color _corRecorde = new Color(1f, 0.85f, 0.35f);

    private static readonly string[] _labelKeys = { "go_btn_menu", "go_btn_shop", "go_btn_retry" };

    public void Show(int waveReached, int bestWaveBefore, int diamonds)
    {
        gameObject.SetActive(true);
        bool novoRecorde = waveReached > bestWaveBefore;

        // Textos
        _title.text = LocalizationManager.Get("game_over");
        _title.color = _corTitulo;
        _waveText.color = _corTexto;
        _diamondsText.color = _corTexto;
        _recordText.color = novoRecorde ? _corRecorde : _corTexto;
        _recordText.text = novoRecorde
            ? LocalizationManager.Get("go_new_record")
            : LocalizationManager.Get("go_record") + Mathf.Max(bestWaveBefore, waveReached);
        SetWave(0);
        SetDiamonds(0);

        for (int i = 0; i < _buttonLabels.Length && i < _labelKeys.Length; i++)
            if (_buttonLabels[i] != null)
            {
                _buttonLabels[i].text = LocalizationManager.Get(_labelKeys[i]);
                _buttonLabels[i].color = _corTexto;
            }

        // Estado inicial (invisível)
        Color c = _overlay.color; c.a = 0f; _overlay.color = c;
        _board.localScale = Vector3.zero;
        foreach (TMP_Text t in new[] { _title, _waveText, _recordText, _diamondsText }) t.alpha = 0f;
        foreach (RectTransform b in _buttons) b.localScale = Vector3.zero;

        // Animação
        Sequence seq = DOTween.Sequence().SetUpdate(true).SetLink(gameObject);
        seq.AppendInterval(_delayInicial);
        seq.Append(_overlay.DOFade(_alphaFundo, 0.5f));
        seq.Join(_board.DOScale(1f, 0.5f).SetEase(Ease.OutBack).SetDelay(0.15f));
        seq.Append(FadeIn(_title));
        seq.Join(_title.rectTransform.DOPunchScale(Vector3.one * 0.15f, 0.4f, 6, 0.6f));

        // Onda alcançada conta de 0 até o valor
        seq.Append(FadeIn(_waveText));
        seq.Join(DOTween.To(() => 0, SetWave, waveReached,
            Mathf.Clamp(waveReached * 0.08f, 0.3f, 1f)).SetEase(Ease.OutCubic));

        seq.Append(FadeIn(_recordText));
        if (novoRecorde)
            seq.AppendCallback(() =>
                _recordText.rectTransform.DOScale(1.08f, 0.5f)
                    .SetLoops(-1, LoopType.Yoyo).SetEase(Ease.InOutSine)
                    .SetUpdate(true).SetLink(gameObject));

        // Diamantes contam de 0 até o total da partida
        seq.Append(FadeIn(_diamondsText));
        seq.Join(DOTween.To(() => 0, SetDiamonds, diamonds,
            Mathf.Clamp(diamonds * 0.02f, 0.3f, 1.2f)).SetEase(Ease.OutCubic));

        // Botões entram um depois do outro
        for (int i = 0; i < _buttons.Length; i++)
            seq.Insert(seq.Duration() - 0.1f + i * 0.12f,
                _buttons[i].DOScale(1f, 0.35f).SetEase(Ease.OutBack));
    }

    private Tween FadeIn(TMP_Text t) =>
        DOTween.To(() => t.alpha, a => t.alpha = a, 1f, 0.25f);

    private void SetWave(int value)
    {
        _waveText.text = LocalizationManager.Get("go_wave") + value;
    }

    private void SetDiamonds(int value)
    {
        _diamondsText.text = LocalizationManager.Get("go_diamonds") + value;
    }
}
