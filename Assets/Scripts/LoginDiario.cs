using System;
using System.Globalization;

// Recompensa de login diário: sequência de 7 dias com prêmio crescente.
// Regras (fáceis de ajustar):
// - 1 prêmio por dia (pela data do celular)
// - Perdeu um dia: a sequência volta ao dia 1 (troque PerderDiaVoltaAoInicio para false
//   para voltar só um dia)
// - Depois do dia 7, recomeça no dia 1
// - Se a data do celular voltar para trás, não dá prêmio até chegar de novo na data salva
public static class LoginDiario
{
    public static readonly int[] Premios = { 20, 30, 40, 50, 60, 80, 150 };
    public static readonly bool PerderDiaVoltaAoInicio = true;

    private const string FormatoData = "yyyy-MM-dd";

    public static int TotalDias => Premios.Length;

    private static DateTime Hoje => DateTime.Now.Date;

    private static bool UltimaData(out DateTime data)
    {
        data = default(DateTime);
        DadosDoJogador d = SaveManager.Instance != null ? SaveManager.Instance.dados : null;
        if (d == null || string.IsNullOrEmpty(d.loginUltimaData)) return false;
        return DateTime.TryParseExact(d.loginUltimaData, FormatoData, CultureInfo.InvariantCulture, DateTimeStyles.None, out data);
    }

    public static bool PodeColetar()
    {
        if (SaveManager.Instance == null || SaveManager.Instance.dados == null) return false;
        if (!UltimaData(out DateTime ultima)) return true; // nunca coletou
        return Hoje > ultima;                              // data igual ou voltou para trás: não
    }

    // Dia da sequência (1 a 7) do prêmio de hoje
    public static int DiaDeHoje()
    {
        DadosDoJogador d = SaveManager.Instance.dados;
        int seq = Math.Max(0, d.loginDiaSequencia);
        if (!UltimaData(out DateTime ultima) || seq == 0) return 1;

        double dias = (Hoje - ultima).TotalDays;
        if (dias < 1) return seq;                            // já coletou hoje: mostra o dia atual
        if (dias < 2) return seq % TotalDias + 1;            // dia seguinte: avança
        if (PerderDiaVoltaAoInicio) return 1;                // perdeu um ou mais dias
        return Math.Max(1, seq);                             // alternativa: repete o dia
    }

    // Dias já coletados nesta sequência (para marcar na tela)
    public static int DiasColetadosNaSequencia()
    {
        int hoje = DiaDeHoje();
        return PodeColetar() ? hoje - 1 : hoje;
    }

    public static int PremioDoDia(int dia) => Premios[Math.Max(1, Math.Min(dia, TotalDias)) - 1];

    // Entrega o prêmio de hoje. Retorna os diamantes ganhos (0 se não podia coletar).
    public static int Coletar()
    {
        if (!PodeColetar()) return 0;
        DadosDoJogador d = SaveManager.Instance.dados;
        int dia = DiaDeHoje();
        int premio = PremioDoDia(dia);

        d.moedas += premio;
        d.loginDiaSequencia = dia;
        d.loginUltimaData = Hoje.ToString(FormatoData, CultureInfo.InvariantCulture);
        SaveManager.Instance.SalvarJogo();
        return premio;
    }
}
