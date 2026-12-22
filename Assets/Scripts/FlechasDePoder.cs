using UnityEngine;

// Regras e números das Flechas de Poder, num lugar só.
// Os níveis comprados na loja ficam no save (DadosDoJogador); aqui só as fórmulas.
//
// Como funciona na batalha:
// - O jogador leva UMA flecha equipada.
// - Ao tocar no botão, os 3 arqueiros atiram a flecha de poder durante a Duração.
// - Depois começa a Recarga; quando termina, o botão libera de novo.
public enum AtributoFlecha { Dano = 0, Duracao = 1, Recarga = 2 }

public static class FlechasDePoder
{
    public const int Total = 5; // posições nos arrays do save (0 = Normal)

    // ---------- Loja ----------
    public const int NivelMaximo = 10;
    private const int CustoUpgradeBase = 40;
    private const float CustoUpgradeMultiplicador = 1.5f;

    // Diamantes para liberar cada flecha
    public static int CustoCompra(TipoFlecha tipo)
    {
        switch (tipo)
        {
            case TipoFlecha.Fogo: return 100;
            case TipoFlecha.Gelo: return 150;
            case TipoFlecha.Veneno: return 200;
            case TipoFlecha.Raio: return 300;
            default: return 0;
        }
    }

    public static int NivelAtributo(TipoFlecha tipo, AtributoFlecha atributo)
    {
        DadosDoJogador d = Dados();
        switch (atributo)
        {
            case AtributoFlecha.Dano: return Nivel(d?.flechaNivelDano, tipo);
            case AtributoFlecha.Duracao: return Nivel(d?.flechaNivelDuracao, tipo);
            default: return Nivel(d?.flechaNivelRecarga, tipo);
        }
    }

    public static bool NoMaximo(TipoFlecha tipo, AtributoFlecha atributo) => NivelAtributo(tipo, atributo) >= NivelMaximo;

    // Preço para subir do nível atual para o próximo
    public static int CustoUpgrade(TipoFlecha tipo, AtributoFlecha atributo)
    {
        int nivel = NivelAtributo(tipo, atributo);
        return Mathf.RoundToInt(CustoUpgradeBase * Mathf.Pow(CustoUpgradeMultiplicador, nivel - 1));
    }

    // Compra a flecha. Retorna false se não tiver diamantes ou já tiver comprado.
    public static bool Comprar(TipoFlecha tipo)
    {
        DadosDoJogador d = Dados();
        if (d == null || tipo == TipoFlecha.Normal || Comprada(tipo)) return false;
        int custo = CustoCompra(tipo);
        if (d.moedas < custo) return false;

        GarantirDados(d);
        d.moedas -= custo;
        d.flechasCompradas[(int)tipo] = true;
        if (d.flechaEquipada == TipoFlecha.Normal) d.flechaEquipada = tipo; // primeira flecha já vai equipada
        SaveManager.Instance.SalvarJogo();
        return true;
    }

    public static bool Evoluir(TipoFlecha tipo, AtributoFlecha atributo)
    {
        DadosDoJogador d = Dados();
        if (d == null || !Comprada(tipo) || tipo == TipoFlecha.Normal || NoMaximo(tipo, atributo)) return false;
        int custo = CustoUpgrade(tipo, atributo);
        if (d.moedas < custo) return false;

        GarantirDados(d);
        d.moedas -= custo;
        int i = (int)tipo;
        switch (atributo)
        {
            case AtributoFlecha.Dano: d.flechaNivelDano[i]++; break;
            case AtributoFlecha.Duracao: d.flechaNivelDuracao[i]++; break;
            default: d.flechaNivelRecarga[i]++; break;
        }
        SaveManager.Instance.SalvarJogo();
        return true;
    }

    public static void Equipar(TipoFlecha tipo)
    {
        DadosDoJogador d = Dados();
        if (d == null || !Comprada(tipo)) return;
        d.flechaEquipada = tipo;
        SaveManager.Instance.SalvarJogo();
    }

    // Texto do efeito de Dano de cada flecha, para a loja (ex.: "x2,25", "45%", "2/s", "+1")
    public static string TextoDano(TipoFlecha tipo)
    {
        switch (tipo)
        {
            case TipoFlecha.Fogo: return "x" + MultiplicadorFogo().ToString("0.##");
            case TipoFlecha.Gelo: return Mathf.RoundToInt(GeloLentidao() * 100f) + "%";
            case TipoFlecha.Veneno: return VenenoDanoPorTique() + "/s";
            case TipoFlecha.Raio: return "+" + (NivelDano(TipoFlecha.Raio) - 1);
            default: return "";
        }
    }

    // ---------- Valores base (nível 1) ----------
    private const float DuracaoBase = 5f;
    private const float DuracaoPorNivel = 0.5f;
    private const float RecargaMinima = 8f;
    private const float RecargaPorNivel = 1f;

    // Fogo
    private const float FogoMultiplicadorBase = 2f;
    private const float FogoMultiplicadorPorNivel = 0.25f;

    // Gelo: lentidão no lenhador atingido
    private const float GeloLentidaoBase = 0.40f;      // 40% mais lento
    private const float GeloLentidaoPorNivel = 0.05f;  // +5% por nível de Dano
    private const float GeloLentidaoMaxima = 0.70f;
    private const float GeloTempoBase = 3f;            // segundos lento
    private const float GeloTempoPorNivel = 0.5f;      // +0,5 s por nível de Duração

    // Veneno: dano contínuo no lenhador atingido
    private const float VenenoIntervalo = 1f;          // um "tique" de dano por segundo
    private const float VenenoTempoBase = 4f;          // segundos envenenado
    private const float VenenoTempoPorNivel = 0.5f;    // +0,5 s por nível de Duração

    public static float RecargaBase(TipoFlecha tipo)
    {
        switch (tipo)
        {
            case TipoFlecha.Raio: return 25f;
            default: return 20f;
        }
    }

    // ---------- Fórmulas com os níveis do save ----------

    public static float Duracao(TipoFlecha tipo)
    {
        return DuracaoBase + DuracaoPorNivel * (Nivel(Dados()?.flechaNivelDuracao, tipo) - 1);
    }

    public static float Recarga(TipoFlecha tipo)
    {
        return Mathf.Max(RecargaMinima, RecargaBase(tipo) - RecargaPorNivel * (Nivel(Dados()?.flechaNivelRecarga, tipo) - 1));
    }

    public static int NivelDano(TipoFlecha tipo) => Nivel(Dados()?.flechaNivelDano, tipo);

    public static float MultiplicadorFogo()
    {
        return FogoMultiplicadorBase + FogoMultiplicadorPorNivel * (NivelDano(TipoFlecha.Fogo) - 1);
    }

    // Quanto da velocidade o lenhador perde (0,4 = 40% mais lento)
    public static float GeloLentidao()
    {
        return Mathf.Min(GeloLentidaoMaxima, GeloLentidaoBase + GeloLentidaoPorNivel * (NivelDano(TipoFlecha.Gelo) - 1));
    }

    // Quanto tempo o lenhador fica lento. O upgrade Duração também aumenta este tempo.
    public static float GeloTempoNoInimigo()
    {
        return GeloTempoBase + GeloTempoPorNivel * (Nivel(Dados()?.flechaNivelDuracao, TipoFlecha.Gelo) - 1);
    }

    // Dano de cada tique: 1 no nível 1, +1 por nível de Dano
    public static int VenenoDanoPorTique() => NivelDano(TipoFlecha.Veneno);
    public static float VenenoIntervaloTique() => VenenoIntervalo;

    // Quanto tempo o lenhador fica envenenado. O upgrade Duração também aumenta este tempo.
    public static float VenenoTempoNoInimigo()
    {
        return VenenoTempoBase + VenenoTempoPorNivel * (Nivel(Dados()?.flechaNivelDuracao, TipoFlecha.Veneno) - 1);
    }

    // Dano de um disparo de flecha, já com o efeito da flecha de poder
    public static int DanoDoDisparo(TipoFlecha poder, int danoBase)
    {
        switch (poder)
        {
            case TipoFlecha.Fogo:
                // Garante pelo menos +1, mesmo com dano base baixo
                return Mathf.Max(danoBase + 1, Mathf.RoundToInt(danoBase * MultiplicadorFogo()));
            case TipoFlecha.Raio:
                // Cada lenhador da trilha leva o dano da flecha, +1 por nível de Dano
                return danoBase + (NivelDano(TipoFlecha.Raio) - 1);
            default:
                return danoBase;
        }
    }

    public static TipoFlecha Equipada()
    {
        DadosDoJogador d = Dados();
        if (d == null) return TipoFlecha.Normal;
        return Comprada(d.flechaEquipada) ? d.flechaEquipada : TipoFlecha.Normal;
    }

    public static bool Comprada(TipoFlecha tipo)
    {
        if (tipo == TipoFlecha.Normal) return true;
        DadosDoJogador d = Dados();
        return d != null && d.flechasCompradas != null && (int)tipo < d.flechasCompradas.Length && d.flechasCompradas[(int)tipo];
    }

    // ---------- Save ----------

    // Saves antigos tinham arrays menores (sem o Gelo) ou nenhum nível.
    public static void GarantirDados(DadosDoJogador d)
    {
        if (d == null) return;
        d.flechasCompradas = Redimensionar(d.flechasCompradas, false);
        d.flechaNivelDano = RedimensionarNiveis(d.flechaNivelDano);
        d.flechaNivelDuracao = RedimensionarNiveis(d.flechaNivelDuracao);
        d.flechaNivelRecarga = RedimensionarNiveis(d.flechaNivelRecarga);
        d.flechasCompradas[(int)TipoFlecha.Normal] = true;
    }

    private static DadosDoJogador Dados() => SaveManager.Instance != null ? SaveManager.Instance.dados : null;

    private static int Nivel(int[] niveis, TipoFlecha tipo)
    {
        int i = (int)tipo;
        if (niveis == null || i >= niveis.Length) return 1;
        return Mathf.Max(1, niveis[i]);
    }

    private static bool[] Redimensionar(bool[] a, bool padrao)
    {
        bool[] b = new bool[Total];
        for (int i = 0; i < Total; i++) b[i] = a != null && i < a.Length ? a[i] : padrao;
        return b;
    }

    private static int[] RedimensionarNiveis(int[] a)
    {
        int[] b = new int[Total];
        for (int i = 0; i < Total; i++) b[i] = a != null && i < a.Length ? Mathf.Max(1, a[i]) : 1;
        return b;
    }
}
