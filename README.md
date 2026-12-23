# Herói por Sorteio (Unity)

RPG de mundo aberto com visual anime e comédia de aventura: um herói escolhido por sorteio, uma curandeira que cobra, uma maga que só tem uma magia por dia e uma tanque que dorme em pé. Projeto em **Unity 6.7 LTS (6000.7.0f1)** com URP. Versão **1.0 Alpha** (dezembro de 2026).

## Jogar
- Baixar o instalador em [Releases](https://github.com/oenningxp/Heroi-por-Sorteio/releases).
- A build do Windows sai em `Builds/Windows/HeroiPorSorteio.exe` (não fica no Git); o instalador sai de `_ferramentas/instalador.nsi` (NSIS).
- Teclado e mouse ou controle (Xbox e PlayStation). As teclas aparecem na tela conforme o que você usa.

| Ação | Teclado | Controle (Xbox) |
| --- | --- | --- |
| Andar / câmera | WASD / mouse | Analógicos |
| Correr | Shift | L3 |
| Pular | Espaço | A |
| Atacar (segurar: golpe carregado) | Botão esquerdo | X |
| Esquivar | Botão direito | B |
| Skills 1 a 3 / suprema (mirar e confirmar com o botão esquerdo) | 1, 2, 3 / 4 | RB + X, Y, B / RB + A |
| Travar a mira | Botão do meio | R3 |
| Trocar de personagem (toque: próximo; segurar: roda) | Q | LB |
| Interagir | F | Y |
| Poção | R | Direcional para cima |
| Mapa / menu | M / Esc | Menu |

## Abrir o projeto
- No Unity Hub, adicionar esta pasta como projeto. Os arquivos pesados ficam direto no Git, sem LFS.
- O pacote "Magic Effects FREE" (Hovl Studio) não pode ir para o Git: baixar pelo Package Manager.
- Montar o mundo: menu **Heroi > Montar fatia vertical** (uns 5 minutos). Depois, **Heroi > Jogo pronto > Configurar** e **Gerar build do Windows**.
- Código e conteúdo do jogo ficam em `Assets/_Heroi/`. Os modelos próprios são scripts do Blender em `_blender/` e as vozes provisórias saem de `_voz/`.
- Créditos e licenças de terceiros: `CREDITOS.md`.

A versão anterior, feita no Godot 4.7, está no histórico deste repositório (antes do commit "Migração para a Unity").
