# Tecla Mágica

Caixinha que abre em qualquer lugar do Windows com **Ctrl+Alt+T**. Você escreve, ela escolhe o destino e o Enter guarda.

| Tecla | O que faz |
|---|---|
| Enter | guarda no destino em amarelo |
| Tab / Shift+Tab | muda o destino |
| Shift+Enter | pula linha |
| Esc | cancela |
| Ctrl+H | abre a Central |

Para usar outro atalho: Central, aba **Para onde vai?**, botão **Trocar atalho**. Fica salvo em `config.json`.

## Central
A aba **Para onde vai?** tem o tutorial, o destino de cada tipo e botões que abrem o Mural e o diário.

Abre pelo atalho da área de trabalho ou clicando no ícone perto do relógio. Mostra tudo o que foi guardado, por dia, com busca e filtro por tipo. Dá para copiar, colar de novo no Mural ou abrir o dia no Obsidian.

As capturas são lidas direto do diário, inclusive as do Hermes, então o que você corrige no Obsidian aparece corrigido aqui. Os recados do Mural ficam registrados em `%LOCALAPPDATA%\TeclaMagica\mural.jsonl`: apagar um recado na parede não o tira do histórico.

## Para onde vai
- **Mural:** vira recado na parede. Com o Mural fechado, espera em `%LOCALAPPDATA%\Mural\entrada` e aparece quando ele abrir.
- **Ideia, Aprendi, Aconteceu:** uma linha em `## Capturas` do diário do dia, no cofre do Obsidian (`- HH:MM #tipo texto`). Ela só acrescenta, não faz commit. Quem organiza depois é o Claude.

## Como decide
1. Palpite imediato por palavras ("ideia", "aprendi", "fui"). O Enter nunca espera a IA.
2. O Ollama confere quando você para de digitar. Se você usou o Tab, vale a sua escolha.
3. Sem Ollama, ou com um jogo em tela cheia, fica só o palpite.

Modelo e cofre podem ser trocados em `config.json`, ao lado do programa: `{ "modelo": "qwen3:8b", "cofre": "C:\\caminho" }`.

## Mexer no código
- `src/Nucleo.cs`: destinos, Ollama e gravação. `src/Tecla.cs`: caixinha, atalho e ícone. `src/Central.cs`: histórico.
- Feche a Tecla (ícone perto do relógio) e rode `compilar.cmd`. Testes: `testar.cmd`, ou `testar.cmd ia` para medir a IA.
- Abra sempre pelo atalho, não pelo app do Claude: aberta por ele, a fila do Mural pode ir para outra pasta.
