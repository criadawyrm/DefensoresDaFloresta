using UnityEngine;

// Vibração do celular, respeitando a opção do jogador (Configurações).
// Curta: reflexo do Pajé. Forte: árvore levando dano.
public static class Vibracao
{
    private const long MsCurta = 25;
    private const long MsForte = 90;

    public static bool Ligada =>
        SaveManager.Instance == null || SaveManager.Instance.dados == null || SaveManager.Instance.dados.vibracaoLigada;

    public static void Curta() => Vibrar(MsCurta, false);
    public static void Forte() => Vibrar(MsForte, true);

#if UNITY_ANDROID && !UNITY_EDITOR
    private static AndroidJavaObject _vibrator;
    private static AndroidJavaClass _classeEfeito; // procurada uma vez só (antes a cada vibração)
    private static int _sdk = -1;
    private static bool _falhou;
#endif

    private static void Vibrar(long ms, bool forte)
    {
        if (!Ligada) return;

#if UNITY_ANDROID && !UNITY_EDITOR
        if (_falhou)
        {
            if (forte) Handheld.Vibrate();
            return;
        }
        try
        {
            if (_vibrator == null)
            {
                using (var player = new AndroidJavaClass("com.unity3d.player.UnityPlayer"))
                using (var activity = player.GetStatic<AndroidJavaObject>("currentActivity"))
                    _vibrator = activity.Call<AndroidJavaObject>("getSystemService", "vibrator");
                using (var version = new AndroidJavaClass("android.os.Build$VERSION"))
                    _sdk = version.GetStatic<int>("SDK_INT");
            }
            if (_vibrator == null) return;

            if (_sdk >= 26)
            {
                if (_classeEfeito == null) _classeEfeito = new AndroidJavaClass("android.os.VibrationEffect");
                using (var effect = _classeEfeito.CallStatic<AndroidJavaObject>("createOneShot", ms, -1))
                    _vibrator.Call("vibrate", effect);
            }
            else
            {
                _vibrator.Call("vibrate", ms);
            }
        }
        catch (System.Exception)
        {
            // Aparelho sem suporte à vibração curta: usa a vibração padrão só nos eventos fortes
            _falhou = true;
            if (forte) Handheld.Vibrate();
        }
#elif UNITY_IOS && !UNITY_EDITOR
        // No iPhone a vibração padrão é longa: usa só nos eventos fortes
        if (forte) Handheld.Vibrate();
#endif
    }
}
