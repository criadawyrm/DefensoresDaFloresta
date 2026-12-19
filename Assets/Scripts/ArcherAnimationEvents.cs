using UnityEngine;

public class ArcherAnimationEvents : MonoBehaviour
{
    private Shooter _shooter;

    private void Awake()
    {
        _shooter = GetComponentInParent<Shooter>();
    }

    // Método que aparecerá na lista do Animation Event
    public void OnReleaseArrow()
    {
        if (_shooter != null)
        {
            _shooter.ReleaseProjectile();
        }
    }
}