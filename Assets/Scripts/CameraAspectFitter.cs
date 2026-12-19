using UnityEngine;

[RequireComponent(typeof(Camera))]
public class CameraAspectFitter : MonoBehaviour
{
    [Header("Base Settings (16:9 Reference)")]
    [SerializeField] private float _baseOrthographicSize = 9f; // O valor que ficava bom no PC
    [SerializeField] private float _baseReferenceWidth = 1080f;
    [SerializeField] private float _baseReferenceHeight = 1920f;

    private void Awake()
    {
        AdjustCameraSize();
    }

    private void AdjustCameraSize()
    {
        Camera cam = GetComponent<Camera>();

        // Calcula as proporções
        float targetAspect = _baseReferenceWidth / _baseReferenceHeight;
        float deviceAspect = (float)Screen.width / Screen.height;

        // Se a tela do aparelho for mais "fina" que a nossa referência (ex: celulares modernos)
        if (deviceAspect < targetAspect)
        {
            // Fator de correção baseado na diferença de largura
            float differenceMultiplier = targetAspect / deviceAspect;

            // Aumenta o Size da câmera (o que ironicamente afasta a visão, revelando as laterais)
            cam.orthographicSize = _baseOrthographicSize * differenceMultiplier;
        }
        else
        {
            // Se for um iPad (mais quadrado), a largura já está garantida, mantemos o base size
            cam.orthographicSize = _baseOrthographicSize;
        }
    }
}