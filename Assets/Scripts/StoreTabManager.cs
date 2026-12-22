using UnityEngine;
using UnityEngine.UI;

public class StoreTabManager : MonoBehaviour
{
    [Header("Botões das Abas")]
    [SerializeField] private Button[] _tabButtons;

    [Header("Painéis de Conteúdo")]
    [SerializeField] private GameObject[] _tabPanels;

    [Header("Cores de Destaque")]
    [SerializeField] private Color _activeColor = new Color(1f, 1f, 1f, 1f); // Branco/Cor original
    [SerializeField] private Color _inactiveColor = new Color(0.1f, 0.1f, 0.1f, 1f); // Escurecido
    [SerializeField] private float _activeScale = 1.08f;

    [Header("Título (muda com a aba)")]
    [SerializeField] private LocalizedText _titulo;
    [SerializeField] private string[] _titulosAbas = { "store_title", "store_title_arrows", "store_title_heroes" };

    private Vector3[] _baseScales;

    private void Start()
    {
        // Garante que a loja sempre abra na primeira aba (Base)
        OpenTab(0);
    }

    public void OpenTab(int tabIndex)
    {
        if (_baseScales == null)
        {
            _baseScales = new Vector3[_tabButtons.Length];
            for (int b = 0; b < _tabButtons.Length; b++)
                _baseScales[b] = _tabButtons[b] != null ? _tabButtons[b].transform.localScale : Vector3.one;
        }

        if (_titulo != null && tabIndex >= 0 && tabIndex < _titulosAbas.Length)
            _titulo.SetKey(_titulosAbas[tabIndex]);

        for (int i = 0; i < _tabPanels.Length; i++)
        {
            // 1. Liga apenas o painel correspondente ao índice
            bool isActive = (i == tabIndex);
            if (_tabPanels[i] != null)
            {
                _tabPanels[i].SetActive(isActive);
            }

            // 2. Muda a cor do botão para mostrar qual está selecionado
            if (_tabButtons[i] != null)
            {
                Image btnImage = _tabButtons[i].GetComponent<Image>();
                if (btnImage != null)
                {
                    btnImage.color = isActive ? _activeColor : _inactiveColor;
                }
                _tabButtons[i].transform.localScale = _baseScales[i] * (isActive ? _activeScale : 1f);

                // Opcional: Se quiser desabilitar o clique da aba que já está aberta
                //_tabButtons[i].interactable = !isActive;
            }
        }
    }
}