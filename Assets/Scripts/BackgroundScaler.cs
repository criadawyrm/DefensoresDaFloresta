using UnityEngine;

[RequireComponent(typeof(SpriteRenderer))]
public class BackgroundScaler : MonoBehaviour
{
    private void Start()
    {
        SpriteRenderer spriteRenderer = GetComponent<SpriteRenderer>();
        if (spriteRenderer.sprite == null) return;

        // 1. Trava o background EXATAMENTE no centro da câmera (mantendo o Z original para ficar no fundo)
        Vector3 camPos = Camera.main.transform.position;
        transform.position = new Vector3(camPos.x, camPos.y, transform.position.z);

        // 2. Calcula a Altura e Largura EXATAS da câmera atual
        float cameraHeight = Camera.main.orthographicSize * 2f;
        float cameraWidth = cameraHeight * Camera.main.aspect;

        // 3. Pega o tamanho original do desenho do seu fundo
        Vector2 spriteSize = spriteRenderer.sprite.bounds.size;

        // 4. Força a escala nos eixos X e Y separadamente para preencher os buracos negros
        float scaleX = cameraWidth / spriteSize.x;
        float scaleY = cameraHeight / spriteSize.y;

        // Aplica a nova escala
        transform.localScale = new Vector3(scaleX, scaleY, 1f);
    }
}