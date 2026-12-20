"""
Monta spritesheets limpas e alinhadas para o Unity a partir das artes originais.

Problemas das artes originais que este script resolve:
  - Os quadros não ficam numa grade regular (o arqueiro tem 1774 px de largura
    para 5 quadros), então o "Grid By Cell Size" do Unity corta errado.
  - Cada quadro tem o personagem numa posição diferente, o que faz a animação
    "tremer". Aqui todos os quadros são alinhados pelos pés.
  - Há uma névoa quase transparente em volta dos personagens, que aparece
    como mancha escura no jogo. Ela é removida.

Uso (na raiz do projeto):
    python Tools/sprites/montar_spritesheets.py

Requer: pip install pillow numpy scipy
"""
import os
import numpy as np
from PIL import Image
from scipy import ndimage

RAIZ = os.path.abspath(os.path.join(os.path.dirname(__file__), "..", ".."))
PASTA = os.path.join(RAIZ, "Assets", "Sprites", "Battle")

ALPHA_MINIMO = 40      # pixels mais transparentes que isso viram 100% transparentes
AREA_MINIMA = 3000     # ignora sujeirinhas soltas menores que isso (px)
MARGEM = 8             # espaço livre em volta de cada quadro dentro da célula (px)


def limpar_alpha(img):
    a = np.array(img.convert("RGBA"))
    a[a[..., 3] < ALPHA_MINIMO] = 0
    return a


def encontrar_quadros(a):
    """Acha cada personagem (componente conectado) e devolve as caixas (y0, y1, x0, x1)."""
    mascara = ndimage.binary_closing(a[..., 3] > 0, iterations=3)
    rotulos, _ = ndimage.label(mascara)
    caixas = []
    for i, fatia in enumerate(ndimage.find_objects(rotulos)):
        if (rotulos[fatia] == i + 1).sum() < AREA_MINIMA:
            continue
        caixas.append((fatia[0].start, fatia[0].stop, fatia[1].start, fatia[1].stop, i + 1))
    return caixas, rotulos


def ordenar_em_linhas(caixas, linhas):
    """Ordena as caixas de cima para baixo e, em cada linha, da esquerda para a direita."""
    caixas = sorted(caixas, key=lambda c: c[0])
    por_linha = len(caixas) // linhas
    ordenadas = []
    for l in range(linhas):
        linha = caixas[l * por_linha:(l + 1) * por_linha]
        ordenadas += sorted(linha, key=lambda c: c[2])
    return ordenadas, por_linha


def recortar(a, rotulos, caixa):
    y0, y1, x0, x1, rotulo = caixa
    recorte = a[y0:y1, x0:x1].copy()
    # Apaga pedaços de personagens vizinhos que caiam dentro da caixa
    recorte[rotulos[y0:y1, x0:x1] != rotulo] = 0
    return recorte


def ancora_dos_pes(recorte):
    """Centro horizontal das pernas (30% de baixo) e a linha mais baixa (pés)."""
    alpha = recorte[..., 3] > 0
    linhas = np.where(alpha.any(axis=1))[0]
    base = linhas.max()
    inicio_pernas = base - int((base - linhas.min()) * 0.3)
    _, xs = np.nonzero(alpha[inicio_pernas:base + 1])
    return int(round(xs.mean())), base


def montar(origem, destino, linhas, colunas_saida):
    a = limpar_alpha(Image.open(os.path.join(PASTA, origem)))
    caixas, rotulos = encontrar_quadros(a)
    caixas, por_linha = ordenar_em_linhas(caixas, linhas)
    recortes = [recortar(a, rotulos, c) for c in caixas]
    ancoras = [ancora_dos_pes(r) for r in recortes]

    # Tamanho da célula: cabe qualquer quadro com os pés no mesmo ponto
    esq = max(ax for (ax, _), r in zip(ancoras, recortes))
    dir_ = max(r.shape[1] - ax for (ax, _), r in zip(ancoras, recortes))
    alto = max(base + 1 for (_, base) in ancoras)
    meia = max(esq, dir_) + MARGEM
    cel_w = int(np.ceil(meia * 2 / 4) * 4)
    cel_h = int(np.ceil((alto + MARGEM * 2) / 4) * 4)

    total = len(recortes)
    linhas_saida = int(np.ceil(total / colunas_saida))
    folha = np.zeros((cel_h * linhas_saida, cel_w * colunas_saida, 4), dtype=np.uint8)
    for i, (r, (ax, base)) in enumerate(zip(recortes, ancoras)):
        cx = (i % colunas_saida) * cel_w + cel_w // 2 - ax
        cy = (i // colunas_saida) * cel_h + cel_h - MARGEM - 1 - base
        regiao = folha[cy:cy + r.shape[0], cx:cx + r.shape[1]]
        mascara = r[..., 3] > 0
        regiao[mascara] = r[mascara]

    Image.fromarray(folha).save(os.path.join(PASTA, destino), optimize=True)
    print(f"{destino}: {total} quadros ({por_linha} por linha na arte original), "
          f"célula {cel_w}x{cel_h}, folha {folha.shape[1]}x{folha.shape[0]}")
    return cel_w, cel_h, colunas_saida, linhas_saida, total


if __name__ == "__main__":
    # Arqueiro: 10 quadros (2 linhas de 5). Quadros 1-9 puxam o arco, 10 solta.
    montar("AnimacaoArqueiro.png", "Arqueiro_Sheet.png", linhas=2, colunas_saida=5)
    # Lenhadores: 4 tipos, um por linha, 6 quadros de caminhada cada.
    montar("AnimacaoLenhadores.png", "Lenhadores_Sheet.png", linhas=4, colunas_saida=6)
