using UnityEngine;

// Essa tag mágica faz o script rodar o tempo todo, mesmo sem dar o Play!
[ExecuteAlways]
public class BottomAnchor : MonoBehaviour
{
    [Tooltip("Ajuste fino para cima ou para baixo. 0 fica colado no limite da câmera.")]
    [SerializeField] private float _offsetY = 1.5f;

    // No jogo: posiciona uma vez só. A câmera não muda de tamanho durante a
    // partida, e mover a árvore todo quadro custava caro no celular: ela tem um
    // colisor (a física refazia o colisor a cada quadro) e o Canvas da batalha
    // é filho dela (a interface era recalculada a cada quadro).
    private void Start()
    {
        if (!Application.isPlaying) return;
        Posicionar();
        enabled = false;
    }

    // No editor (fora do Play): acompanha na hora as mudanças de offset e câmera
    private void Update()
    {
        if (Application.isPlaying) return;
        Posicionar();
    }

    private void Posicionar()
    {
        Camera cam = Camera.main;
        if (cam == null) return;

        // 1. Descobre a posição Y exata do rodapé da tela do celular
        float bottomEdge = cam.transform.position.y - cam.orthographicSize;

        // 2. Move a Árvore para esse rodapé + o offset (só se mudou)
        Vector3 pos = transform.position;
        float y = bottomEdge + _offsetY;
        if (!Mathf.Approximately(pos.y, y))
            transform.position = new Vector3(pos.x, y, pos.z);
    }
}
