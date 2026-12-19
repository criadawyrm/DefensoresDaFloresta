using UnityEngine;
using DG.Tweening;

public class CameraShakeManager : MonoBehaviour
{
    public static CameraShakeManager Instance { get; private set; }

    private Vector3 _originalPos;
    private Tween _shakeTween;

    private void Awake()
    {
        Instance = this;
        // Salva a posição original da câmera (geralmente x:0, y:0, z:-10)
        _originalPos = transform.position;
    }

    public void Shake(float duration, float strength)
    {
        // Segurança: Se já estiver tremendo, cancela o tremor antigo e volta para o centro
        // Isso impede que a câmera vá "andando" para fora da tela se tomar muitos danos seguidos!
        _shakeTween?.Kill();
        transform.position = _originalPos;

        // A mágica do DOTween: Duração, Força, Vibração e Aleatoriedade
        _shakeTween = transform.DOShakePosition(duration, strength, vibrato: 10, randomness: 90)
            .OnComplete(() => transform.position = _originalPos);
    }

    // --- Atalhos Prontos ---

    public void TreeDamageShake()
    {
        // Tremor mais forte e demorado (0.3 segundos, força 0.4)
        Shake(0.3f, 0.4f);
    }

    public void ParryShake()
    {
        // Tremor rápido e seco, dá a sensação de "impacto metálico"
        Shake(0.15f, 0.2f);
    }
}