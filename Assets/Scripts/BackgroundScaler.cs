using UnityEngine;

// Ajusta a tela de batalha (fundo + Sumaúma numa pintura só) sem distorcer.
// - A largura da imagem ocupa a largura da tela, para as trilhas do desenho
//   baterem com as do jogo (-2,5 / 0 / +2,5).
// - A base da imagem fica presa na base da tela (a árvore fica sempre embaixo,
//   atrás dos arqueiros). Em telas mais curtas, o excesso sai pelo topo.
// - Em telas mais compridas que a imagem, ela cresce para cobrir tudo
//   (cortando um pouco das laterais).
[RequireComponent(typeof(SpriteRenderer))]
public class BackgroundScaler : MonoBehaviour
{
    private void Start()
    {
        SpriteRenderer spriteRenderer = GetComponent<SpriteRenderer>();
        Camera cam = Camera.main;
        if (spriteRenderer.sprite == null || cam == null) return;

        float cameraHeight = cam.orthographicSize * 2f;
        float cameraWidth = cameraHeight * cam.aspect;

        // Tamanho do desenho com escala 1 (depende do Pixels Per Unit)
        Vector2 spriteSize = spriteRenderer.sprite.bounds.size;

        // Mesma escala nos dois eixos: nunca distorce
        float scale = cameraWidth / spriteSize.x;
        if (spriteSize.y * scale < cameraHeight)
            scale = cameraHeight / spriteSize.y;

        transform.localScale = new Vector3(scale, scale, 1f);

        // Prende a base da imagem na base da tela (o pivô do sprite é o centro)
        float alturaFinal = spriteSize.y * scale;
        float baseDaTela = cam.transform.position.y - cam.orthographicSize;
        transform.position = new Vector3(
            cam.transform.position.x,
            baseDaTela + alturaFinal / 2f,
            transform.position.z);
    }
}
