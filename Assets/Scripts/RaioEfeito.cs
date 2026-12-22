using System.Collections;
using System.Collections.Generic;
using UnityEngine;

// Flecha de Raio: dano em todos os lenhadores da trilha que estão na tela,
// com um raio em zigue-zague desenhado por código (não precisa de arte).
// O objeto é criado sozinho na primeira vez que um raio cai.
public class RaioEfeito : MonoBehaviour
{
    private static RaioEfeito _instance;

    private const float Largura = 0.14f;
    private const float LarguraBrilho = 0.4f;
    private const float PassoZigueZague = 0.35f; // distância entre as "quebras" do raio
    private const float Desvio = 0.22f;          // quanto o raio desvia para os lados
    private const int Tremidas = 3;              // quantas vezes o desenho muda
    private const float TempoTremida = 0.07f;
    private const float TempoFade = 0.15f;

    private static readonly Color CorNucleo = Color.white;
    private static readonly Color CorRaio = new Color(0.75f, 0.5f, 1f, 1f);

    private readonly List<Enemy> _alvos = new List<Enemy>();
    private readonly List<Vector3> _pontos = new List<Vector3>();
    private LevelManager _levelManager;
    private LineRenderer _nucleo;
    private LineRenderer _brilho;
    private Coroutine _animacao;

    public static void Disparar(Enemy atingido, Vector3 pontoDoAcerto, int dano)
    {
        if (atingido == null) return;
        if (_instance == null)
            _instance = new GameObject("RaioEfeito").AddComponent<RaioEfeito>();
        _instance.Executar(atingido, pontoDoAcerto, dano);
    }

    private void Executar(Enemy atingido, Vector3 pontoDoAcerto, int dano)
    {
        if (_levelManager == null) _levelManager = FindFirstObjectByType<LevelManager>();

        // 1. Quem leva o raio: todos da trilha na tela (sempre inclui o atingido)
        if (_levelManager != null)
            _levelManager.GetVisibleEnemiesInLane(atingido.transform.position.x, _alvos);
        else
            _alvos.Clear();
        if (!_alvos.Contains(atingido)) _alvos.Insert(0, atingido);

        // 2. Caminho do raio: do acerto, subindo por cada lenhador (antes do dano,
        //    porque quem morre sai do lugar)
        List<Vector3> paradas = new List<Vector3> { pontoDoAcerto };
        foreach (Enemy e in _alvos) paradas.Add(e.transform.position);
        paradas.Sort((a, b) => a.y.CompareTo(b.y));

        PrepararLinhas(atingido.SpriteVisual);
        if (_animacao != null) StopCoroutine(_animacao);
        _animacao = StartCoroutine(Animar(paradas));

        if (AudioManager.Instance != null)
            AudioManager.Instance.PlaySFX(AudioManager.Instance.lightningClip);

        // 3. Dano em todos (cópia da lista: quem morre sai da lista do LevelManager)
        Enemy[] alvos = _alvos.ToArray();
        foreach (Enemy e in alvos)
        {
            if (e != null && e.gameObject.activeInHierarchy)
                e.TakeLightningDamage(dano);
        }
    }

    private void PrepararLinhas(SpriteRenderer referencia)
    {
        if (_nucleo == null)
        {
            _brilho = CriarLinha("Brilho");
            _nucleo = CriarLinha("Nucleo");
        }

        // Usa o mesmo material e camada dos lenhadores (funciona no URP 2D e no build)
        if (referencia != null)
        {
            foreach (LineRenderer lr in new[] { _brilho, _nucleo })
            {
                if (lr.sharedMaterial == null) lr.sharedMaterial = referencia.sharedMaterial;
                lr.sortingLayerID = referencia.sortingLayerID;
            }
            _brilho.sortingOrder = referencia.sortingOrder + 5;
            _nucleo.sortingOrder = referencia.sortingOrder + 6;
        }
    }

    private LineRenderer CriarLinha(string nome)
    {
        GameObject go = new GameObject(nome);
        go.transform.SetParent(transform, false);
        LineRenderer lr = go.AddComponent<LineRenderer>();
        lr.useWorldSpace = true;
        lr.numCapVertices = 2;
        lr.numCornerVertices = 2;
        lr.positionCount = 0;
        return lr;
    }

    private IEnumerator Animar(List<Vector3> paradas)
    {
        for (int i = 0; i < Tremidas; i++)
        {
            Desenhar(paradas, 1f);
            yield return new WaitForSeconds(TempoTremida);
        }

        float t = 0f;
        while (t < TempoFade)
        {
            t += Time.deltaTime;
            Desenhar(null, 1f - t / TempoFade); // só muda a transparência
            yield return null;
        }

        _nucleo.positionCount = 0;
        _brilho.positionCount = 0;
        _animacao = null;
    }

    // paradas == null: mantém o desenho e só troca a transparência
    private void Desenhar(List<Vector3> paradas, float alfa)
    {
        if (paradas != null)
        {
            _pontos.Clear();
            for (int i = 0; i < paradas.Count; i++)
            {
                _pontos.Add(paradas[i]);
                if (i == paradas.Count - 1) break;

                Vector3 a = paradas[i], b = paradas[i + 1];
                int quebras = Mathf.Max(1, Mathf.FloorToInt(Vector3.Distance(a, b) / PassoZigueZague));
                for (int q = 1; q < quebras; q++)
                {
                    Vector3 p = Vector3.Lerp(a, b, q / (float)quebras);
                    p.x += Random.Range(-Desvio, Desvio);
                    _pontos.Add(p);
                }
            }
            // Um raio com um ponto só (lenhador sozinho): um risquinho para cima
            if (_pontos.Count == 1) _pontos.Add(_pontos[0] + Vector3.up * 0.6f);

            AplicarPontos(_nucleo);
            AplicarPontos(_brilho);
        }

        _nucleo.startWidth = _nucleo.endWidth = Largura;
        _brilho.startWidth = _brilho.endWidth = LarguraBrilho;
        _nucleo.startColor = Cor(CorNucleo, alfa);
        _nucleo.endColor = Cor(CorRaio, alfa);
        _brilho.startColor = _brilho.endColor = Cor(CorRaio, 0.45f * alfa);
    }

    private void AplicarPontos(LineRenderer lr)
    {
        lr.positionCount = _pontos.Count;
        for (int i = 0; i < _pontos.Count; i++)
        {
            Vector3 p = _pontos[i];
            p.z = 0f;
            lr.SetPosition(i, p);
        }
    }

    private static Color Cor(Color c, float a) => new Color(c.r, c.g, c.b, c.a * a);

    private void OnDestroy()
    {
        if (_instance == this) _instance = null;
    }
}
