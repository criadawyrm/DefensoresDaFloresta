using UnityEngine;

// Objetos de prévia: aparecem na cena (modo de edição) para ajustar tamanho e
// posição, mas são apagados assim que o jogo começa (Play ou build).
// Use em um objeto pai: todos os filhos somem junto.
public class EditorPreviewOnly : MonoBehaviour
{
    private void Awake()
    {
        Destroy(gameObject);
    }
}
