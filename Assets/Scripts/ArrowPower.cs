using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using TMPro;

public class ArrowPower : MonoBehaviour
{

    [Header("Botões de Poder")]
    [SerializeField] private GameObject[] _powerButtons;

    [Header("Infos")]
    [SerializeField] private Image _imagemInfo;
    [SerializeField] private TextMeshProUGUI _textInfo;
    [SerializeField] private GameObject _storeButton;
    [SerializeField] private GameObject _selectButton;
    [SerializeField] private TextMeshProUGUI _textSelect;

    [Header("Imagens")]
    [SerializeField] private Sprite _imagemFlechaFogo;
    [SerializeField] private Sprite _imagemFlechaRaio;
    [SerializeField] private Sprite _imagemFlechaVeneno;
    [SerializeField] private Sprite _imagemFlechaGelo;

    [Header("Upgrades")]
    [SerializeField] private GameObject _upgrades;
    [SerializeField] private Image _imagemUpgrade;

    public void SelectPower(int buttonIndex)
    {
        for (int i = 0; i < _powerButtons.Length; i++)
        {
            switch (buttonIndex)
            {
                case 0:
                    _textInfo.text = LocalizationManager.Get("info_flecha_fogo");
                    _imagemInfo.sprite = _imagemFlechaFogo;
                    _storeButton.SetActive(false);
                    _selectButton.SetActive(true);
                    _textSelect.text = LocalizationManager.Get("txt_ativado");
                    _upgrades.SetActive(true);
                    _imagemUpgrade.sprite = _imagemFlechaFogo;
                    break;
                case 1:
                    _textInfo.text = LocalizationManager.Get("info_flecha_raio");
                    _imagemInfo.sprite = _imagemFlechaRaio;
                    _storeButton.SetActive(false);
                    _selectButton.SetActive(true);
                    _textSelect.text = LocalizationManager.Get("txt_ativar");
                    _upgrades.SetActive(true);
                    _imagemUpgrade.sprite = _imagemFlechaRaio;
                    break;
                case 2:
                    _textInfo.text = LocalizationManager.Get("info_flecha_veneno");
                    _imagemInfo.sprite = _imagemFlechaVeneno;
                    _storeButton.SetActive(true);
                    _selectButton.SetActive(false);
                    _upgrades.SetActive(false);
                    _imagemUpgrade.sprite = _imagemFlechaVeneno;
                    break;
                case 3:
                    _textInfo.text = LocalizationManager.Get("info_flecha_gelo");
                    _imagemInfo.sprite = _imagemFlechaGelo;
                    _storeButton.SetActive(true);
                    _selectButton.SetActive(false);
                    _upgrades.SetActive(false);
                    _imagemUpgrade.sprite = _imagemFlechaGelo;
                    break;
            }
        }
    }
}
