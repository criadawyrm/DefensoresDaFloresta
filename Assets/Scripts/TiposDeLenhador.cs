using UnityEngine;

public enum TipoLenhador { Comum = 0, Motosserra = 1, Escudo = 2, Chefe = 3 }

// Regras dos tipos de lenhador (fáceis de ajustar em um lugar só)
public static class TiposDeLenhador
{
    // ---------- Motosserra: rápido, frágil, não arremessa ----------
    public const int MotosserraOndaInicial = 3;
    public const float MotosserraChanceInicial = 0.15f;
    public const float MotosserraChancePorOnda = 0.01f;
    public const float MotosserraChanceMaxima = 0.30f;
    public const float MotosserraVida = 0.6f;
    public const float MotosserraVelocidade = 2.0f;
    public const float MotosserraDiamantes = 1.5f;

    // ---------- Escudo: só o machado refletido quebra o escudo ----------
    public const int EscudoOndaInicial = 6;
    public const float EscudoChanceInicial = 0.10f;
    public const float EscudoChancePorOnda = 0.01f;
    public const float EscudoChanceMaxima = 0.20f;
    public const float EscudoDiamantes = 2f;

    // ---------- Chefe: 1 por onda nas ondas múltiplas de 5 ----------
    public const int ChefeACadaOndas = 5;
    public const float ChefeVida = 8f;
    public const float ChefeVelocidade = 0.6f;
    public const float ChefeDiamantes = 10f;
    public const float ChefeTamanho = 1.5f;

    // MODO TESTE: todos os tipos desde a onda 1 e chefe a cada 2 ondas, para testar rápido
    private static bool ModoTeste => SaveManager.Instance != null && SaveManager.Instance.dados != null && SaveManager.Instance.dados.modoTeste;

    public static bool OndaDeChefe(int onda) => onda > 0 && onda % (ModoTeste ? 2 : ChefeACadaOndas) == 0;

    // Sorteia o tipo de um lenhador comum da onda (o chefe é decidido pelo LevelManager)
    public static TipoLenhador Sortear(int onda)
    {
        float r = Random.value;

        if (ModoTeste)
        {
            if (r < 0.25f) return TipoLenhador.Escudo;
            if (r < 0.50f) return TipoLenhador.Motosserra;
            return TipoLenhador.Comum;
        }

        if (onda >= EscudoOndaInicial)
        {
            float chance = Mathf.Min(EscudoChanceMaxima, EscudoChanceInicial + (onda - EscudoOndaInicial) * EscudoChancePorOnda);
            if (r < chance) return TipoLenhador.Escudo;
            r -= chance;
        }

        if (onda >= MotosserraOndaInicial)
        {
            float chance = Mathf.Min(MotosserraChanceMaxima, MotosserraChanceInicial + (onda - MotosserraOndaInicial) * MotosserraChancePorOnda);
            if (r < chance) return TipoLenhador.Motosserra;
        }

        return TipoLenhador.Comum;
    }
}
