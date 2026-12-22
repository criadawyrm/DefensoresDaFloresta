using UnityEngine;
using TMPro;

// Força a Unity a garantir que o objeto tenha um TextMeshPro
[RequireComponent(typeof(TextMeshProUGUI))]
public class LocalizedText : MonoBehaviour
{
    [Tooltip("A chave de tradução (ex: 'btn_play', 'title_store')")]
    [SerializeField] private string _localizationKey;

    private TextMeshProUGUI _textComponent;

    private void Awake()
    {
        _textComponent = GetComponent<TextMeshProUGUI>();
    }

    private void OnEnable()
    {
        // Atualiza o texto assim que o objeto liga
        UpdateText();

        // Inscreve no alarme de mudança de idioma
        LocalizationManager.OnLanguageChanged += UpdateText;
    }

    private void OnDisable()
    {
        // Se desinscreve do alarme quando desliga (para evitar vazamento de memória)
        LocalizationManager.OnLanguageChanged -= UpdateText;
    }

    // Troca a chave em tempo de execução (ex.: título da loja muda com a aba)
    public void SetKey(string key)
    {
        _localizationKey = key;
        if (_textComponent == null) _textComponent = GetComponent<TextMeshProUGUI>();
        UpdateText();
    }

    private void UpdateText()
    {
        _textComponent.text = LocalizationManager.Get(_localizationKey);
    }
}