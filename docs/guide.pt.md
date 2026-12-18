# Guia do usuário do Lamek EQ

*Desde o primeiro lamento*

[← Voltar ao README](../README.en.md) · [Guía en español](guia.md) · [English guide](guide.md)

Um tour pelo app, cartão por cartão. As capturas de tela são geradas pelo próprio app (`tools\capture-media.ps1`), então
sempre correspondem à versão atual.

**Conteúdo**

1. [Antes de começar: Equalizer APO](#1-antes-de-começar-equalizer-apo)
2. [A janela](#2-a-janela)
3. [Corrigindo seu fone](#3-corrigindo-seu-fone)
4. [Lendo os gráficos](#4-lendo-os-gráficos)
5. [Modos de som](#5-modos-de-som)
6. [Equalizador paramétrico](#6-equalizador-paramétrico)
7. [Graves](#7-graves)
8. [Espaço: 3D e crossfeed](#8-espaço-3d-e-crossfeed)
9. [Volume: loudness, Volume+ e modo noturno](#9-volume-loudness-volume-e-modo-noturno)
10. [Balanço](#10-balanço)
11. [Voz: diálogos e microfone](#11-voz-diálogos-e-microfone)
12. [Analisador e proteção auditiva](#12-analisador-e-proteção-auditiva)
13. [Automação: perfis, modo por app, atalhos e bandeja](#13-automação)
14. [Personalizando o painel](#14-personalizando-o-painel)
15. [Temas e configurações](#15-temas-e-configurações)
16. [Solução de problemas](#16-solução-de-problemas)

---

## 1. Antes de começar: Equalizer APO

O Lamek EQ não processa o áudio sozinho: ele prepara a configuração do **Equalizer APO**, um motor gratuito que funciona
dentro do sistema de som do Windows. Por isso não há latência nem dispositivo virtual, e o seu som continua configurado
mesmo com o app fechado.

1. Baixe e instale o [Equalizer APO](https://sourceforge.net/projects/equalizerapo/).
2. No final, abre-se o **Configurator** dele. Marque as saídas em que você quer o Lamek EQ (fones, caixas de som…) e
   reinicie o computador.
   - Com fones **Bluetooth**, marque as duas entradas se houver duas (estéreo e viva-voz).
   - Se depois você adicionar outra saída, abra-o de novo pelo Lamek EQ com **Seletor de dispositivos**.
3. Abra o Lamek EQ. Na caixa **Motor de áudio** (canto inferior esquerdo), clique em **Conectar ao Equalizer APO** e
   aceite o pedido de administrador. Ele só é pedido uma vez.

Quando tudo estiver pronto, a caixa mostra **Conectado ao Equalizer APO**.

## 2. A janela

<img src="media/en/main-dark.png" alt="Janela principal" width="900">

- **À esquerda, saídas de áudio**: todas as saídas do Windows, com um resumo do perfil de cada uma. **Padrão** marca a
  saída padrão do Windows; **Sem APO** avisa que o Equalizer APO não está ativado nela (veja
  [solução de problemas](#16-solução-de-problemas)).
  **Arraste** as saídas para colocá-las na sua ordem (a bandeja segue essa ordem), dê um **clique duplo** em uma para
  torná-la a saída do Windows, e o **clique direito** oferece o mesmo num menu.
  Com **Ordenar** você as move com setas (⤒ leva uma ao topo) e **oculta** com o olho as que não usa: elas saem da
  lista, da bandeja e do atalho de próxima saída. Clique em **Concluído** no fim; «Ocultas: N» leva de volta a esse modo.
- **No topo**: a saída que você está editando, o interruptor **Efeitos ativados** (todo o processamento dessa saída de
  uma vez) e **Personalizar painel**.
- **Perfil**: cada saída pode ter vários perfis com nome. **+ Novo** cria um vazio, **Duplicar** copia o atual para
  testar variações e **Excluir** o remove. O perfil selecionado é o que você ouve. **Exportar…** o salva num arquivo
  `.lamekeq` (cópia, outro PC ou para compartilhar) e **Importar…** o adiciona à saída escolhida.
- **Cartões**: cada recurso é um cartão. Tudo se aplica na hora; não há botão de salvar.
- **Ajuda**: o botão **?** no topo abre este guia dentro do app, com sumário e pesquisa. Cada cartão também tem um
  pequeno **?** no canto, que abre diretamente a explicação daquele recurso.

## 3. Corrigindo seu fone

<img src="media/en/cards/Headphones-search-dark.png" alt="Busca de fones" width="450">

Digite a marca e o modelo em **Seu fone** e escolha um resultado. Há duas fontes:

- **AutoEQ**: correções prontas a partir de medições de laboratório, para cerca de 8.800 modelos. É a opção mais
  rápida. A busca ignora maiúsculas e espaços: "hd600" encontra "HD 600".
- **squig.link**: mais de 40.000 medições de avaliadores, a maioria de IEMs. O Lamek EQ calcula uma correção em direção
  à **curva-alvo** que você escolher (Harman IE 2019, Super 22, campo difuso 5128, Harman 2015). Ele também oferece:
  - **Tirar a média** com as medições de outros avaliadores do mesmo modelo, para depender menos de uma única unidade.
  - **Corrigir cada ouvido separadamente**, com os filtros e o nível próprios de cada lado.

O interruptor da correção a ativa ou desativa sem perdê-la; **Remover** a tira do perfil.

## 4. Lendo os gráficos

<img src="media/en/cards/EqGraph-dark.png" alt="Resposta do equalizador" width="900">

**Resposta do equalizador** mostra o que o seu EQ faz: a linha contínua é o total (correção, modo, graves e bandas), e a
tracejada é só a correção do fone.

<img src="media/en/cards/Measurement-dark.png" alt="Medição e curva-alvo" width="900">

**Medição e curva-alvo** mostra o seu fone sem nenhum ajuste (cinza), aonde ele deveria chegar (tracejado) e o resultado
com o seu EQ (cor de destaque). Abaixo aparece o desvio médio antes e depois: quanto menor, mais perto do alvo.

## 5. Modos de som

<img src="media/en/cards/Mode-dark.png" alt="Modos de som" width="900">

| Modo | Para quê |
|---|---|
| **Fidelidade** | Seu fone como a correção o deixa: sem reforço de graves, sem 3D, sem coloração. |
| **Música** | Um pouco mais de graves e de ar, e um palco suave tipo caixas de som. |
| **Cinema** | 7.1 virtual numa sala, diálogos ancorados à frente e mais claros, graves de cinema. |
| **Jogo** | 7.1 virtual amplo e quase seco para localizar sons, mais presença para passos e avisos. |
| **Voz** | Podcasts, chamadas e vídeos: sem ronco, vozes à frente, sibilância suavizada. |
| **Personalizado** | Sem camada de modo: só os seus próprios ajustes. |

Escolher um modo também define os graves e o 3D, que você pode ajustar livremente depois.

<img src="media/en/gif/modes.gif" alt="Trocando de modo" width="600">

## 6. Equalizador paramétrico

<img src="media/en/cards/ParametricEq-dark.png" alt="Equalizador paramétrico" width="450">

Suas próprias bandas, por cima da correção: **+ Adicionar banda**, escolha o tipo (sino, prateleira de graves ou
prateleira de agudos), a frequência, o ganho e o Q (largura: quanto maior, mais estreita). Cada banda tem seu próprio
interruptor. O pré-amplificador se ajusta sozinho para nunca saturar.

## 7. Graves

<table>
<tr>
<td><img src="media/en/cards/Bass-dark.png" alt="Reforço de graves"></td>
<td><img src="media/en/cards/VirtualBass-dark.png" alt="Graves psicoacústicos"></td>
</tr>
</table>

- **Reforço de graves**: intensidade (até +15 dB) e frequência de corte (40–200 Hz). Com **Dinâmico**, ele reforça menos
  quando a música já tem bastante grave: as músicas magras ganham punch e as pesadas não embolam nem distorcem.
- **Graves psicoacústicos**: adiciona harmônicos dos graves profundos. O ouvido os interpreta como o próprio grave, então
  soa mais fundo sem exigir mais do driver. Útil em volume baixo. Comece entre 30 e 60 %.

<img src="media/en/gif/bass.gif" alt="O gráfico acompanha o controle de graves" width="600">

<img src="media/en/cards/Exciter-dark.png" alt="Brilho dos agudos" width="450">

- **Brilho dos agudos**: a mesma ideia para os agudos. Adiciona harmônicos acima de **Agudos acima de** (2–8 kHz): mais
  ar e detalhe sem aumentar o chiado, como faria um EQ. Nota-se mais com fones de som escuro ou em volume baixo; comece
  com 30–40 %.

### Graves psicoacústicos, em detalhe

**O que faz.** Pega os graves abaixo de **Graves abaixo de** (80 Hz por padrão) e adiciona seus **harmônicos**: o dobro
e o triplo da sua frequência. Um bumbo em 40 Hz ganha um pouco de 80 e 120 Hz.

**Por que funciona.** O ouvido não precisa ouvir a fundamental para percebê-la: quando ouve os harmônicos, ele a
"reconstrói" (é o efeito da *fundamental ausente*). Assim, um alto-falante que não chega a 40 Hz ainda pode dar a
impressão desses 40 Hz.

**Quando você percebe.**

- Bastante com alto-falantes de notebook, fones intra-auriculares pequenos ou fones sem subgraves: aparece o grave que
  eles não conseguiam tocar.
- Pouco com fones que já têm bons subgraves (muitos IEMs e fones fechados): o grave real já está lá, e os harmônicos só
  acrescentam um pouco de presença e "rosnado". É sutil de propósito.
- Mais em volume baixo, porque o ouvido perde primeiro os graves profundos.

**Para ouvir:** coloque a intensidade em 100 % e a frequência em cerca de 100–120 Hz, escolha uma música com subgraves
(eletrônica, hip-hop) em volume baixo e ligue e desligue o cartão. Depois abaixe a gosto: de 30 a 60 % costuma bastar.

**O que não faz:** não aumenta o nível dos graves como o reforço de graves, então não satura nem faz o driver distorcer.
Os dois podem ser usados juntos.

### Vibração (fones hápticos)

<table>
<tr>
<td><img src="media/en/cards/Haptic-dark.png" alt="Vibração"></td>
<td><img src="media/en/haptic-test-dark.png" alt="Teste de vibração"></td>
</tr>
</table>

Alguns fones, como o Skullcandy Crusher, têm drivers hápticos que **vibram com os graves profundos**. O controle do
próprio fone continua valendo; o Lamek EQ controla o sinal que chega a eles.

- **Força**: quanto vibra. Só a banda de graves que move a vibração é reforçada (até cerca de +14 dB); o resto do som
  continua igual.
- **Faixa de vibração** (15–150 Hz): no gráfico você arrasta onde ela começa, o **pico** e onde termina. Vibra mais no
  pico e cada vez menos em direção às bordas; fora da faixa quase nada muda. A curva é o que o Lamek EQ realmente faz.
  Pelo teclado: as setas movem a alça escolhida (Shift para passos grandes) e Tab escolhe outra.
- **Vibração extra**: para música com poucos graves profundos. Cria-os uma oitava abaixo do grave que existe, para que o
  fone vibre também com ela.
- **Só batidas**: em 0 % todas as notas graves vibram. Quanto mais alto, mais vibra só com batidas (bumbos, tiros,
  explosões) e menos com notas graves longas. Útil para jogos e filmes de ação.
- **Seguir o modo de som**: completa em Cinema, Jogo e Personalizado, 70 % em Música, nenhuma em Voz e Fidelidade.
  Desative para manter a mesma força em todos.

**Teste de vibração**: aperte **Teste de vibração…** no cartão.

1. Use um volume normal e aperte **Tocar tom**. Enquanto ele toca, o Lamek EQ fica pausado nesse fone para que o EQ não
   influencie o teste.
2. Mova a frequência à mão, ou aperte **Varredura 15–150 Hz** (30 s).
3. Sempre que vibrar mais forte, aperte **Vibra aqui!** ou a barra de espaço.
4. O resultado mostra a faixa em que ele vibra e onde vibra mais: da marca mais baixa à mais alta, com o pico
   na mediana (pelo menos um terço de oitava para cada lado). **Usar …–… Hz** coloca isso no cartão e ativa a
   vibração.

## 8. Espaço: 3D e crossfeed

<img src="media/en/cards/Surround-dark.png" alt="Espaço" width="450">

Tudo o que muda **onde a música fica** nos fones está no cartão **Espaço**. No topo você escolhe uma única opção, porque
elas se excluem entre si:

- **Desligado**: estéreo normal, esquerda no ouvido esquerdo e direita no ouvido direito. Com fones, o som é ouvido
  "dentro da cabeça".
- **Crossfeed**: cada ouvido ouve um pouco do outro canal, levemente atrasado e sem agudos, como acontece com caixas de
  som. Não adiciona sala e deixa o centro como está. Cansa menos com gravações muito abertas (jazz e rock antigos).
  **Intensidade** define quanto passa de um lado para o outro.
- **3D**: alto-falantes virtuais à sua frente, dentro de uma sala. Tira o som de dentro da sua cabeça. Suas opções vêm
  em três grupos, nesta ordem:

### Cabeça

O 3D precisa saber como o som de cada direção chega aos seus ouvidos (a **HRTF**: como a cabeça e as orelhas filtram um
som dependendo de onde ele vem).

A cabeça é escolhida num seletor único: **Modelo · KU 100 · SOFA · HeSuVi**. Só uma fonte é usada por vez: escolher
outra substitui a anterior. Abaixo, o cartão mostra qual está em uso e só o painel da escolhida.

- **Modelo**: uma cabeça esférica calculada. Neutra e leve.
- **KU 100**: uma cabeça artificial **medida** que vem com o app (SADIE II, Universidade de York). Costuma soar mais
  natural e posicionar melhor o som à frente. Os ouvidos são diferentes: experimente as duas e fique com a que coloca os
  alto-falantes mais claramente à sua frente e fora da sua cabeça.
- **SOFA**: outra cabeça medida, de conjuntos públicos (SADIE II, HUTUBS, ARI…) ou da sua própria medição. O painel
  dela tem uma lista dos arquivos SOFA que você já importou e **Importar SOFA…** para adicionar outro. Um arquivo grande
  pode levar um minuto na primeira vez; o Lamek EQ guarda uma cópia compacta que depois carrega na hora.
- **HeSuVi**: um arquivo HRIR do **HeSuVi** (um WAV de 7 ou 14 canais). Não é só uma cabeça: traz um conjunto completo
  de alto-falantes 7.1 **com a sua sala**, capturado de outro virtualizador, medido numa sala real ou medido na sua
  própria cabeça (por exemplo com o Impulcifer). O painel dele lista os arquivos HeSuVi que você importou e os de um
  HeSuVi instalado, com **Importar HeSuVi…** para adicionar outro, e uma nota lembra que o arquivo traz os próprios
  alto-falantes e a própria sala: por isso a largura do palco e a sala do Lamek EQ ficam ocultas. O Lamek EQ não inclui
  arquivos HeSuVi (muitos são capturas de produtos comerciais): use os seus. Eles são copiados para a pasta de
  configurações, então o original pode ser apagado.

Ao escolher **SOFA** ou **HeSuVi**, é usado o último arquivo que você importou (no HeSuVi, se você não importou nenhum,
o primeiro do HeSuVi instalado); se não houver nenhum, abre a janela para escolher o arquivo, e cancelar não muda nada.

**Como conseguir arquivos HeSuVi, passo a passo:**

1. Baixe o **HeSuVi** (gratuito) em [sourceforge.net/projects/hesuvi](https://sourceforge.net/projects/hesuvi/) e
   instale-o. O instalador só descompacta arquivos dentro da pasta do Equalizer APO (`config\HeSuVi`).
2. **Você não precisa abrir o HeSuVi.** Se abrir, não ative a virtualização dele: ela se somaria à do Lamek EQ e você
   ouviria o 3D duas vezes. Se o Equalizer APO tiver ajustes de outro programa, o Lamek EQ avisa no seu painel do
   Equalizer APO.
3. Feche e abra de novo o Lamek EQ. Em **Cabeça**, aperte **HeSuVi**: a lista inclui os arquivos do HeSuVi instalado;
   escolha um e ele já começa a tocar. (Se os seus arquivos estiverem em outro lugar, use **Importar HeSuVi…**.)
4. Experimente alguns: cada arquivo é um virtualizador ou uma sala diferente. Com **5.1** ou **7.1** você ouve o
   conjunto completo de alto-falantes. Para voltar, aperte **Modelo** ou **KU 100**.

Para voltar a uma cabeça integrada, escolha **Modelo** ou **KU 100**. Os arquivos SOFA e HeSuVi importados continuam
nas listas para a próxima vez.

### Alto-falantes virtuais

- **Estéreo** usa só os dois alto-falantes da frente.
- **5.1** adiciona um **central** (vozes) e duas **traseiras** (ambiente), extraídos do próprio estéreo.
- **7.1** separa as traseiras em pares **laterais** (±90°) e **posteriores** (±145°) para envolver um pouco mais.
- **Canal central** e **Canais traseiros** definem o volume das vozes e do ambiente.

A música estéreo tem só dois canais: o 5.1 e o 7.1 os distribuem por mais alto-falantes, mas não conseguem inventar
informação, e é por isso que o 5.1 e o 7.1 diferem pouco; mas o 7.1 não custa nada a mais, então Cinema e Jogo o usam
por padrão (e um 7.1 que você escolher em outro modo também é mantido).

### Palco e sala

- **Largura do palco** abre ou fecha os alto-falantes da frente (de ±20° a ±45°).
- **Tipo de sala**: **Estúdio** (pequena e seca, alto-falantes a 1,4 m), **Sala de estar** (alto-falantes a 1,8 m) ou
  **Cinema** (grande, alto-falantes a 4 m, reverberação longa).
- **Sala** define quanta reflexão e reverberação você ouve. As reflexões não levam graves, então os graves não embolam
  nem ficam magros.

Em todos os casos, o Lamek EQ compensa o timbre (o 3D adiciona espaço sem mudar o equilíbrio entre graves e agudos) e
iguala o nível, para que soe tão alto com o efeito quanto sem ele.

### 7.1 real

Com música estéreo, o 5.1 e o 7.1 virtuais distribuem dois canais entre mais alto-falantes. Mas muitos **jogos e
filmes** têm som **5.1 ou 7.1 de verdade**, cada efeito no seu canal. Para aproveitar:

1. Instale o **VB-CABLE** (grátis, [vb-audio.com/Cable](https://vb-audio.com/Cable/)) e reinicie. Ele cria um
   alto-falante virtual chamado **CABLE Input**.
2. Coloque-o em 7.1: no painel de som do Windows (**Abrir configurações de som** no cartão), escolha **CABLE Input** →
   **Configurar** → **7.1 Surround** → **Avançar** até **Concluir**.
3. No cartão **Espaço** do seu fone, em 3D, ative **7.1 real com este fone**.

O Lamek EQ torna o **CABLE Input** a saída do Windows, então os jogos veem um sistema 7.1 e enviam seus 8 canais. O
Lamek EQ coloca cada canal no seu alto-falante virtual, com a cabeça e a sala escolhidas (também um arquivo HeSuVi), e
o envia para o seu fone, onde equalizador, graves, vibração… continuam valendo.

- Quando chega estéreo (música), você ouve o 3D de sempre com seu 5.1 ou 7.1 virtual; quando chega surround de
  verdade, ele muda sozinho. O status do cartão mostra o que está chegando.
- O volume do Windows (teclas, área de notificação) continua funcionando: o Lamek EQ o repassa ao seu fone, então
  soa tão alto quanto sem o 7.1 real e a loudness continua agindo.
- Adiciona cerca de 80 ms de atraso: imperceptível em filmes e aceitável na maioria dos jogos.
- **Precisa do Lamek EQ aberto.** Ao desligar ou fechar o app, a saída do Windows volta para o fone; se o app fechasse
  de repente, abri-lo de novo resolve. Escolher outra saída manualmente desliga o 7.1 real.

Enquanto o 7.1 real toca no fone que você está ajustando, o cartão oculta o que não conta: somem a escolha **Desligado /
Crossfeed / 3D** e o crossfeed, e uma nota explica que a ponte sempre faz o 3D com a cabeça, a largura e a sala abaixo.
**Alto-falantes virtuais** continua visível, com uma nota: com o 7.1 real, só se aplica ao som estéreo que chega pelo
cabo (música); jogos e filmes em 7.1 usam os canais reais deles.

## 9. Volume: loudness, Volume+ e modo noturno

<table>
<tr>
<td><img src="media/en/cards/Loudness-dark.png" alt="Compensação de loudness"></td>
<td><img src="media/en/cards/Boost-dark.png" alt="Volume+"></td>
<td><img src="media/en/cards/Night-dark.png" alt="Modo noturno"></td>
</tr>
</table>

- **Compensação de loudness**: em volume baixo o ouvido escuta menos graves e agudos. O Lamek EQ acompanha o volume do
  Windows e os mantém. **Neutro com o volume do Windows em** é o volume em que nada muda (o seu volume de costume);
  **Usar o volume atual** pega o volume que você está usando agora.
- **Volume+**: até +12 dB acima dos 100 % do Windows, com um limitador para nunca distorcer.
- **Modo noturno**: iguala o volume. Explosões mais baixas, diálogos mais altos: para filmes de madrugada.

## 10. Balanço

<img src="media/en/cards/Balance-dark.png" alt="Balanço" width="450">

Para fones com um lado mais alto que o outro, ou se os seus ouvidos não ouvem igual. Ele abaixa o outro lado e nunca
aumenta nada, então não tem como saturar.

## 11. Voz: diálogos e microfone

<table>
<tr>
<td><img src="media/en/cards/Dialogue-dark.png" alt="Clareza dos diálogos"></td>
<td><img src="media/en/cards/Microphone-dark.png" alt="Microfone"></td>
</tr>
</table>

- **Clareza dos diálogos**: em filmes e séries, os diálogos ficam no centro. Este cartão realça a banda da voz no centro
  e a reduz um pouco no ambiente. Realçar o centro também estreita um pouco a imagem estéreo nessa banda, por isso o
  máximo é moderado. Combina bem com o **Modo noturno**.
- **Microfone**: processa o seu microfone para todos os programas que gravam a partir dele (Discord, Teams, OBS…).
  1. Escolha o microfone e ative o cartão.
  2. Se aparecer o aviso de que o Equalizer APO não está ativado nesse microfone, clique em **Abrir seletor**, marque o
     microfone na aba de dispositivos de captura e reinicie.
  3. Ajuste:
     - **Corte de graves**: remove ronco, batidas na mesa e estalos.
     - **Clareza da voz**: menos som "de caixa", mais presença.
     - **Noise gate**: silencia o fundo entre as palavras; aumente se o ventilador ou o teclado estiverem sendo ouvidos.
     - **Ganho**: para microfones baixos. Um limitador impede que ele sature.

## 12. Analisador e proteção auditiva

<img src="media/en/cards/Analyzer-dark.png" alt="Analisador de espectro" width="900">

**Analisador de espectro**: mostra o que a saída padrão está tocando agora, em bandas de 1/6 de oitava, com uma marca do
pico recente. Só escuta enquanto a janela está aberta e não adiciona nada ao som.

<img src="media/en/cards/Hearing-dark.png" alt="Proteção auditiva" width="450">

**Proteção auditiva**: estima o volume em que você escuta e soma ao longo da semana, seguindo a orientação da OMS para
uma escuta segura: 80 dB(A) por 40 horas por semana equivalem a 100 %; cada 3 dB a mais reduz o tempo pela metade.

- **Seu fone a 100 % do volume**: o nível que ele atinge com um sinal no máximo. Se não souber, deixe 100 dB; análises
  com medições costumam informar esse valor (ou a sensibilidade em dB/mW). Quanto mais próximo, melhor a estimativa.
- **Avisar ao chegar a 100 %** mostra uma notificação perto do relógio, no máximo uma vez por dia.
- Funciona em segundo plano mesmo com a janela fechada. Se não quiser, desative-o. Só são guardados os níveis diários,
  nunca áudio; **Limpar histórico** os apaga.

É uma **estimativa**, não uma medição médica: uma forma de perceber quando você escuta alto demais ou por tempo demais.

## 13. Automação

- **Perfis por dispositivo**: cada saída lembra o seu perfil. Troque dos fones para as caixas de som e cada um soa com
  os seus próprios ajustes, **mesmo com o Lamek EQ fechado**.

<table>
<tr>
<td><img src="media/en/cards/AutoSwitch-dark.png" alt="Modo automático por app"></td>
<td><img src="media/en/cards/Hotkeys-dark.png" alt="Atalhos de teclado"></td>
</tr>
</table>

- **Modo automático por app**: adicione regras programa → modo, por exemplo `cs2` → Jogo ou `spotify` → Música.
  - O programa em primeiro plano tem prioridade; se não houver, vale o que está tocando.
  - Quando ele é fechado, o seu modo anterior volta.
  - Se você mudar o modo à mão, a sua escolha é respeitada.
- **Atalhos de teclado**: funcionam em qualquer lugar, mesmo com a janela fechada.
  - Padrões: Ctrl+Alt+E (efeitos), M (modo), P (perfil) e O (saída).
  - Para mudar um, clique na caixa dele e digite a combinação.
- **Área de notificação** (perto do relógio), com o clique direito para:
  - trocar a saída padrão do Windows;
  - trocar o perfil;
  - trocar o modo de escuta;
  - ativar ou desativar os efeitos;
  - silenciar um app que esteja tocando.

  Em **Configurações → Menu da área de notificação** você escolhe quais seções aparecem (Abrir, Configurações e Sair
  estão sempre lá) e, com **Compacto**, cada lista vira um submenu que já mostra a escolha atual («Perfil · Jogos ›»).
- **Mixer** (cartão): volume e silenciar para cada programa que toca na saída padrão, com o seu ícone. É o mesmo volume
  por app do mixer do próprio Windows, à mão no Lamek EQ.

## 14. Personalizando o painel

<img src="media/en/gif/customize.gif" alt="Personalizando o painel" width="700">

Clique em **Personalizar painel**. Cada cartão mostra setas para movê-lo, um botão para alternar entre largura total e
meia coluna, e outro para ocultá-lo. **Restaurar layout** volta à ordem original e **Pronto** termina.

Os dois ícones ao lado de **Personalizar painel** mudam a vista: **cartões** (livres, lado a lado) ou **lista**. A
lista mostra os quatro grupos, um por linha, com os nomes dos cartões que eles contêm: **Personalização** (modo,
equalizador, graves, agudos, loudness…), **Extras** (espectro, proteção auditiva, microfone, mixer, automação),
**Fidelidade** (seus fones e a medição deles) e **Efeitos** (vibração e espaço 3D). Clique num grupo para abri-lo: você
vê só os cartões dele, em largura total e na sua ordem; **← Grupos** volta para a lista. Ao mudar para a lista ou abrir
o app, os grupos sempre começam recolhidos: o Lamek EQ só lembra a vista escolhida. Um grupo com todos os cartões
ocultos não aparece.

## 15. Temas e configurações

<img src="media/en/settings-dark.png" alt="Configurações" width="420">

A engrenagem ao lado do nome do app abre as **Configurações**:

- **Idioma**: inglês, espanhol, francês, alemão, italiano ou português (Brasil).
- **Tema**:
  - **Como o Windows** (padrão): claro se o Windows estiver no modo claro e preto puro (OLED) se estiver escuro,
    inclusive quando ele muda com o app aberto.
  - **Escuro** ou **Claro**.
  - **Preto puro (OLED)**: economiza energia e evita brilho em telas OLED.
- **Cor de destaque**: sete cores ou a **Cor de destaque do Windows** (o círculo com o ícone de tela).
- Iniciar com o Windows, e manter o Lamek EQ perto do relógio quando a janela é fechada.

<img src="media/en/themes.png" alt="Temas" width="900">

**Atualizações.** O Lamek EQ pergunta ao GitHub ao iniciar e a cada 12 horas se há uma versão nova (nada seu é enviado;
dá para desligar em **Configurações → Atualizações**, onde também há **Procurar agora**). Se houver, aparece um aviso no
topo do painel: **Atualizar agora** baixa o instalador, confere que é exatamente o publicado, pede permissão ao Windows,
instala com as suas mesmas opções e o Lamek EQ abre de novo. Seus perfis e ajustes não são mexidos. **Agora não** para
de avisar sobre essa versão. Com a versão ZIP (sem instalar), o botão é **Baixar** e abre a página da versão.

### Assistente inicial e tour

Na primeira vez que você abre o Lamek EQ depois de instalá-lo (ainda sem configurações salvas), abre o **assistente
inicial**. Se você atualizar de uma versão anterior, ele não aparece sozinho, mas você pode abri-lo quando quiser.

1. **Oi, eu sou o Lamek.** O Lamek se apresenta; aperte **Começar**.
2. **Seu equipamento**: ele verifica o que é preciso para o som ser ouvido, cada item com o seu botão para corrigir:
   - **Equalizer APO** instalado (**Baixar o Equalizer APO**).
   - **Conexão com o Lamek EQ** (**Conectar ao Equalizer APO**; uma vez só, o Windows pede permissão).
   - **Saída tocando**: precisa ter o Equalizer APO ativado (**Abrir seletor**, marque-a e reinicie).
   - **Formato estéreo**: o crossfeed e o 3D só funcionam em estéreo (**Abrir configurações de som**).
   - **Plugin Lamek EQ DSP**: sem ele, graves dinâmicos, Volume+, modo noturno e vibração não têm efeito.

   **Verificar de novo** repete a verificação. Você pode **Continuar** mesmo se faltar algo.
3. **Que tipo de usuário você é?**
   - **Sei o que estou fazendo**: você marca **o que usa** (fones, IEMs, fones com vibração, alto-falantes), **o que
     procura** (correção dos fones, equalizador e tom, espaço, microfone, proteção auditiva, ferramentas) e a **vista**
     (cartões ou lista por grupos). **Aplicar** deixa visíveis só os cartões correspondentes e mostra um resumo do que
     você terá, grupo por grupo, e de onde mudar. Dali, **Concluir** ou **Fazer o tour**.
   - **Me guie**: você escolhe para que vai usar mais (**Música**, **Jogos**, **Filmes e séries**, **Voz e chamadas**
     ou **Um pouco de tudo**), o que está conectado e, se quiser, o modelo dos seus fones. O Lamek EQ põe o modo de som
     correspondente (Música, Jogo, Cinema, Voz ou Fidelidade) na saída que está tocando, deixa um painel curto com o
     essencial e busca o seu modelo no AutoEQ: escolha o resultado no cartão **Seu fone**. Depois oferece o tour
     (**Fazer o tour** ou **Agora não**).

O **tour** escurece a janela, menos a parte que explica, e a percorre passo a passo: o cabeçalho da barra lateral
(nome, ajuda, configurações), suas saídas, o motor (Equalizer APO), os perfis, **Efeitos ativados**, os cartões,
**Personalizar painel** e o ícone da área de notificação. Use **Próximo**, **Voltar** ou **Pular o tour**; Esc o fecha
e as setas avançam ou voltam.

Suas escolhas só definem o ponto de partida: os cartões ocultos continuam em **Personalizar painel** e tudo pode ser
mudado depois. Fechar o assistente ou apertar **Pular o assistente** conta como concluído, e ele não volta sozinho. Para
repeti-lo: **Configurações → Assistente inicial → Abrir o assistente**.

## 16. Solução de problemas

**Não ouço nenhuma mudança.**
- Verifique se a saída não tem a etiqueta **Sem APO**. Se tiver, clique em **Seletor de dispositivos**, marque essa saída
  e reinicie.
- Verifique se **Efeitos ativados** está ligado e se o perfil não está vazio. O modo **Fidelidade** sem correção não
  muda nada, de propósito.

**Meu fone Bluetooth não tem efeitos.**
No Configurator do Equalizer APO, marque as duas entradas do dispositivo (estéreo e viva-voz) e reinicie.

**"O plugin Lamek EQ DSP não está junto do app".**
O Volume+, o modo noturno, os graves dinâmicos e psicoacústicos, o brilho dos agudos e o microfone usam um pequeno plugin que vem com o app (`LamekEQDsp.dll`).
Se ele estiver faltando, copie de novo a pasta inteira do app.

**A janela fica em branco.**
O Lamek EQ já desenha por software para evitar isso. Se ainda acontecer, relate o problema informando o modelo da sua
placa de vídeo.

**Desinstalando tudo.**
Apague a pasta `config\LamekEQ` dentro da pasta do Equalizer APO e a linha `Include:` que o Lamek EQ adicionou no
final de `config\config.txt`. Suas configurações ficam em `%APPDATA%\LamekEQ`.

**Espaço (crossfeed ou 3D) não muda nada.**
Veja o aviso laranja no cartão Espaço: ele diz se a saída está em 5.1/7.1 (Espaço só age em estéreo), se não tem o
Equalizer APO, se os efeitos do perfil estão desligados ou se você está ajustando uma saída que não é a que está tocando.
Se não houver aviso e ainda não se ouvir nada, crie um relatório em **Configurações → Relatório de diagnóstico** e envie
com a sua dúvida: ele é salvo na área de trabalho e copiado para a área de transferência, com sua pasta de usuário
oculta. Os detalhes estão na [referência técnica](technical.pt.md).
