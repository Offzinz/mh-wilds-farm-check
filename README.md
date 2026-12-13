# MH Wilds · Farm Check

App **portátil** (um único `.exe`, sem instalar nada) de checklist de farm para o **Monster Hunter Wilds**, com builds para as **14 armas**.

![platform](https://img.shields.io/badge/platform-Windows-lightgrey) ![version](https://img.shields.io/badge/version-1.4.0-blue) ![license](https://img.shields.io/badge/license-MIT-green)

## Como usar

1. Baixe `MHWildsFarmCheck.exe` na aba [**Releases**](../../releases).
2. Abra o `.exe` (pode ficar em qualquer pasta ou pen drive).
3. Informe seu **HR** (Hunter Rank) no campo no topo da barra lateral — o app recomenda automaticamente a melhor build da arma pro seu rank e pode filtrar só as builds que você já consegue montar.
4. Escolha a **arma** na esquerda e a **build** no topo (o seletor mostra o HR mínimo de cada build, ex.: `[HR41+]`).
5. Marque cada item conforme for farmando: arma e rolls Gogma, peças de armadura, decorações, talismã e a ordem de farm. A barra mostra o % da build e o progresso salva sozinho.

### Detecção do jogo

O botão **Detectar meu jogo** localiza a instalação na Steam (pela `appmanifest_2246340.acf`) e o save (`userdata\<id>\2246340\remote\win64_save`). O save é criptografado, então o app **não lê o inventário direto dele** — mas se você exportar o inventário no jogo (mod REFramework, ex.: *Monster Hunter Armory Inventory Exporter*), o botão **Importar inventário exportado** lê o JSON e marca sozinho os itens que você já tem.

## Funcionalidades

- 14 armas, builds meta HR100+ (ver. 1.043) e de progressão HR21–41, ordenadas por HR mínimo
- Foto do conjunto/peça e **monstro-alvo** em cada item da checklist
- Campo de HR do jogador com recomendação automática de build por rank, filtro “só builds do meu HR” e botão **Próximo farm**
- Contagem por seção, tooltips, ajuda/FAQ integrada e atalhos (Ctrl+F, Ctrl+E)
- **Monitoramento automático do jogo**: detecta instalação/save ao abrir, mostra jogo aberto/fechado e save atualizado, e importa sozinho quando o arquivo de inventário exportado (texto) muda
- Checklist por seção com prioridades, busca e filtro “só pendentes”
- Progresso persistente, exportar checklist (`.txt`), importar progresso
- **Auto-update**: com a URL do `manifest.json` configurada, novas versões são baixadas, validadas por SHA256 e aplicadas automaticamente

## Versão Web (v2.0.0)

O `index.html` da raiz é a interface nova em HTML/JS (arquivo único, abre offline no navegador): grade de builds com fotos, clique abre a build parte por parte com monstro-alvo e melhor forma de farmar por item, campo de HR com recomendação, botão Próximo farm e exportar/importar progresso. Para regenerar depois de mexer nos dados: `.\gerar-webapp.ps1` (exige `builds.json` via `.\gerar-dados.ps1`).
Online: https://offzinz.github.io/mh-wilds-farm-check/ (GitHub Pages, branch `main`, raiz).

## Auto-update (para quem mantém o projeto)

1. Compile o `.exe` novo (`.\build.ps1` no PowerShell).
2. Crie a Release no GitHub com o `.exe`.
3. Atualize `manifest.json` na raiz (versão, `downloadUrl`, `sha256`) e faça push.
4. Os usuários colam a URL Raw do manifest em **URL de atualização…** dentro do app.

Script pronto: `.\publicar-github.ps1` faz login, cria o repo, push, Release e o manifest em um comando só.

## Compilar do código-fonte

Requer apenas o compilador do .NET Framework que já vem no Windows:

```powershell
powershell -ExecutionPolicy Bypass -File .\build.ps1
```

## Aviso

Projeto de fã, sem vínculo com a Capcom. Monster Hunter Wilds é marca de seus respectivos donos. Builds adaptadas de guias públicos da comunidade (mhwildsbuild.com).

## Licença

MIT — veja [LICENSE](LICENSE).
