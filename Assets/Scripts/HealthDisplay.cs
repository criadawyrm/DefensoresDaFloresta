using UnityEngine;
using TMPro; // Biblioteca do TextMeshPro
using DG.Tweening;

public class HealthDisplay : MonoBehaviour
{
    [SerializeField] private TMP_Text _hpText;
    [SerializeField] private Transform _iconTransform; // Para fazer o coração "pulsar"

    public void UpdateHealth(int currentHp)
    {
        _hpText.text = currentHp.ToString();
    }
}