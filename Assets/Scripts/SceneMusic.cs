using UnityEngine;

public class SceneMusic : MonoBehaviour
{
    [Tooltip("Coloque aqui a música que deve tocar nesta tela")]
    [SerializeField] private AudioClip _sceneBGM;

    private void Start()
    {
        // Assim que a cena carrega, avisa o AudioManager imortal para trocar a música
        if (AudioManager.Instance != null && _sceneBGM != null)
        {
            AudioManager.Instance.PlayMusic(_sceneBGM);
        }
    }
}