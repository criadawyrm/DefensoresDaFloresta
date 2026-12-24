using JetBrains.Annotations;
using System.Collections.Generic;
using UnityEngine;

// O Enum das flechas (pode ficar no mesmo arquivo para organizar)
public enum TipoFlecha
{
    // Os números ficam fixos: são as posições nos arrays do save.
    Normal = 0, Fogo = 1, Veneno = 2, Raio = 3, Gelo = 4
}

// Essa tag é obrigatória para o Unity conseguir transformar a classe em JSON
[System.Serializable]
public class DadosDoJogador
{
    public int moedas = 0;
    public int nivelDano = 1;
    public int nivelVelocidade = 1;
    // Flechas de Poder: arrays indexados pelo TipoFlecha (0 = Normal, sem uso)
    public bool[] flechasCompradas = new bool[5];
    public TipoFlecha flechaEquipada = TipoFlecha.Normal;
    public int[] flechaNivelDano = { 1, 1, 1, 1, 1 };
    public int[] flechaNivelDuracao = { 1, 1, 1, 1, 1 };
    public int[] flechaNivelRecarga = { 1, 1, 1, 1, 1 };

    // Heróis: arrays indexados pelo TipoHeroi (0 = Nenhum, sem uso)
    public bool[] heroisComprados = new bool[7];
    public TipoHeroi heroiEquipado = TipoHeroi.Nenhum;
    public int[] heroiNivelPoder = { 1, 1, 1, 1, 1, 1, 1 };
    public int[] heroiNivelDuracao = { 1, 1, 1, 1, 1, 1, 1 };
    public int[] heroiNivelRecarga = { 1, 1, 1, 1, 1, 1, 1 };

    // NOVO: Adicionamos os volumes aqui! 
    // Começando com 1f (100%) para ser o padrão da primeira vez que jogar.
    public float volumeMusic = 1f;
    public float volumeSFX = 1f;
    public bool vibracaoLigada = true;
    public bool fluidez60 = true;          // batalha a 60 fps (false = 30 fps, economia de bateria)
    public int loginDiaSequencia = 0;      // último dia (1-7) do login diário coletado
    public string loginUltimaData = "";    // data da última coleta (yyyy-MM-dd)
    public bool modoTeste = false; // TESTE: abrir a loja dá 1000 diamantes

    public float EnemyDamage;
    public float EnemySpeed;
    public float EnemyFireRate;

    public int Up_ArcherHp = 1;
    public int Up_ArcherDmg = 1;
    public int Up_ArrowSpeed = 1;
    public int Up_TreeHp = 1;
    public int Down_AxeSpeed = 1;
    public int Down_LumberjackSpeed = 1;


    public int ActualWave;
    public int MaxWave = 1;
    public int MelhorCombo = 0; // recorde de reflexos seguidos (mostrado no menu)

    public int TutorialCompleted = 0;

    public int OpenUpgradesOnLoad = 0;

    public string GameLanguage = "pt-BR";
}