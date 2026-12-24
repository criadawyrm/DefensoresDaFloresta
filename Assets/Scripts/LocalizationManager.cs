using System;
using System.Collections.Generic;
using UnityEngine;

public enum Language { PT_BR, EN_US }

public static class LocalizationManager
{
    // Idioma atual do jogo
    public static Language CurrentLanguage = Language.PT_BR;
    public static event Action OnLanguageChanged;

    // Construtor estático: roda na primeira vez que alguém usa o LocalizationManager.
    // Pode acontecer ANTES do SaveManager carregar (um texto que liga no início da
    // cena). Nesse caso começa em português, e o SaveManager aplica o idioma salvo
    // assim que carrega (ApplySavedLanguage).
    static LocalizationManager()
    {
        if (SaveManager.Instance != null && SaveManager.Instance.dados != null)
            CurrentLanguage = FromCode(SaveManager.Instance.dados.GameLanguage);
    }

    private static Language FromCode(string langCode)
    {
        return langCode == "en-US" ? Language.EN_US : Language.PT_BR;
    }

    // Chamado pelo SaveManager depois de carregar: aplica o idioma salvo sem
    // gravar de novo e atualiza os textos que já estão na tela.
    public static void ApplySavedLanguage(string langCode)
    {
        Language lang = FromCode(langCode);
        if (lang == CurrentLanguage) return;

        CurrentLanguage = lang;
        OnLanguageChanged?.Invoke();
    }

    public static void SetLanguage(string langCode)
    {
        // NOVO: Atualiza o Enum que o método Get() usa para ler a lista
        if (langCode == "en-US")
            CurrentLanguage = Language.EN_US;
        else
            CurrentLanguage = Language.PT_BR;

        // Salva a escolha do jogador
        if (SaveManager.Instance != null)
        {
            SaveManager.Instance.dados.GameLanguage = langCode;
            SaveManager.Instance.SalvarJogo();
        }

        // Toca o alarme para todos os textos da tela se atualizarem!
        OnLanguageChanged?.Invoke();
    }

    // Dicionário: Chave -> Array de traduções [Português, Inglês]
    private static Dictionary<string, string[]> _dictionary = new Dictionary<string, string[]>
    {
        { "wave_prefix", new string[] { "Onda ", "Wave " } },
        { "game_over",   new string[] { "Árvore destruída!", "Tree destroyed!" } },
        { "battle_go_menu_btn",   new string[] { "Voltar ao Menu", "Return to Menu" } },
        { "battle_go_upgrade_btn",   new string[] { "Ir para Melhorias", "Go to Upgrades" } },
        { "battle_restart_btn",   new string[] { "Reiniciar", "Restart" } },
        { "go_wave",        new string[] { "Onda alcançada: ", "Wave reached: " } },
        { "go_record",      new string[] { "Recorde: onda ", "Best: wave " } },
        { "go_new_record",  new string[] { "Novo recorde!", "New record!" } },
        { "go_diamonds",    new string[] { "Diamantes ganhos: +", "Diamonds earned: +" } },
        { "go_btn_menu",    new string[] { "Menu", "Menu" } },
        { "go_btn_shop",    new string[] { "Loja", "Shop" } },
        { "go_btn_retry",   new string[] { "Jogar de novo", "Play again" } },
        { "get_ready_wave",   new string[] { "Prepare-se: ", "Get ready: " } },
        { "enemies_left",   new string[] { "Lenhadores: ", "Lumberjacks: " } },
        { "next_wave_in",   new string[] { "Próxima onda: ", "Next wave: " } },
        { "menu_play",   new string[] { "Jogar", "Play" } },
        { "menu_store",  new string[] { "Melhorias", "Upgrades" } },
        { "menu_back",   new string[] { "Voltar", "Back" } },
        { "menu_config",   new string[] { "Configurações", "Settings" } },

        { "up_archer_hp",     new string[] { "Vida do Arqueiro", "Archer Health" } },
        { "up_archer_dmg",    new string[] { "Dano do Arqueiro", "Archer Damage" } },
        { "up_arrow_speed",   new string[] { "Veloc. da Flecha", "Arrow Speed" } },
        { "up_tree_hp",     new string[] { "Vida da Árvore", "Tree Health" } },
        { "down_axe_speed",     new string[] { "Veloc. do Machado", "Axe Speed" } },
        { "down_lumberjack_speed",     new string[] { "Veloc. do Lenhador", "Lumberjack Speed" } },

        { "level_prefix",     new string[] { "Atual: ", "Current: " } },
        { "price_prefix",     new string[] { "Preço: ", "Cost: " } },
        { "settings_title",   new string[] { "Configurações", "Settings" } },
        { "store_title",      new string[] { "UPGRADES", "UPGRADES" } },
        { "btn_reset",        new string[] { "RESETAR\nTESTE", "TEST\nRESET" } },
        { "max_level",        new string[] { "MÁX", "MAX" } },
        { "debug_enemy_damage",    new string[] { "Dano do lenhador: ", "Lumberjack damage: " } },
        { "debug_enemy_speed",     new string[] { "Veloc. do lenhador: ", "Lumberjack speed: " } },
        { "debug_enemy_fire_rate", new string[] { "Cadência do lenhador: ", "Lumberjack fire rate: " } },
        { "slider_music",     new string[] { "Volume da Música", "Music Volume" } },
        { "slider_sfx",       new string[] { "Volume dos Efeitos", "Effects Volume" } },
        { "settings_give_up_btn",   new string[] { "Desistir", "Give Up" } },
        { "settings_restart_btn",   new string[] { "Reiniciar", "Restart" } },

        { "tutorial_speaker_archer", new string[] { "Arqueiro", "Archer" } },
        { "tutorial_speaker_paje",   new string[] { "Pajé", "Pajé" } },
        { "tutorial_conversation0",   new string[] { "Pajé! Os lenhadores voltaram para derrubar nossa árvore sagrada!", "Pajé! The lumberjacks are back to cut down our sacred tree!" } },
        { "tutorial_conversation1",   new string[] { "Não se preocupem. Sempre enfrentamos essa ameaça, e não será hoje que eles vão passar.", "Don't worry. We have always faced this threat, and today they will not get through." } },
        { "tutorial_conversation2",   new string[] { "Precisamos proteger os arqueiros para que eles consigam derrubar os lenhadores.", "We must protect the archers so they can take down the lumberjacks." } },
        { "tutorial_conversation3",   new string[] { "E, com nosso escudo mágico, podemos devolver os machados arremessados pelos lenhadores.", "And with our magic shield, we can send the lumberjacks' axes right back at them." } },
        { "tutorial_conversation4",   new string[] { "Toque no lado ESQUERDO da tela para me mover para a esquerda!", "Tap the LEFT side of the screen to move me left!" } },
        { "tutorial_conversation5",   new string[] { "Excelente! Agora toque no lado DIREITO para me levar de volta ao centro!", "Excellent! Now tap the RIGHT side to bring me back to the center!" } },
        { "tutorial_conversation6",   new string[] { "Muito bem! Toque no lado DIREITO de novo para me mover para a direita!", "Well done! Tap the RIGHT side again to move me right!" } },
        { "tutorial_conversation7",   new string[] { "Estamos prontos! Com a força do nosso Pajé, vamos defender nossa árvore sagrada!", "We are ready! With the strength of our Pajé, we will defend our sacred tree!" } },

        { "info_flecha_fogo",   new string[] { "Flecha de Fogo: as flechas causam muito mais dano.", "Fire Arrow: arrows deal much more damage." } },
        { "info_flecha_raio",   new string[] { "Flecha de Raio: um raio atinge todos os lenhadores da trilha.", "Lightning Arrow: a bolt hits every lumberjack in the lane." } },
        { "info_flecha_veneno",   new string[] { "Flecha de Veneno: o lenhador perde vida por alguns segundos.", "Poison Arrow: the lumberjack loses health for a few seconds." } },
        { "info_flecha_gelo",   new string[] { "Flecha de Gelo: o lenhador fica mais lento por alguns segundos.", "Ice Arrow: the lumberjack slows down for a few seconds." } },
        { "settings_vibration_on",  new string[] { "Vibração: LIGADA", "Vibration: ON" } },
        { "settings_vibration_off", new string[] { "Vibração: DESLIGADA", "Vibration: OFF" } },
        { "settings_fps_60",        new string[] { "Fluidez: 60 FPS", "Smoothness: 60 FPS" } },
        { "settings_fps_30",        new string[] { "Fluidez: 30 FPS (economia)", "Smoothness: 30 FPS (battery saver)" } },
        { "btn_test_mode_on",   new string[] { "MODO TESTE\nLIGADO", "TEST MODE\nON" } },
        { "btn_test_mode_off",  new string[] { "MODO TESTE\nDESLIGADO", "TEST MODE\nOFF" } },
        { "daily_title",        new string[] { "RECOMPENSA DIÁRIA", "DAILY REWARD" } },
        { "daily_subtitle",     new string[] { "Volte todo dia para ganhar mais diamantes!", "Come back every day to earn more diamonds!" } },
        { "daily_day",          new string[] { "Dia {0}", "Day {0}" } },
        { "daily_claim",        new string[] { "PEGAR", "CLAIM" } },
        { "daily_claimed",      new string[] { "COLETADO", "CLAIMED" } },
        { "daily_close",        new string[] { "FECHAR", "CLOSE" } },
        { "shield_blocked",     new string[] { "BLOQUEADO", "BLOCKED" } },
        { "shield_broken",      new string[] { "ESCUDO QUEBRADO!", "SHIELD BROKEN!" } },
        { "combo_label",        new string[] { "COMBO", "COMBO" } },
        { "combo_bonus",        new string[] { "+{0}% diamantes", "+{0}% diamonds" } },
        { "menu_wave",          new string[] { "Onda {0}", "Wave {0}" } },
        { "menu_best_combo",    new string[] { "Melhor combo: x{0}", "Best combo: x{0}" } },
        { "store_title_arrows", new string[] { "FLECHAS DE PODER", "POWER ARROWS" } },
        { "store_title_heroes", new string[] { "HERÓIS", "HEROES" } },
        { "txt_equipar",        new string[] { "EQUIPAR", "EQUIP" } },
        { "txt_equipada",       new string[] { "EQUIPADA", "EQUIPPED" } },
        { "arrow_up_damage",    new string[] { "Poder", "Power" } },
        { "arrow_up_duration",  new string[] { "Duração", "Duration" } },
        { "arrow_up_cooldown",  new string[] { "Recarga", "Cooldown" } },
        { "txt_equipado",       new string[] { "EQUIPADO", "EQUIPPED" } },
        { "hero_up_heal",       new string[] { "Cura", "Healing" } },
        { "hero_curupira_call", new string[] { "Curupira!", "Curupira!" } },
        { "hero_coming_soon",   new string[] { "EM BREVE", "COMING SOON" } },
        { "info_heroi_boitata",  new string[] { "Boitatá: a serpente de fogo cruza a tela e queima todos os lenhadores e machados.", "Boitatá: the fire serpent sweeps across the screen, burning every lumberjack and axe." } },
        { "info_heroi_iara",     new string[] { "Iara: o canto das águas cura a árvore e os arqueiros. No nível máximo, revive um arqueiro.", "Iara: her water song heals the tree and the archers. At max level, she revives a fallen archer." } },
        { "info_heroi_curupira", new string[] { "Curupira: o guardião aparece na trilha do Pajé e atira lanças de fogo.", "Curupira: the guardian appears in the Pajé's lane and throws fire spears." } },
        { "info_heroi_saci",     new string[] { "Saci: em breve!", "Saci: coming soon!" } },
        { "info_heroi_caipora",  new string[] { "Caipora: em breve!", "Caipora: coming soon!" } },
        { "info_heroi_anhanga",  new string[] { "Anhangá: em breve!", "Anhangá: coming soon!" } },
        { "txt_ativado",   new string[] { "ATIVADO", "ACTIVE" } },
        { "txt_ativar",   new string[] { "ATIVAR", "ACTIVATE" } }

    };

    public static string Get(string key)
    {
        if (_dictionary.TryGetValue(key, out string[] translations))
        {
            return translations[(int)CurrentLanguage];
        }
        return key; // Retorna a própria chave caso esqueça de traduzir algo
    }
}