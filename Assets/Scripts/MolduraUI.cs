using UnityEngine;
using UnityEngine.UI;

// Padrão para qualquer texto/ícone dentro de uma moldura de madeira:
// o conteúdo vai numa "área interna" que respeita a borda REAL do sprite
// (a madeira) mais uma margem, então nunca encosta na borda, em qualquer
// tamanho de tela ou idioma.
public static class MolduraUI
{
    // Margem extra entre a madeira e o conteúdo
    public const float MargemPadrao = 18f;

    // Espessura da borda desenhada (em unidades do Canvas), lado a lado: esquerda, baixo, direita, cima
    public static Vector4 Borda(Image moldura)
    {
        if (moldura == null || moldura.sprite == null) return Vector4.zero;
        Vector4 b = moldura.sprite.border; // em pixels do sprite
        if (b.sqrMagnitude <= 0f || moldura.type != Image.Type.Sliced)
        {
            // Sem 9-fatias: estima a borda pela proporção do sprite (madeira ~15% de cada lado)
            RectTransform r = moldura.rectTransform;
            float bx = r.rect.width * 0.15f, by = r.rect.height * 0.15f;
            return new Vector4(bx, by, bx, by);
        }
        Canvas c = moldura.canvas;
        float refPpu = c != null ? c.referencePixelsPerUnit : 100f;
        float escala = refPpu / moldura.sprite.pixelsPerUnit / Mathf.Max(0.01f, moldura.pixelsPerUnitMultiplier);
        return b * escala;
    }

    // Cria (ou devolve) a área interna esticada dentro da moldura
    public static RectTransform AreaInterna(Image moldura, float margem = MargemPadrao)
    {
        Transform existente = moldura.transform.Find("AreaInterna");
        RectTransform rt;
        if (existente != null) rt = (RectTransform)existente;
        else
        {
            GameObject go = new GameObject("AreaInterna", typeof(RectTransform));
            go.transform.SetParent(moldura.transform, false);
            rt = (RectTransform)go.transform;
        }
        Vector4 b = Borda(moldura);
        rt.anchorMin = Vector2.zero;
        rt.anchorMax = Vector2.one;
        rt.pivot = new Vector2(0.5f, 0.5f);
        rt.offsetMin = new Vector2(b.x + margem, b.y + margem);
        rt.offsetMax = new Vector2(-(b.z + margem), -(b.w + margem));
        return rt;
    }

    // Empilha o conteúdo da área interna, centralizado nos dois sentidos
    public static VerticalLayoutGroup Empilhar(RectTransform area, float espaco = 4f)
    {
        VerticalLayoutGroup v = area.GetComponent<VerticalLayoutGroup>();
        if (v == null) v = area.gameObject.AddComponent<VerticalLayoutGroup>();
        v.childAlignment = TextAnchor.MiddleCenter;
        v.spacing = espaco;
        v.childControlWidth = true;
        v.childControlHeight = true;
        v.childForceExpandWidth = true;
        v.childForceExpandHeight = true; // cada linha ganha a mesma faixa de altura
        v.padding = new RectOffset(0, 0, 0, 0);
        return v;
    }
}
