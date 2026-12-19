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

    private void Start()
    {
        // Garante que a loja sempre abra na primeira aba (Base)
        OpenTab(0);
    }

    public void OpenTab(int tabIndex)
    {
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

                // Opcional: Se quiser desabilitar o clique da aba que já está aberta
                //_tabButtons[i].interactable = !isActive;
            }
        }
    }
}