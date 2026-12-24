using System.Collections;
using UnityEngine;
using TMPro;
using DG.Tweening;

// Combo do Pajé: cada machado refletido em sequência soma +1.
// O combo aumenta os diamantes de cada lenhador derrotado e zera quando
// um machado passa pelo Pajé e acerta a árvore ou um arqueiro.
// Também faz a "sensação de impacto" do reflexo: pausa curtíssima e tremida.
public class ComboManager : MonoBehaviour
{
    public static ComboManager Instance { get; private set; }

    // ---------- Regras (fáceis de ajustar) ----------
    public const float BonusPorCombo = 0.10f;   // +10% de diamantes por reflexo seguido
    public const int ComboMaximoBonus = 10;     // bônus máximo: +100%
    private const int ComboMinimoVisivel = 2;   // o contador aparece a partir do 2º reflexo seguido
    private const float TempoNaTela = 2.5f;     // some se ficar esse tempo sem reflexo novo
    private const float DuracaoPausaImpacto = 0.05f;

    private static readonly Color CorBaixa = new Color(1f, 0.92f, 0.55f, 1f);
    private static readonly Color CorAlta = new Color(1f, 0.55f, 0.15f, 1f);

    public int Combo { get; private set; }
    public int MelhorCombo { get; private set; }

    private TMP_Text _texto;
    private RectTransform _rect;
    private float _visivelAte;
    private bool _emPausaImpacto;

    // Criado pela HUD no início da batalha, usando o texto de aviso de onda como modelo
    public static void Criar(TMP_Text modelo)
    {
        if (Instance != null || modelo == null) return;
        ComboManager cm = new GameObject("ComboManager").AddComponent<ComboManager>();
        cm.CriarTexto(modelo);
    }

    private void Awake()
    {
        Instance = this;
    }

    private void OnDestroy()
    {
        if (Instance == this) Instance = null;
    }

    private void CriarTexto(TMP_Text modelo)
    {
        GameObject go = Instantiate(modelo.gameObject, modelo.transform.parent);
        go.name = "UI_Combo";
        // Logo depois do texto de onda: fica por baixo dos painéis (pausa, game over)
        go.transform.SetSiblingIndex(modelo.transform.GetSiblingIndex() + 1);
        foreach (LocalizedText lt in go.GetComponentsInChildren<LocalizedText>(true)) Destroy(lt);

        _texto = go.GetComponent<TMP_Text>();
        _texto.enableAutoSizing = false;
        _texto.fontSize = 54f;
        _texto.alignment = TextAlignmentOptions.Center;
        _texto.raycastTarget = false;

        _rect = go.GetComponent<RectTransform>();
        _rect.anchorMin = _rect.anchorMax = new Vector2(0.5f, 0.5f);
        _rect.pivot = new Vector2(0.5f, 0.5f);
        _rect.sizeDelta = new Vector2(700f, 160f);
        _rect.anchoredPosition = new Vector2(0f, 420f);
        _rect.localScale = Vector3.one;

        go.SetActive(false);
    }

    // ---------- Eventos ----------

    public void RegistrarReflexo()
    {
        Combo++;
        if (Combo > MelhorCombo) MelhorCombo = Combo;
        // Recorde geral: vai para o save junto com o próximo salvamento (fim de onda / game over)
        if (SaveManager.Instance != null && Combo > SaveManager.Instance.dados.MelhorCombo)
            SaveManager.Instance.dados.MelhorCombo = Combo;

        if (CameraShakeManager.Instance != null)
            CameraShakeManager.Instance.ParryShake();
        Vibracao.Curta();
        StartCoroutine(PausaDeImpacto());

        if (Combo >= ComboMinimoVisivel) MostrarCombo();
    }

    public void QuebrarCombo()
    {
        if (Combo == 0) return;
        bool estavaVisivel = _texto != null && _texto.gameObject.activeSelf;
        Combo = 0;

        if (estavaVisivel)
        {
            _rect.DOKill();
            _texto.DOKill();
            _texto.color = new Color(1f, 0.35f, 0.3f, 1f);
            _rect.DOShakeAnchorPos(0.3f, 18f, 25, 90f);
            _texto.DOFade(0f, 0.35f).SetDelay(0.15f).OnComplete(() => _texto.gameObject.SetActive(false));
            _visivelAte = 0f;
        }
    }

    // Multiplicador de diamantes de cada lenhador derrotado
    public static float MultiplicadorDiamantes()
    {
        if (Instance == null) return 1f;
        return 1f + BonusPorCombo * Mathf.Min(Instance.Combo, ComboMaximoBonus);
    }

    // ---------- Tela ----------

    private void MostrarCombo()
    {
        if (_texto == null) return;

        int bonus = Mathf.RoundToInt(BonusPorCombo * Mathf.Min(Combo, ComboMaximoBonus) * 100f);
        _texto.text = $"{LocalizationManager.Get("combo_label")} x{Combo}\n<size=60%>{string.Format(LocalizationManager.Get("combo_bonus"), bonus)}</size>";

        float t = Mathf.Clamp01((Combo - ComboMinimoVisivel) / (float)(ComboMaximoBonus - ComboMinimoVisivel));
        _rect.DOKill();
        _texto.DOKill();
        _texto.color = Color.Lerp(CorBaixa, CorAlta, t);
        _texto.gameObject.SetActive(true);
        _rect.localScale = Vector3.one * 1.35f;
        _rect.DOScale(1f, 0.25f).SetEase(Ease.OutBack);
        _visivelAte = Time.time + TempoNaTela;
    }

    private void Update()
    {
        if (_texto == null || !_texto.gameObject.activeSelf) return;

        // Pausa ou game over (tempo parado de verdade): some na hora
        if (Time.timeScale == 0f)
        {
            _texto.DOKill();
            _visivelAte = 0f;
            _texto.gameObject.SetActive(false);
            return;
        }

        if (_visivelAte <= 0f) return;
        if (Time.time >= _visivelAte)
        {
            _visivelAte = 0f;
            _texto.DOFade(0f, 0.4f).OnComplete(() => _texto.gameObject.SetActive(false));
        }
    }

    // Congela o jogo por um instante no reflexo.
    // Usa um valor "marcado" (quase zero): se o jogador pausar ou der game over nesse
    // instante, o tempo vira 0 de verdade e a pausa de impacto não religa o jogo.
    private const float EscalaImpacto = 0.0001f;

    private IEnumerator PausaDeImpacto()
    {
        if (_emPausaImpacto || Time.timeScale < 1f) yield break;
        _emPausaImpacto = true;
        Time.timeScale = EscalaImpacto;
        yield return new WaitForSecondsRealtime(DuracaoPausaImpacto);
        if (Mathf.Approximately(Time.timeScale, EscalaImpacto)) Time.timeScale = 1f;
        _emPausaImpacto = false;
    }
}
