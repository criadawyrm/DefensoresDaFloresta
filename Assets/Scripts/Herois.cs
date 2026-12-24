using UnityEngine;

// Heróis: o jogador compra com diamantes, leva UM para a batalha e ativa por um
// botão com recarga. Regras e números num lugar só; os níveis ficam no save.
//
// Lançamento: Boitatá, Iara e Curupira. Saci, Caipora e Anhangá aparecem como
// "EM BREVE" (sem compra) e entram em atualizações futuras.
//
// Os números ficam fixos: são as posições nos arrays do save.
public enum TipoHeroi { Nenhum = 0, Boitata = 1, Iara = 2, Curupira = 3, Saci = 4, Caipora = 5, Anhanga = 6 }

public static class Herois
{
    public const int Total = 7;

    // ---------- Loja ----------
    public const int NivelMaximo = 10;
    private const int CustoUpgradeBase = 60;
    private const float CustoUpgradeMultiplicador = 1.5f;

    public static bool Disponivel(TipoHeroi h)
    {
        return h == TipoHeroi.Boitata || h == TipoHeroi.Iara || h == TipoHeroi.Curupira;
    }

    public static int CustoCompra(TipoHeroi h)
    {
        switch (h)
        {
            case TipoHeroi.Iara: return 500;
            case TipoHeroi.Curupira: return 750;
            case TipoHeroi.Boitata: return 1000;
            default: return 0;
        }
    }

    // Quais linhas de upgrade cada herói tem (Poder, Duração, Recarga)
    public static bool TemAtributo(TipoHeroi h, AtributoFlecha a)
    {
        if (a == AtributoFlecha.Duracao) return h == TipoHeroi.Curupira;
        return Disponivel(h);
    }

    public static int NivelAtributo(TipoHeroi h, AtributoFlecha a)
    {
        DadosDoJogador d = Dados();
        switch (a)
        {
            case AtributoFlecha.Dano: return Nivel(d?.heroiNivelPoder, h);
            case AtributoFlecha.Duracao: return Nivel(d?.heroiNivelDuracao, h);
            default: return Nivel(d?.heroiNivelRecarga, h);
        }
    }

    public static bool NoMaximo(TipoHeroi h, AtributoFlecha a) => NivelAtributo(h, a) >= NivelMaximo;

    public static int CustoUpgrade(TipoHeroi h, AtributoFlecha a)
    {
        return Mathf.RoundToInt(CustoUpgradeBase * Mathf.Pow(CustoUpgradeMultiplicador, NivelAtributo(h, a) - 1));
    }

    public static bool Comprado(TipoHeroi h)
    {
        DadosDoJogador d = Dados();
        return d != null && d.heroisComprados != null && (int)h < d.heroisComprados.Length && d.heroisComprados[(int)h];
    }

    public static TipoHeroi Equipado()
    {
        DadosDoJogador d = Dados();
        if (d == null) return TipoHeroi.Nenhum;
        return Comprado(d.heroiEquipado) ? d.heroiEquipado : TipoHeroi.Nenhum;
    }

    public static bool Comprar(TipoHeroi h)
    {
        DadosDoJogador d = Dados();
        if (d == null || !Disponivel(h) || Comprado(h)) return false;
        int custo = CustoCompra(h);
        if (d.moedas < custo) return false;

        GarantirDados(d);
        d.moedas -= custo;
        d.heroisComprados[(int)h] = true;
        if (d.heroiEquipado == TipoHeroi.Nenhum) d.heroiEquipado = h; // o primeiro já vai equipado
        SaveManager.Instance.SalvarJogo();
        return true;
    }

    public static bool Evoluir(TipoHeroi h, AtributoFlecha a)
    {
        DadosDoJogador d = Dados();
        if (d == null || !Comprado(h) || !TemAtributo(h, a) || NoMaximo(h, a)) return false;
        int custo = CustoUpgrade(h, a);
        if (d.moedas < custo) return false;

        GarantirDados(d);
        d.moedas -= custo;
        int i = (int)h;
        switch (a)
        {
            case AtributoFlecha.Dano: d.heroiNivelPoder[i]++; break;
            case AtributoFlecha.Duracao: d.heroiNivelDuracao[i]++; break;
            default: d.heroiNivelRecarga[i]++; break;
        }
        SaveManager.Instance.SalvarJogo();
        return true;
    }

    public static void Equipar(TipoHeroi h)
    {
        DadosDoJogador d = Dados();
        if (d == null || !Comprado(h)) return;
        d.heroiEquipado = h;
        SaveManager.Instance.SalvarJogo();
    }

    // ---------- Números de cada herói (nível 1 + por nível) ----------

    // Boitatá: dano em todos os lenhadores visíveis (o chefe leva metade)
    public static int BoitataDano() => 15 + 5 * (NivelAtributo(TipoHeroi.Boitata, AtributoFlecha.Dano) - 1);

    // Iara: % da vida máxima curada na árvore e nos arqueiros vivos
    public static float IaraCura() => Mathf.Min(0.70f, 0.25f + 0.05f * (NivelAtributo(TipoHeroi.Iara, AtributoFlecha.Dano) - 1));
    // No nível máximo de cura, também revive um arqueiro caído com metade da vida
    public static bool IaraRevive() => NoMaximo(TipoHeroi.Iara, AtributoFlecha.Dano);

    // Curupira: dano de cada lança e quanto tempo fica na trilha
    public static int CurupiraDano() => 2 + (NivelAtributo(TipoHeroi.Curupira, AtributoFlecha.Dano) - 1);
    public static float CurupiraDuracao() => 10f + (NivelAtributo(TipoHeroi.Curupira, AtributoFlecha.Duracao) - 1);

    public static float Recarga(TipoHeroi h)
    {
        float baseS, minimo;
        switch (h)
        {
            case TipoHeroi.Boitata: baseS = 45f; minimo = 25f; break;
            case TipoHeroi.Iara: baseS = 40f; minimo = 20f; break;
            default: baseS = 35f; minimo = 18f; break;
        }
        return Mathf.Max(minimo, baseS - 2f * (NivelAtributo(h, AtributoFlecha.Recarga) - 1));
    }

    // Texto do valor de Poder para a loja
    public static string TextoPoder(TipoHeroi h)
    {
        switch (h)
        {
            case TipoHeroi.Boitata: return BoitataDano().ToString();
            case TipoHeroi.Iara: return Mathf.RoundToInt(IaraCura() * 100f) + "%";
            case TipoHeroi.Curupira: return CurupiraDano().ToString();
            default: return "";
        }
    }

    // ---------- Save ----------

    public static void GarantirDados(DadosDoJogador d)
    {
        if (d == null) return;
        d.heroisComprados = Redimensionar(d.heroisComprados);
        d.heroiNivelPoder = RedimensionarNiveis(d.heroiNivelPoder);
        d.heroiNivelDuracao = RedimensionarNiveis(d.heroiNivelDuracao);
        d.heroiNivelRecarga = RedimensionarNiveis(d.heroiNivelRecarga);
    }

    private static DadosDoJogador Dados() => SaveManager.Instance != null ? SaveManager.Instance.dados : null;

    private static int Nivel(int[] niveis, TipoHeroi h)
    {
        int i = (int)h;
        if (niveis == null || i >= niveis.Length) return 1;
        return Mathf.Max(1, niveis[i]);
    }

    private static bool[] Redimensionar(bool[] a)
    {
        bool[] b = new bool[Total];
        for (int i = 0; i < Total; i++) b[i] = a != null && i < a.Length && a[i];
        return b;
    }

    private static int[] RedimensionarNiveis(int[] a)
    {
        int[] b = new int[Total];
        for (int i = 0; i < Total; i++) b[i] = a != null && i < a.Length ? Mathf.Max(1, a[i]) : 1;
        return b;
    }
}
