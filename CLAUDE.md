# CLAUDE.md: fundo-vivo

Papel de parede animado leve para o Windows 11 (vídeo, imagem, web), no lugar do Wallpaper Engine para esses três
tipos. Criado em 02/11/2026. Código em inglês; interface em português e inglês (desde a 2.10.0); documentação, changelog e commits em português.
Versão: `<Version>` do `src/FundoVivo/FundoVivo.csproj`, igual ao topo do `CHANGELOG.md`.

A pesquisa que decidiu a tecnologia, com as medições: `docs/pesquisa-wallpaper-animado-leve.md`.

## 1. Como roda

```
atalho / FundoVivo.exe (sem argumento) ─► sobe o motor (FundoVivo.exe --engine) se não estiver rodando ─► abre a janela (WPF)
motor: janela escondida "FundoVivoEngine" ─► uma WallpaperWindow por monitor, filha do WorkerW ─► conteúdo Video | Image | Web
janela ─► grava %APPDATA%\FundoVivo\config.json ─► WM_COPYDATA {"cmd":"reload"|"settings"|"quit"} ─► motor
motor ─► %LOCALAPPDATA%\FundoVivo\state.json (estado de cada monitor) ─► janela lê a cada 1,5 s
```

- **Dois processos de propósito**: o motor nunca carrega WPF; a janela de ajustes só existe enquanto está aberta.
- **Onde o wallpaper mora** (`Engine/Desktop.cs`): no 24H2 em diante o `Progman` tem `WS_EX_NOREDIRECTIONBITMAP` e o
  `WorkerW` é filho dele; antes, é o `WorkerW` de topo logo atrás do que tem o `SHELLDLL_DefView`. A janela do
  wallpaper vai dentro desse `WorkerW`, por cima de tudo que já estiver lá (o papel de parede do Windows ou o
  Wallpaper Engine). Conferido no PC dele (build 26300): é o mesmo lugar onde o Wallpaper Engine pendura a janela.
- **Vídeo** (`VideoWallpaper`): `Windows.Media.Playback.MediaPlayer` com `GetSurface(compositor)` num
  `DesktopWindowTarget` do Windows.UI.Composition. `CommandManager.IsEnabled = false` tira o wallpaper do painel de
  mídia do Windows e das teclas de mídia. **Não trocar por VLC, mpv ou MediaElement** (pesquisa: mais pesado, ou DLL
  nativa sem assinatura que o Smart App Control barra).
- **Imagem** (`ImageWallpaper`): decodifica pelo `BitmapDecoder` do WinRT já no tamanho do monitor (com o corte do
  Preencher) e sobe uma vez numa drawing surface; o D3D11 só é criado quando aparece a primeira imagem. GIF animado
  mostra só o primeiro quadro.
- **Web** (`WebWallpaper`): WebView2, um nome de host virtual por wallpaper (o `localStorage` não se mistura),
  `web-shim.js` injetado antes da página recria a API do Wallpaper Engine: `wallpaperPropertyListener`
  (`applyUserProperties`, `applyGeneralProperties` com o fps do monitor, `setPaused`) e
  `wallpaperRegisterAudioListener` (128 valores: 64 faixas do canal esquerdo e 64 do direito, ~30 por segundo).
  Os listeners de mídia (capa, título da música) são aceitos e ficam mudos. Pausar = `setPaused(true)`, controller
  invisível, `TrySuspendAsync` e memória em `Low`. **`HardwareMediaKeyHandling` vai no `--disable-features`**
  (2.10.2): sem ele, página com `<video>`/`<audio>` com som aparecia nos controles de mídia do Windows como
  `msedgewebview2.exe` "Playing" com o título do vídeo (o Lume via isso). Conferido em 01/12/2026 com o WebView2 158:
  com o flag, zero sessões no `GlobalSystemMediaTransportControlsSessionManager` e o vídeo tocando; sem ele, uma
  (mudo não aparece em nenhum dos dois casos). Feature nova entra no **mesmo** `--disable-features`, separada por
  vírgula: um segundo `--disable-features` substitui o primeiro.
- **Áudio** (`AudioSpectrum`): loopback WASAPI por COM direto, sem NAudio; só roda enquanto um wallpaper web pediu
  áudio, não está pausado e a opção está ligada.
- **Mouse** (`EngineHost.OnRawInput`): raw input com `RIDEV_INPUTSINK`, ligado só quando há wallpaper web; se o que
  está embaixo do cursor é a própria área de trabalho, repassa para o `Chrome_RenderWidgetHostHWND` do WebView2.
- **Pausa** (`PauseMonitor`): a cada 1 s e logo depois de troca de janela em primeiro plano, minimizar ou fim de
  arrastar. Janela visível que cobre o monitor inteiro = tela cheia; que cobre a área de trabalho = coberto. Ignora
  sobreposições que deixam o clique passar (GeForce, Steam, Discord), janelas de ferramenta, translúcidas e as do
  shell. `SHQueryUserNotificationState` (jogo D3D, apresentação) também conta como tela cheia. Por padrão, tela cheia
  num monitor pausa todos (a 3060 dele é o gargalo nos jogos).
- **Explorer reiniciado**: a mensagem `TaskbarCreated` recria o ícone da bandeja e refaz os wallpapers.
- **Monitores** (`Core/Monitors.cs`): o id estável é o caminho do monitor do `QueryDisplayConfig`
  (`\\?\DISPLAY#AUS342B#...`), não o `\\.\DISPLAYn`, que muda com a ordem dos cabos. **Mas o meio do caminho muda
  com a placa de vídeo** (2.10.1): com a RTX 5070, em 21/11/2026, o ultrawide passou de `5&a2dc00&0&UID8449` para
  `5&477e92c&0&UID8449`, e a entrada velha ficou para sempre na config (a biblioteca mostrava o monitor duas vezes).
  `Monitors.Reconcile`, chamado pela engine e pela janela sempre que relêem os monitores, liga um monitor salvo que
  sumiu a uma tela ligada pelo modelo do EDID e pelo `UID` do conector (ou só pelo modelo, quando só há uma tela dele
  e uma entrada sumida dele): o wallpaper e a playlist vão para o id novo, ou a entrada velha sai se a tela já tem os
  dela. Sem par, a entrada fica (TV desligada volta depois), mas a biblioteca só cita monitor ligado.

- **Idioma** (`Core/Loc.cs`, 2.10.0): tabelas `(chave, pt, en)` em `Core/Strings/Strings*.cs`, lidas por `Loc.T("chave", args)`
  no código e `{loc:T chave}` no XAML (`xmlns:loc="clr-namespace:FundoVivo.Core"`). Segue o idioma do Windows
  (`AppConfig.Language` = `auto`|`pt`|`en`, forçado em Ajustes; `FUNDOVIVO_LANG=pt|en` ganha de tudo, para testes).
  Em inglês o app é "Living Wallpaper" (`Loc.AppName`; `AppPaths.AppName` aponta para ele; nunca escrever o nome
  direto em texto de tela, passar como `{0}`). Trocar o idioma refaz a janela (`RebuildForLanguage`) e o motor
  relê no `settings`/`reload`. **Texto novo de tela entra na tabela, com chave literal (nada de chave montada)**;
  `python ferramentas\check_strings.py` confere chaves faltando, duplicadas e `{n}` diferentes entre pt e en. Log,
  comentário, id interno, campo do `config.json`, comando e erro de arquivo corrompido não se traduzem. Nunca decidir
  lógica comparando texto de tela (o filtro de classificação compara o rótulo do idioma atual de propósito: a
  biblioteca é relida ao trocar). Tags do Wallpaper Engine: em inglês saem como vêm no arquivo. `.vivo`: bloco
  opcional `i18n.<pt|en>.{title,tags}`; os exemplos têm o `en`. O teste `--screenshot ... language en` refaz a janela.
- **Tema** (`Settings/ThemeManager.cs`, 2.1.0): a cara do pack de programas dele para o Windows, igual à da `ilha`
  (a pílula e o menu estilo Central de Controle, **não** a janela de configurações dela, que ele acha feia) e à do
  `relogio-mond`: escuro em preto puro com os cinzas de sistema da Apple (`#1C1C1E`, `#2C2C2E`), texto branco a
  100/58/35%, cores de estado de sistema (verde `#30D158`, laranja `#FF9F0A`, vermelho `#FF453A`); claro em `#F2F2F7`.
  Blocos com raio 22 a 26 e sem borda, controles em pílula (**raio = meia altura pelo conversor `Pill`; nunca `CornerRadius="999"`**: o WPF não limita o raio como o CSS e desenha uma elipse esticada em volta do controle, o que ele viu e odiou na 2.1.0) (o escolhido é branco com texto preto, como os blocos
  ativos da ilha), botões e campos preenchidos sem borda. O bloco dos monitores (`Stage*`) é escuro nos dois temas.
  Títulos e rótulos em **Quicksand** (a fonte do relógio, OFL, em `src/FundoVivo/Fonts` com a licença; recurso
  `Brand`), corpo em Segoe UI Variable. Mexeu num dos três? Os outros dois acompanham. As paletas ficam
  nos recursos da aplicação; tudo no XAML usa os pincéis como `DynamicResource`, então trocar repinta a janela aberta.
  O que é montado em código (cartões, mapa, painel) é refeito no evento `ThemeManager.Changed`. Padrão: seguir o
  Windows (`AppsUseLightTheme`), acompanhando a troca enquanto a janela está aberta. Pincel novo entra nas duas
  paletas e sempre como `DynamicResource`. `FUNDOVIVO_THEME=light|dark` força um nas fotos de teste, e
  `--screenshot ... theme dark` testa a troca ao vivo.

- **Tags** (`Core/Tags.cs`): as do Wallpaper Engine (`tags` do `project.json`, vocabulário fixo em inglês) aparecem
  traduzidas; as do usuário ficam em `UserItem.Tags`. Tudo se compara por `Tags.Key` (sem maiúscula nem acento), e
  `Tags.Canonical` faz a tag digitada pegar a grafia que já existe. `contentrating` vira Livre/Questionável/Adulto. No
  filtro, tags marcadas valem juntas (E) e classificações marcadas valem qualquer uma (OU).
- **Limite de fps** (`AppConfig.FpsLimit`, 30/60/120/144/160, padrão 60; `EffectiveFps` = o menor entre ele e a taxa
  do monitor): o motor passa para o web em `applyGeneralProperties` **e** o `web-shim.js` segura o
  `requestAnimationFrame` da página nesse ritmo, porque só 4 dos 23 web da biblioteca dele leem o fps da API e 13
  desenham por rAF. O valor inicial vai escrito no lugar do marcador `/*FPS*/0` do shim, então vale desde o primeiro
  quadro. CSS e laços por timer não obedecem (dito na interface). Vídeo toca no fps do arquivo; o painel lê
  `System.Video.FrameRate`. Medido: 60 → 60 quadros/s nos dois monitores; 160 → 161 no de 250 Hz e 145 no de 144 Hz.

- **Cenas convertidas em vídeo** (1.3.0; `Core/SceneProject.cs`, `SceneConverter.cs`, `SceneJobs.cs`, `SceneCache.cs`):
  - `scene.pkg` = string `PKGVxxxx`, contagem, tabela (nome, offset, tamanho) e os arquivos. Para classificar só se lê o
    `scene.json` e os `.js` (cache em `scene-cache.json` por tamanho e data do pacote).
  - Classificação: parallax (`general.cameraparallax` e `cameraparallaxamount`), som (`supportsaudioprocessing` ou
    efeito de áudio no `scene.json`), mouse e relógio separados desde a 2.4.0 (`SceneTraits.Mouse` e `Clock`, regex nos
    scripts e no `scene.json`; 46 e 98 das dele) e som de fundo (`BackgroundSound`: objeto `sound` fora do modo
    `random`, 103). `SuggestedLoop`: o menor loop de 10 a 60 s em que cabem inteiras todas as animações de linha do
    tempo (`animation.options`: `length / fps`, `mirror` vale o dobro); 43 cenas têm. As 12 "cenas de GIF" (modelo de GIF do
    Wallpaper Engine) guardam tudo em `gifscene.pkg` com `gifscene.json`: o pacote se acha pelo nome do arquivo de
    cena do `project.json` (`SceneProject.PackageOf`). Até a 2.1.1 só se procurava `scene.pkg`, elas caíam em
    "Sem leitura" e a conversão quebrava (o texto antigo daqui dizia que convertiam; não convertiam).
  - Gravação: a cena é desempacotada em `%LOCALAPPDATA%\FundoVivo\scene-work\<job>` com `cameraparallax = false` (o
    parallax nunca vai para o vídeo; o caminho de mouse parado foi descartado porque mexeria no mouse dele), aberta
    com `wallpaper64.exe -control openWallpaper -file ... -playInWindow <título> -width -height`, a janela
    (`WPEOverlappedWallpaper`) é **só movida** para a direita da área de trabalho (o Wallpaper Engine ignora
    `-x/-y`, então ela pisca no canto por um instante; redimensionar faz ele escolher outro tamanho, e em -32000 a
    altura vira 65535) e gravada pelo `gfxcapture` do ffmpeg (`hwnd`, sem cursor) em NVENC CQ 16.
  - Limites medidos em 02/11/2026: o Windows não deixa a janela passar da altura da área de trabalho (1895 px úteis
    aqui), então o monitor em pé e a TV gravam menores e são ampliados; NVENC H.264 vai até 4096 de largura, então o
    ultrawide com sobra de parallax sai em **HEVC** (o Windows tem o decodificador). O vídeo sai no fps do Wallpaper
    Engine (o dele está em 30); o Fundo Vivo não mexe nessa configuração.
  - Loop: grava `duração + emenda` e mistura (`xfade`) os últimos segundos com os primeiros. Medido: a diferença entre
    o último e o primeiro quadro é igual à de dois quadros seguidos.
  - Parallax: sobra por lado = intensidade x 0,25 (de 2% a 15%), em `MonitorAssignment.ParallaxMargin`. O motor
    (`VideoWallpaper.SetPointer`) desloca o vídeo maior conforme o cursor naquele monitor, animado no compositor,
    no máximo ~30 alvos por segundo, só em Preencher, nunca pausado; o raw input liga só se existir vídeo assim.
    `FUNDOVIVO_TEST_LAYER=beside` põe a área de trabalho de teste logo à direita da tela (ainda composta), e o
    comando de teste `{"cmd":"pan","x":..,"y":..}` move o "cursor" sem tocar no mouse: assim o pan foi fotografado.
  - A conversão roda em `FundoVivo.exe --convert-scenes` (fila em `%LOCALAPPDATA%\FundoVivo\scene-jobs`, um mutex
    por vez), nunca no motor. Pronta, grava `ConvertedScenes` e, se pedido, o monitor, e manda `reload`.
  - **Som de fundo** (2.4.0): ao fim da gravação, o primeiro arquivo do primeiro objeto `sound` em loop sai do pacote,
    vira AAC (`.m4a` ao lado do vídeo, com o `volume` do objeto) e vai em `ConvertedScene.Audio` e
    `MonitorAssignment.Audio`. O `VideoWallpaper` toca num segundo `MediaPlayer`, só de áudio, em loop no tempo dele
    (não no do vídeo), com o volume do item. Durante a gravação esse som toca no PC (o Wallpaper Engine não é
    silenciado: mexeria na configuração dele).
  - **Opções do autor** (2.4.0): o `SceneDialog` usa o mesmo `PropertyEditor` dos web; os valores vão em
    `SceneJob.Properties` e o `SceneConverter.ApplyProperties` escreve no `project.json` da cópia. **Confirmado em
    02/11/2026**: o Wallpaper Engine usa os valores da cópia (Mario Kart DS - Credits com Show Clock e Show Date
    desligados saiu sem hora e sem data). As escolhas ficam em `Items[id].Properties` da cena, e o `--set` usa elas.
  - **Cenas de imagem animada única, direto da folha** (2.2.0; `Core/SpriteScene.cs`, `Core/WeTexture.cs`): um objeto
    `image` visível só, sem `effects`, sem partícula, texto, som, modelo ou luz, cor e alpha normais, cobrindo a
    `orthogonalprojection` inteira (ou o modelo antigo de GIF, que não guarda tamanho), e a textura do material em
    RGBA (formato 0) com a flag de animada. Marca `SceneTraits.Direct` (tag "Vira vídeo direto"; 14 das 224 dele).
    O `.tex` é lido inteiro (LZ4 de bloco escrito à mão, só o mipmap 0) e cada quadro é recortado da folha e mandado
    cru para o ffmpeg, que cobre o monitor (com a sobra do parallax, se tiver) com `neighbor` quando a textura é de
    filtro de ponto. Tempos iguais tocam no próprio ritmo (0,06 s = 16,7 fps); desiguais vão para uma grade de 60. A
    sequência se repete inteira até passar de 10 s. Tabela de quadros: 32 bytes (imagem, tempo, x, y, largura, dois
    de rotação, altura), em float, **menos a `TEXS0001`, que guarda o retângulo em int32** (Aesthetic City). Quadro
    girado ou textura em outro formato: `null`, e a cena volta para a gravação pelo Wallpaper Engine. O cache das
    cenas tem `Version` (2): tag nova na classificação = subir o número, senão as entradas antigas não mudam.
  - **GIF do usuário animado** (2.2.0, `Core/GifConverter.cs`): GIF com mais de um quadro vira vídeo ao ser posto no
    monitor (job `kind: gif`, `ConvertedScenes` com `SourceStamp`, atribuição `video` com `sceneId`). Pequeno (altura
    até metade da do monitor) é ampliado por fator inteiro com `neighbor`; grande vai para a altura do monitor. Pela
    ilha ele ainda chega como `image` e mostra o primeiro quadro.
  - **Testar conversão daqui**: os processos abertos pelo app do Claude enxergam um AppData virtual, e o Wallpaper
    Engine não acharia a cópia desempacotada. Use `FUNDOVIVO_HOME` numa pasta fora do AppData (`build\test-home`).
- **Formato próprio `.vivo`** (2.0.0; `Core/Packages.cs`, `Core/PackageRenderer.cs`, `Runtime/`, `docs/formato-vivo.md`,
  `schema/vivo.schema.json`, exemplos em `examples/`):
  - É dado, não código: zip com `wallpaper.json` e assets. O runtime (`Runtime/index.html` e `vivo.js`, WebGL2) vai
    embutido no exe e é escrito ao lado do conteúdo desempacotado em `%LOCALAPPDATA%\FundoVivo\packages\<hash>`
    (um por versão do arquivo e do app; guarda contra caminho `../` no zip).
  - **O desenho é função pura do tempo** (`draw(t)`): partículas em forma fechada com número inteiro de voltas por
    loop, períodos arredondados para dividir o loop, `spin` com voltas inteiras. Nunca usar `performance.now` nem estado
    acumulado no runtime: é isso que deixa a mesma cena tocar ao vivo e ser renderizada quadro a quadro com loop perfeito.
  - Ao vivo (`mode=live`, padrão): a atribuição é `type: web` com `file` = o `.vivo` e `package` preenchido; o motor
    chama `Packages.Prepare` e abre como web (shim, fps, pausa, som e mouse de sempre). Só vai ao vivo o que tem animação
    `audio`.
  - Renderizado (`mode=render`): job `kind: package` na fila das cenas; `PackageRenderer` abre o runtime numa WebView2
    própria (perfil `webview-render`, outra janela fora da tela, `CalculateNativeWinOcclusion` desligado), passa um
    `CoreWebView2SharedBuffer`, pede cada quadro por `{type:'frame', t}` e manda os pixels (RGBA de baixo para cima,
    `vflip` no ffmpeg) direto para o NVENC. Resultado em `ConvertedScenes` com `SourceStamp` (tamanho + data do
    arquivo): mudou o `.vivo`, renderiza de novo. A atribuição é `type: video` com `sceneId` e `package`.
  - Medido em 02/11/2026: 1200 quadros 3646×1526 em 15,6 s. O grão de filme fica **parado no vídeo** (mudando a cada
    quadro, a neve saía com 61 Mbit/s; parado, 8,6), e o encoder vai com CQ 21 e teto de 30 Mbit/s (a chuva chegava
    a 60). Ao vivo no ultrawide: 59 a 60 fps.
  - **Camadas da 2.5.0** (`text`, `code`, `wave`, `noise`, `spectrum`, `cube`, `tendrils`, `shape: polygon`,
    `preset: streaks`; efeitos `shake` e `chromatic`): todas função do tempo, como o resto. Texto e glifos são desenhados
    pelo navegador num `<canvas>` 2D e sobem como textura (o texto só refaz a textura quando muda o que aparece); cubo,
    polígono e tentáculos são triângulos montados na CPU a cada quadro (`P.flat`). O som chega em 64 faixas
    (`spectrum`), com `level(band)` aceitando nome, número ou `[de, até]`. **O que conta como "ao vivo" tem que bater
    nos dois lados**: `wantsSound` no `vivo.js` e o `realtime` do `Packages.Inspect` (animação `audio`, camada
    `spectrum` ou `electric`, `audio` em camada, `band` em efeito).
  - **Camadas da 2.6.0**: `water` (mar com perspectiva: soma de ondas `exp(sin - 1)` em que cada uma arrasta as menores,
    o truque que enruga as cristas; normal pela derivada analítica, sem segunda conta; 60 fps no ultrawide com 17
    ondas) e `electric` (pontos e raios por deslocamento do ponto médio, triângulos na CPU; segue o mouse pelo
    `pointer.seen`, que só fica verdadeiro com `mousemove` ou `mx` na foto, então vídeo e foto usam o caminho próprio).
    O cubo virou 3D de verdade (`yaw`, `pitch`, faces de costas descartadas, blocos ordenados pela profundidade).
  - **`animate` em propriedade que a camada não escreveu**: o `animated()` marca em `v._fromDefault` e o `prop()` soma o
    padrão. Até a 2.5.0 partia de 0 (as ondas do Angled Waves ficavam retas sem música). Propriedade nova que pode ser
    animada sempre lida pelo `prop(v, l, nome, padrão)`.
  - **Recursos da 2.7.0** (para as cópias quase idênticas): imagem com `scroll`, `ripple` (mapa de normais, a conta do
    `waterripple` do Wallpaper Engine com o deslize trocado por um círculo, para o loop fechar), `mask`, `colorMask` e
    `light`; efeitos `ripple` e `lens`; riscos `pill`/`flat`/tamanho fixo; cubo com `perspective` e `gradient`;
    `electric` com `style: tentacles`; `fontFile` em texto; `grain` com `mode: multiply` e hash inteiro (o de seno fazia
    listras). Loop até 3600 s; **acima de 120 s conta como ao vivo nos dois lados** (`realtime` no `vivo.js` e no
    `Packages.Inspect`), porque viraria um vídeo enorme. Todo uniform novo do `P.image` tem que ser zerado no desenho
    do texto, que usa o mesmo programa.
  - **Medir fps de `.vivo` com imagem grande**: o motor de teste grava duas leituras de quadros (`web stats` aos 8 s e
    `web stats2` aos 16 s); o fps certo é a diferença entre elas dividida por 8. Só a primeira mistura o carregamento:
    o Star Trails, com folhas de até 7285 px, dava 56 nela e 60 na diferença.
  - **Ruído pesado**: a inclinação do relevo vem de `dFdx`/`dFdy` do ruído (uma conta por pixel); com três contas a
    fumaça dava 54 fps no ultrawide e com uma deu 71 a 130 (medido com o Rocket League aberto usando 58% da placa).
  - Cópias de teste de 11 wallpapers do Workshop dele em `build\copias\` (fora do git e do repositório público, de
    propósito: recriam o trabalho de outras pessoas). **Desde a 2.7.0 várias usam as imagens e fontes dos originais**
    (para ficarem quase idênticas, a pedido dele): nunca publicar nem pôr no git. Angled Waves, Black Waves e Star
    Trails batem pixel a pixel com o original desenhado pelas contas dos shaders do Wallpaper Engine; os web foram
    medidos contra a página original aberta no navegador. Em 03/11/2026 (com o PC livre, a pedido dele) as quatro cenas
    aproximadas foram gravadas no próprio Wallpaper Engine pelo conversor, numa casa de teste (`--set principal
    "<nome>"` com `FUNDOVIVO_HOME=build\test-home`, duração 12 s) e ajustadas contra a gravação: a luz do SandBlack foi
    ajustada por mínimos quadrados bloco a bloco (ambiente 0,74, intensidade 2,55), e o cubo e o Neon mudaram de
    tamanho, cor e velocidade (a prévia do Neon era acelerada). Na 2.8.2 o Chroma passou a ter o véu do original (o
    sorteio de seno das partículas amontoava milhares de linhas nas mesmas colunas; trocado por um hash inteiro) e pulsa
    com o grave; o SandBlack ganhou desfoque, a chuva inclinada desenhada por cima dos efeitos (`overEffects`) e a foto
    1% maior (a última coluna dela é clara). Ajustes por cima do gerador: `overrides.py` ao lado dele. Medido em 02/11/2026,
    3440x1440, limite 60: todas entre 59 e 60 fps depois da troca do relevo; na 2.6.0, Black Waves, SandBlack, Chroma
    Drencher, Electrico, cubo e Angled Waves refeitos pelo que ele apontou, todos a 59 ou 60. O gerador é um script fora
    do projeto; o que vale é o `wallpaper.json` de cada pasta.
  - `FundoVivo.exe --vivo-still <vivo> <png> <w> <h> [t] [margem] [som]` desenha um quadro com o mesmo renderizador: é o
    jeito de testar as três proporções sem pôr nada na tela dele. Headless Edge tira a foto antes das imagens
    decodificarem (sai preto); use isso ou o MCP chrome-devtools.
- **Onde um item vai parar** (`Core/Placement.cs`, 2.3.0): `Ready` diz o que o item toca naquele monitor agora (ou
  `null` quando precisa virar vídeo antes) e `JobFor` dá o job que faz o vídeo. A janela, a playlist e o `--set` usam
  os dois; só a janela abre o diálogo de duração das cenas gravadas. Regra nova de "como um item toca" entra aqui,
  não no `SettingsWindow`.
- **Playlist por monitor** (2.3.0, `AppConfig.Playlists` por id do monitor): cada entrada é uma `MonitorAssignment`
  pronta (por isso só entra o que já toca naquele monitor). O motor (`EngineHost.RotatePlaylists`, no `Tick`) troca
  quando passou `Minutes` desde `Changed`, **só com o monitor em `playing`**; `Advance` grava no `config.json` (o mesmo
  `Mutate` de sempre) e pula arquivo que sumiu. Escolher à mão, pela janela ou pelo `--set`, zera o relógio. A troca é
  seca, sem transição.
- **Programas que pausam tudo** (2.3.0, `Pause.Programs`): nome do processo, pausar ou tirar da memória; tirar
  ganha. A lista de processos é lida no máximo a cada 2 s, só os nomes (nenhum handle no processo de ninguém, como a
  ilha faz pelo anti-cheat). Estados `paused-program` e `unloaded-program`, e o nome vai no `state.json` (`program`).
- **Recentes** (2.11.0, `Core/Recent.cs`): `AppConfig.Recent` guarda os últimos 12 wallpapers que estiveram numa tela, com a
  miniatura quando há. O `Rebuild` anota; `{"cmd":"recent","item":...,"monitor":...}` no `WM_COPYDATA` põe um de volta, e só o
  que está na lista. Quem usa é o Leme (contrato em `leme/docs/contrato-dos-apps.md`), que também lê o `state.json` e o
  `config.json`: mudar nome de campo desses dois quebra o bloco de lá.
- **Linha de comando** (2.3.0, `Core/Cli.cs`): `--pause`, `--resume`, `--toggle-pause` e `--next [monitor]` viram
  comandos `pause` e `next` no `WM_COPYDATA`; `--set <monitor> <arquivo ou nome>` resolve como um clique (põe na
  biblioteca o arquivo que não estiver lá). Sem console: código de saída 0, 2 (fazendo o vídeo antes) ou 1, e o
  registro em `logs\cli.log`. O monitor é `principal`, número da esquerda para a direita ou parte do nome.
- **Contrato com a ilha** (módulo `fundo` do projeto `ilha`, desde 02/11/2026): ela lê a biblioteca e escreve no
  `config.json` daqui (`monitors` → `itemId`, `type`, `file`, `title`, `monitorName`, e o comando `reload` na janela
  `FundoVivoEngine`). **Não renomear esses campos nem o comando sem atualizar `ilha\src\Ilha\Modulos\Fundo\FundoVivoBridge.cs`**:
  ela quebraria calada. Campos novos são seguros (ela preserva o JSON inteiro). Ela não lista cenas. Por isso o `.vivo`
  nunca aparece como `type` novo no `monitors`: vai como `web` ou `video`, com o campo novo `package`. Mas a ilha
  lista os `userItems` e copia o `type` deles: um `.vivo` escolhido por lá chega como `type: package`, que o motor
  abre pelo caminho web (toca ao vivo, sem virar vídeo). Funciona; não tirar esse caminho do `EngineHost.Load`.

## 2. Comandos

- Compilar e atualizar `app\`: `powershell -ExecutionPolicy Bypass -File ferramentas\compilar.ps1` (também empacota
  `examples\*` em `app\examples\*.vivo`; o Smart App Control às vezes barra o próprio `.exe`, e o script sorteia outro
  carimbo nesse caso também)
- Refazer as imagens dos exemplos: `python ferramentas\make_example_assets.py`
- Fechar o motor: `app\FundoVivo.exe --quit`
- Diagnóstico (escreve no `describe.log`): `app\FundoVivo.exe --describe`
- Publicar versão (decisão dele): subir a versão no `versao.json`, no `<Version>` do csproj e no topo do `CHANGELOG.md`
  (o script recusa se os três não batem), commit, push, `ferramentas\publicar-versao.ps1`.
- Só gerar o pacote, sem GitHub: `ferramentas\publicar-versao.ps1 -SoGerar [pasta]` compila, empacota em
  `build\release\fundo-vivo-<versão>.zip` (ou na pasta dada; com `notas-<versão>.md` e `SHA256-<versão>.txt`; os pacotes
  das outras versões ficam), abre a cópia desempacotada e confere que o Windows deixa ela rodar. É o pacote que o
  setup do `desktop-glow` usa (ele chama sem pasta e procura em `build\release`).
- **Formato de release comum aos apps do setup (2.9.1, pedido dele em 03/11/2026)**: o do `clave`, que o
  `relogio-mond` e o `ilha-cursors` já seguem (a ilha ainda não tinha `versao.json` nesse dia): `versao.json` na raiz com `versao` e `repositorio`, pacote
  `<repo>-<versão>.zip`, tag `vX.Y.Z`, título "Fundo Vivo X.Y.Z", notas da seção do changelog, `--quit` para fechar. O
  zip não leva `.pdb` e o `FundoVivo.exe` fica na raiz dele: o setup procura ali, e o atualizador aceita a raiz ou uma
  pasta desde a 1.0.0, então mudar o miolo do zip não quebra a atualização de ninguém.

## 3. Decisões que não se desfazem sem motivo

- **Smart App Control barra DLL .NET também** (02/11/2026, contra o que a nota antiga do ambiente dizia): o mesmo
  projeto passou numa compilação e foi barrado na seguinte, por hash. Por isso **só compilar pelo `compilar.ps1`**:
  cada tentativa leva um carimbo sorteado em `SourceRevisionId` (muda o hash da DLL e do .exe, que herda a versão do
  assembly), o `FundoVivo.exe --check-load` carrega cada DLL e, se o Windows barrar, o script sorteia outro. As DLLs
  de pacote (WebView2, WinRT) são assinadas pela Microsoft e passam.
- **Release**: o pacote é a pasta `build\publish` compilada aqui (o hash que passou no PC dele). O atualizador
  (`Core/Updater.cs`) exige o SHA-256 que o GitHub informa no asset, troca a pasta por um script PowerShell fora do
  app e volta para a anterior se a nova não gravar `started.txt` em 25 s. Na cópia de desenvolvimento (tem `.git` do
  lado de `app\`) ele recusa e manda usar git e `compilar.ps1`, como o Clave.
- **Cena do Wallpaper Engine não é desenhada pelo Fundo Vivo**: formato proprietário (`scene.pkg`, texturas `.tex`,
  shaders próprios). Ela entra só convertida em vídeo pelo próprio Wallpaper Engine (1.3.0). Não prometer mais que isso.
- **"Abrir com o Windows" manda em duas coisas** (2.10.3, `StartupEntry`): o valor no Run e a tarefa agendada
  "Desktop Glow - Fundo Vivo", que o setup do `desktop-glow` cria. Até a 2.10.2 o botão só mexia no Run, e o programa
  seguia abrindo no logon pela tarefa (caso real no PC dele em 29/12/2026). A tarefa é desligada, não apagada, e só se
  abrir esta cópia do programa. O veto do Gerenciador de Tarefas (`StartupApproved`) também é lido e limpo.
- **Configuração sempre relida antes de gravar** (`SettingsWindow.Mutate`): o motor grava o "pausar tudo" do ícone da
  bandeja no mesmo arquivo.
- **Conversão** (`Core/VideoConverter.cs`): ffmpeg do PATH, `h264_nvenc` e, se falhar, `libx264`; a cópia vai para
  `%LOCALAPPDATA%\FundoVivo\converted` e vale só para aquele tamanho de monitor, aquele encaixe e aquele tamanho de
  arquivo original. O original nunca é mexido.

## 4. Testar sem mexer na tela dele

Pendurar na área de trabalho de verdade troca o papel de parede dele enquanto roda: **só com o OK dele**. Para o
resto:

- `FUNDOVIVO_HOME=<pasta>` muda toda a configuração e os dados para `<pasta>\roaming` e `<pasta>\local`.
- `FUNDOVIVO_TEST_LAYER=offscreen` (com o `HOME` acima) usa uma janela fora de todos os monitores no lugar do
  `WorkerW`; também não cria o ícone da bandeja. Mede decodificação e renderização, não a apresentação na tela.
- `FUNDOVIVO_TEST_NOPAUSE=1` ignora a regra de pausa (senão um jogo aberto pausa tudo e a medição sai zerada).
- `FundoVivo.exe --screenshot <png> library|settings <largura> <altura> [assign <trecho da pasta>]` renderiza a janela
  num PNG fora da tela; com `assign`, põe aquele wallpaper no primeiro monitor que não é o principal, como um clique.
  Isso sobe o motor: deixe o `TEST_LAYER=offscreen` ligado junto.
- Em modo de teste o wallpaper web grava no `engine.log`, 8 s depois de abrir, os contadores do `web-shim.js`
  (`audioFrames`, `propsApplied`, `generalApplied`) e se achou a janela que recebe o mouse.
- **Armadilha**: no PowerShell 5.1, `Start-Process -Wait` espera os processos filhos também. A janela abre o motor,
  então `-Wait` nela trava até o motor fechar. Use `-PassThru` e `WaitForExit(ms)`.

## 5. Testado na área de trabalho de verdade (02/11/2026, com o OK dele)

- Vídeo preenchendo o ultrawide atrás dos ícones e do Relógio Mond, web no monitor em pé.
- Janela do Claude maximizada no monitor em pé: "pausado: janela na frente" só nele.
- Janela preta sem borda no ultrawide (como um jogo em tela cheia): os dois pausam e voltam quando ela fecha.
- "Tirar da memória": o programa inteiro cai de ~480 MB para 29 MB durante a tela cheia e volta sozinho.
- Clique numa área vazia do ultrawide chega no wallpaper web (`click forwarded` no `engine.log`).
- Ao fechar, o Wallpaper Engine volta a aparecer e não sobra processo.

Três defeitos que só apareceram assim e foram corrigidos: o `QUNS_BUSY` do Windows aparece sem programa em tela
cheia nenhum neste PC (fica fora da regra); o vídeo saía com faixas pretas em Preencher (a superfície agora tem o
formato do vídeo); e a memória do vídeo só voltava quando o GC passava (agora o `MediaSource` é fechado e o motor
coleta logo depois de tirar um wallpaper).

## 6. Pendente

- **Inglês: feito na 2.10.0 (04/11/2026).** Pacote novo gerado; falta o setup do `desktop-glow` ser refeito com ele
  (a sessão do desktop-glow faz). Ver o item "Idioma" na seção 1.

- **Feito, wallpapers próprios** (2.8.0, pedido dele): `night-tide`, `aurora-curtain`, `dusk-layers`, `sparks` e `sound-cube` em
  `examples/`, ao lado dos quatro da 2.0.0. Só camadas procedurais (nenhuma imagem nem fonte de ninguém); cada um mostra
  um recurso (mar, riscos com cores sorteadas, ondas, eletricidade, cubo com barras do som). A `preview.jpg` sai do
  `--vivo-still` em 1280x720 com som de mentira. Os nove a 60 fps no ultrawide. Na 2.9.0 entrou o décimo, `northern-lights`
  (Aurora boreal, a pedido dele: só céu, três fitas coloridas), com a camada `aurora` nova (`P.aurora`): a borda é
  inclinada por `tan(angle)` sem girar os raios, que ficam verticais, e entre os raios o fundo é zero. **Armadilha
  vista nela**: qualquer luz difusa no corpo da fita, um céu que clareia para baixo ou uma costura que escorre abaixo
  da borda fazem o espaço abaixo de cada fita parecer um morro; o céu fica escuro por igual. O fps dele e o do Chroma e
  do SandBlack da 2.8.2 ficaram sem medir: ele estava jogando CS2 (97% da placa), e a medição dá 9 a 17 fps.

- **Explorer reiniciando não foi testado**: o Relógio Mond vive pendurado no `Progman` e o `ilha` depende do
  Explorer, então derrubar o Explorer no PC dele podia quebrar os dois. O código (`TaskbarCreated`) está lá.
- Primeira release publicada em 02/11/2026, com o OK dele: **v2.1.2**. Foi publicado o zip que saiu do `-SoGerar` e foi
  testado desempacotado (o `gh release create` à mão, com as `notas.md` dele), não uma compilação nova: cada
  compilação leva outro carimbo, então o arquivo publicado tem que ser o conferido. O GitHub informa o SHA-256 do
  asset (`digest`), que é o que o atualizador exige. Repositório público desde 02/11/2026, MIT.
