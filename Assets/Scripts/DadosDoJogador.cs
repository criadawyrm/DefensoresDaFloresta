using JetBrains.Annotations;
using System.Collections.Generic;
using UnityEngine;

// O Enum das flechas (pode ficar no mesmo arquivo para organizar)
public enum TipoFlecha
{
    Normal = 0, Fogo = 1, Veneno = 2, Raio = 3
}

// Essa tag é obrigatória para o Unity conseguir transformar a classe em JSON
[System.Serializable]
public class DadosDoJogador
{
    public int moedas = 0;
    public int nivelDano = 1;
    public int nivelVelocidade = 1;
    public bool[] flechasCompradas = new bool[4];
    public TipoFlecha flechaEquipada = TipoFlecha.Normal;

    // NOVO: Adicionamos os volumes aqui! 
    // Começando com 1f (100%) para ser o padrão da primeira vez que jogar.
    public float volumeMusic = 1f;
    public float volumeSFX = 1f;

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

    public int TutorialCompleted = 0;

    public int OpenUpgradesOnLoad = 0;

    public string GameLanguage = "pt-BR";
}