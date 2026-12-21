using UnityEngine;

// Ajusta o fundo para cobrir a tela sem distorcer o desenho.
// - A largura da imagem sempre ocupa a largura da tela, para as trilhas do
//   desenho baterem com as trilhas do jogo (-2,5 / 0 / +2,5).
// - A imagem fica presa no topo da tela (a mata escura de onde vêm os
//   lenhadores). Embaixo, a Sumaúma cobre o que sobrar.
// - Só em telas muito compridas, se nem a árvore cobrir o buraco, a imagem
//   cresce (cortando um pouco das laterais).
[RequireComponent(typeof(SpriteRenderer))]
public class BackgroundScaler : MonoBehaviour
{
    [Tooltip("Altura, a partir da base da tela, que a árvore já cobre (unidades). O fundo não precisa chegar até lá.")]
    [SerializeField] private float _alturaCobertaPelaArvore = 7f;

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
        float alturaNecessaria = cameraHeight - _alturaCobertaPelaArvore;
        if (spriteSize.y * scale < alturaNecessaria)
            scale = alturaNecessaria / spriteSize.y;

        transform.localScale = new Vector3(scale, scale, 1f);

        // Prende o topo da imagem no topo da tela (o pivô do sprite é o centro)
        float alturaFinal = spriteSize.y * scale;
        float topoDaTela = cam.transform.position.y + cam.orthographicSize;
        transform.position = new Vector3(
            cam.transform.position.x,
            topoDaTela - alturaFinal / 2f,
            transform.position.z);
    }
}
