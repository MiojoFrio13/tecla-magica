# Tecla Mágica

Uma caixinha que abre em qualquer lugar do Windows. Você aperta um atalho, escreve, e ela manda a anotação para o lugar certo: o [Mural](https://github.com/MiojoFrio13/mural) ou o diário no Obsidian. Quem ajuda a escolher é uma IA local, pelo Ollama.

![A caixinha com uma anotação de exemplo](docs/caixa.png)

## O que ela faz
- **Anota de qualquer lugar** com Ctrl+Alt+T. O atalho pode ser trocado na Central.
- **Escolhe entre quatro tipos:** Mural, Ideia, Aprendi e Aconteceu. Tab corrige, Enter guarda.
- **Nunca espera a IA:** dá um palpite na hora, e o Ollama confere quando você para de digitar. Em 20 frases de teste, a IA acertou 19; só o palpite, 10.
- **Central** com histórico por dia, busca sem ligar para acento, filtros e um tutorial.
- **Desliga a IA com jogo em tela cheia**, para não disputar a placa de vídeo.

## Como usar
1. Rode `compilar.cmd`. Ele usa o compilador que já vem no Windows e gera o `TeclaMagica.exe`.
2. Abra o `TeclaMagica.exe`. A Central aparece e o atalho passa a valer.
3. Aperte Ctrl+Alt+T, escreva e dê Enter.

O manual completo está no [LEIA-ME.md](LEIA-ME.md).

## Requisitos
- Windows 11 com .NET Framework 4.8, que já costuma vir instalado.
- [Ollama](https://ollama.com) com o modelo `qwen3:8b`, opcional. Sem ele, fica só o palpite.
- Um cofre do Obsidian com a pasta `30-Minhas-Notas/diario` e o modelo `_sistema/modelos/diario.md`. O caminho do cofre pode ser trocado em `config.json`.
- O Mural 1.4 ou mais novo na pasta ao lado, para os recados.

## Estrutura
| Arquivo | O que tem |
|---|---|
| `src/Nucleo.cs` | Destinos, conversa com o Ollama e gravação |
| `src/Tecla.cs` | Caixinha, atalho e ícone perto do relógio |
| `src/Central.cs` | Histórico, busca e tutorial |
| `testes/` | Testes em pasta temporária (`testar.cmd`) |

As anotações ficam só no computador, fora deste repositório.

## Licença
Projeto pessoal, sem licença de uso definida.
