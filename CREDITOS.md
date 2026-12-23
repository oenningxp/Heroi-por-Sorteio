# Herói por Sorteio — Créditos

Todo asset de terceiros usado no jogo entra aqui, com autor, licença e onde fica no projeto.
Regra do projeto: só licenças livres (CC0, MIT, OFL ou equivalentes).

## Equipe

- **Direção, história e dublagem:** Everaldo Oenning e amigos.
- **Programação, roteiro e montagem:** Claude (Anthropic), junto com o Everaldo.

## Motor e pacotes

| O quê | Autor | Licença | Onde |
| --- | --- | --- | --- |
| Unity 6.7 LTS (Personal) | Unity Technologies | Unity Terms of Service | — |
| UniVRM 0.131.5 (UniGLTF, VRM-1.0, MToon) | VRM Consortium | MIT | `Packages/manifest.json` |
| MCP for Unity 10.3.0 | Coplay (CoplayDev) | MIT | `Packages/manifest.json` |
| glTFast, Cinemachine, Behavior, AI Navigation, Terrain Tools, Timeline, Shader Graph, URP | Unity Technologies | Unity Companion License | `Packages/manifest.json` |

## Modelos e animações

| O quê | Autor | Licença | Pasta |
| --- | --- | --- | --- |
| Universal Animation Library 1 e 2 | Quaternius | CC0 | `Assets/_Heroi/Arte/Animacoes` |
| Stylized Nature MegaKit | Quaternius | CC0 | `Assets/_Heroi/Arte/Kits/Natureza` |
| Medieval Village MegaKit | Quaternius | CC0 | `Assets/_Heroi/Arte/Kits/Vila` |
| Personagens (Dario, Celestina, Lira, Hilda, Rei, figurantes) | Feitos para o jogo no VRoid Studio (pixiv) | Próprios | `Assets/_Heroi/Arte/Personagens` |
| Fantasy Props MegaKit (versão grátis) | Quaternius | CC0 | `Assets/_Heroi/Arte/Kits/Props` |
| Cute Animated Monsters | Quaternius | CC0 | `Assets/_Heroi/Arte/Monstros` |
| Animações de andar, correr e rolar (Standard Walk, Running, Quick Roll To Run) | Adobe Mixamo | Uso livre no jogo; não pode redistribuir os arquivos | `Assets/_Heroi/Arte/Mixamo` (fora do Git: baixar em mixamo.com, "FBX for Unity, Without Skin, In Place") |
| Modelos 3D gerados no Tripo AI (24 personagens, 22 inimigos, 8 bases de figurantes com 80 variações de cor, 9 casas, poço, barraca, estátua de viagem, moinho, farol, palmeira, cacto e 3 árvores) | Gerados para o jogo no Tripo Studio (conta do Everaldo) | Próprios | `Assets/_Heroi/Arte/Tripo` |

## Efeitos

| O quê | Autor | Licença | Pasta |
| --- | --- | --- | --- |
| Magic Effects FREE | Hovl Studio | EULA da Unity Asset Store (pode usar no jogo, não pode redistribuir o pacote) | `Assets/Hovl Studio` (fora do Git: baixar pelo Package Manager) |

| Swordsman Skills Free Icons (ícones de skill) | Unity Asset Store | EULA da Asset Store | `Assets/Swordsman Skills Free Icons Art` (fora do Git) |

## Músicas, sons e fontes

| O quê | Autor | Licença | Pasta |
| --- | --- | --- | --- |
| RPG Orchestral Essentials (29 faixas) | Jonathan Shaw | Livre com **crédito obrigatório** | `Assets/_Heroi/Audio/Musicas` |
| RPG Audio, Interface Sounds e Impact Sounds (passos) | Kenney | CC0 | `Assets/_Heroi/Audio/Sons` |
| 80 CC0 RPG SFX; RPG Sound Pack | autores no OpenGameArt | CC0 | `Assets/_Heroi/Audio/Sons` |
| Nunito | Vernon Adams e colaboradores | OFL | `Assets/_Heroi/Arte/Fontes` (não usada desde 16/12) |
| Cinzel | Natanael Gama | OFL | `Assets/_Heroi/Arte/Fontes` (não usada desde 16/12) |
| Philosopher (títulos) | Jovanny Lemonad / The Philosopher Project Authors | OFL | `Assets/_Heroi/Arte/Fontes` |
| Zen Maru Gothic (textos) | Yoshimichi Ohira / The Zen Maru Gothic Project Authors | OFL | `Assets/_Heroi/Arte/Fontes` |

## Modelos próprios (Blender)

Tudo modelado por script no Blender (pasta `_blender/`), com textura pintada por degradê e assada, seguindo a estética dos modelos do Tripo. Ficam em `Assets/_Heroi/Arte/Blender`.

| O quê | Script |
| --- | --- |
| Brasa-Flor, Alga Perolada, Musgo Alto, Flor do Crepúsculo e os 4 baús | `heroi_blender.py`, `baus.py` |
| Cenários dos capítulos: castelo, torres, portões, navios, mina, ruínas, trono, ponte e carroça | `cenarios.py` |
| Interiores: móveis, janelas, vitral, estandartes, armadura, colunas, balcões, camas e fogão | `interiores.py` |
| Praça e missões: quadro do edital, palanque, fonte do porquinho, espelho mágico, torre de vigia, forja, palco do festival, farol de gelo, barricada, coruja-correio, mochila do mercador, janelas de vidro, floreiras, estandartes, tendas do quartel e o porquinho animado (corpo, cabeça e patas) | `missoes.py` |
| Ícone do jogo | `icone.py` |

As texturas de tábua, bloco de pedra, papel, xadrez, chama, lava e brilho são geradas por código em `_ferramentas/texturas.py`.

## Vozes provisórias (16/12)

Dublagem sintética, para trocar por vozes de verdade depois. Os arquivos ficam em `Assets/_Heroi/Audio/Falas/<ID>.ogg` (o ID é o mesmo das falas no código).

| Voz | Quem usa | Origem | Licença |
|---|---|---|---|
| Piper pt_BR faber (medium) | Dario e outros homens | rhasspy/piper-voices, dataset OHF-Voice | CC0 |
| Piper pt_BR cadu (medium) | homens (Sir Protocolo, Mestre Bordão, Rei Demônio…) | rhasspy/piper-voices, dataset OHF-Voice | CC0 |
| Piper pt_BR jeff (medium) | homens (Rei Aldemar, Mortimer, Gorgo…) | rhasspy/piper-voices, dataset OHF-Voice | CC0 |
| Piper pt_BR edresson (low) | homens (Ignatius, Ouraxes…) | rhasspy/piper-voices, TTS-Portuguese-Corpus (Edresson Casanova) | CC BY 4.0 |
| Microsoft Maria Desktop (Windows) | Celestina, Lira, Hilda e as mulheres | voz do Windows (SAPI) | uso provisório; trocar antes de publicar |
