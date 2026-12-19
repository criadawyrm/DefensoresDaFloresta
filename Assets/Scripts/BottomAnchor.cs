using UnityEngine;

// Essa tag mágica faz o script rodar o tempo todo, mesmo sem dar o Play!
[ExecuteAlways]
public class BottomAnchor : MonoBehaviour
{
    [Tooltip("Ajuste fino para cima ou para baixo. 0 fica colado no limite da câmera.")]
    [SerializeField] private float _offsetY = 1.5f;

    // Trocamos o Awake pelo Update para ele ler a sua mudança na mesma hora
    private void Update()
    {
        if (Camera.main == null) return;

        // 1. Descobre a posição Y exata do rodapé da tela do celular
        float bottomEdge = Camera.main.transform.position.y - Camera.main.orthographicSize;

        // 2. Move a Árvore para esse rodapé + o offset
        transform.position = new Vector3(transform.position.x, bottomEdge + _offsetY, transform.position.z);
    }
}