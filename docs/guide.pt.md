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

**O instalador do Lamek EQ faz isso por você.** Na página «Complete a experiência» você pode marcar três programas
gratuitos de outros autores, que ele baixa dos sites oficiais:

- **Equalizer APO** (indispensável): o motor. Sem ele, o Lamek EQ abre, mas não muda o que você ouve.
- **VB-CABLE** (opcional): um alto-falante virtual de 8 canais, para o [7.1 real](#71-real) de jogos e filmes.
- **HeSuVi** (opcional): dezenas de cabeças e salas a mais para o [3D](#cabeça).

O Lamek EQ sempre se instala em uma pasta só dele: se você escolher a Área de Trabalho, ele cria ali uma pasta
«Lamek EQ». Com o instalador, siga a partir do passo 2; se você usa o ZIP ou pulou essa página, comece pelo passo 1:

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

### Desfazer e versões anteriores

Os três ícones do topo servem para voltar atrás na saída que você está ajustando:

- **Desfazer** e **Refazer** (Ctrl+Z e Ctrl+Y): qualquer mudança de um perfil, passo a passo. Também trazem de volta um perfil
  recém-excluído. Arrastar um controle conta como um só passo. Numa caixa de texto, Ctrl+Z desfaz primeiro o que foi digitado.
- **Versões anteriores**: o Lamek EQ guarda o perfil como estava antes de cada série de mudanças, também de um dia para o
  outro, e os perfis excluídos. **Ouvir** testa uma versão sem salvar nada; **Recuperar** a traz de volta, e o que você tinha
  vai para a lista. **Esquecer estas versões** apaga todas nessa saída.

O que o modo automático por app muda não conta como passo.

## 3. Corrigindo seu fone

<img src="media/en/cards/Headphones-search-dark.png" alt="Busca de fones" width="450">

Digite a marca e o modelo em **Seu fone** e escolha um resultado. Há duas fontes:

- **AutoEQ**: correções prontas a partir de medições de laboratório, para cerca de 8.800 modelos. É a opção mais
  rápida. A busca ignora maiúsculas e espaços: "hd600" encontra "HD 600".
- **squig.link**: mais de 40.000 medições de avaliadores, a maioria de IEMs. O Lamek EQ calcula uma correção em
  direção à **curva-alvo** que você escolher entre 15: sete para IEMs e earbuds (Harman IE 2019, Super 22, Crinacle
  Neutral 2023…), quatro para medições com B&K 5128 (campo difuso, Harman MoA 2025, JM-1…) e quatro para fones
  over-ear (Harman 2015, KEMAR DF, Super OE, Sennheiser HD 600). Na dúvida, fique com a que já vem escolhida. Ele
  também oferece:
  - **Tirar a média** com as medições de outros avaliadores do mesmo modelo, para depender menos de uma única unidade.
  - **Corrigir cada ouvido separadamente**, com os filtros e o nível próprios de cada lado. A opção aparece com uma
    única medição e com a correção ativada.

O interruptor da correção a ativa ou desativa sem perdê-la; **Remover** a tira do perfil.

### Laboratório

O cartão **Laboratório** (grupo Fidelidade) reúne quatro ferramentas que escutam você. Cada uma abre na própria janela
com **Abrir** e trabalha com a saída que você está ajustando. O seu perfil salvo não muda até você aplicar um
resultado, e ao fechar a janela tudo volta a soar como antes. Se você usa o 7.1 real nesse fone, desligue-o primeiro.

**Ajuste aos seus ouvidos.** Um teste de cerca de quatro minutos encontra o tom mais fraco que cada ouvido ouve e faz
dele um EQ suave para você.

1. Aplique antes a correção do seu fone. Sem ela, o teste não consegue distinguir seus ouvidos do seu fone.
2. Vá para um lugar silencioso e coloque o fone com cada lado no ouvido certo. Pressione **Ouvir uma amostra** e
   ajuste o volume do Windows para que ela soe suave, mas clara. Depois não mexa mais: se ele mudar, o teste espera
   até você voltar ao que era.
3. Pressione **Estou ouvindo** ou a barra de espaço cada vez que ouvir um tom, por mais fraco que seja. Não tente
   adivinhar: às vezes nada toca, de propósito, para conferir se o resultado é confiável.
4. No fim você vê uma curva por ouvido e a diferença entre os dois. Se algo deu errado (volume alto ou baixo demais,
   muitas respostas ao silêncio), um aviso diz como repetir o teste. **Intensidade** define quanto é aplicado e **Usar
   neste perfil** guarda o ajuste.

Uma curva quase plana é boa notícia: não há nada a compensar. No cartão você pode desligar o ajuste, mudar a
intensidade ou removê-lo; se trocar a correção do fone, repita o teste.

**Este não é um teste médico**: se algo preocupar você, procure um especialista em audição. O ajuste é privado: fica
no seu PC, nunca vai num perfil exportado e é deixado de fora do relatório de diagnóstico.

**Afinador do seu jeito.** Descobre quanto grave, voz e agudo você gosta, com a sua própria música.

1. Coloque música que você conheça bem e clique em **Começar**.
2. Em cada uma das 12 rodadas tocam duas versões, “1” e “2”, no mesmo volume. Diga qual prefere, ou que não nota diferença.
   Não se diz o que muda, para que só o seu ouvido decida.
3. No final compare **Com o seu tom** e **Como estava**. **Usar neste perfil** o coloca no modo **Do seu jeito**, onde você ainda pode
   retocá-lo à mão.

**Comparação às cegas.** Descubra de qual de dois perfis você realmente gosta mais, sem saber qual está tocando. Você
também pode comparar com **Sem efeitos** ou **Só a correção do fone**.

1. Coloque uma música que você conheça bem, escolha os dois e pressione **Começar**. O Lamek EQ iguala o volume deles,
   porque o que soa mais alto sempre parece melhor.
2. São 10 rodadas. Em cada uma eles se escondem ao acaso atrás de «1» e «2»: alterne quantas vezes quiser (teclas 1 e
   2) e, depois de ouvir os dois, diga qual prefere ou **Não noto diferença**.
3. Se houver um vencedor claro, você pode ativá-lo ali mesmo. **Sem vencedor claro** quer dizer que no chute daria
   para sair o mesmo resultado: fique com o mais simples.

**Palco 3D.** Mova um som ao redor da sua cabeça e encontre a cabeça do 3D que combina com os seus ouvidos.

- Pressione **Tocar**, arraste o alto-falante pelo círculo e feche os olhos: o som deve vir lá de fora, não de
  dentro da sua cabeça. Com **Sem 3D (comparar)** você ouve a diferença.
- **Desafio: de onde vem?** toca o som de oito direções escondidas e você aponta cada uma. Ele dá o seu erro médio e
  quantas vezes você trocou frente e trás, o que acontece muito.
- Jogue com pelo menos duas cabeças: a de menor erro e menos trocas recebe a marca **Ideal para você**. **Usar «…» no
  meu perfil** a coloca no 3D.

<table><tr>
<td><img src="media/en/lab-ear-dark.png" alt="Resultado do ajuste aos seus ouvidos"></td>
<td><img src="media/en/lab-blind-dark.png" alt="Resultado de uma comparação às cegas"></td>
<td><img src="media/en/lab-stage-dark.png" alt="Palco 3D"></td>
</tr></table>

### Soar como outro modelo

Com um fone de **squig.link**, **Como deve soar** oferece dois caminhos, e se escolhe um:

- **Curva-alvo**: uma referência neutra com mais ou menos graves. A escolha habitual.
- **Outro modelo**: procure um fone de que você goste e o Lamek EQ dá ao seu o equilíbrio tonal dele.

Cada resultado diz quanto confiar: **mesmo avaliador** que o seu, comparação confiável; **outro avaliador**, aproximado; **outro
tipo de medição**, só orientativo. Escolha o primeiro sempre que puder.

Ele só imita o equilíbrio entre graves, médios e agudos. A largura do palco, o detalhe e o conforto dependem de como cada modelo
é feito. Também não cria graves que o seu fone não consegue reproduzir. Se o modo ou os efeitos colorirem o som por cima, um
aviso diz isso e **Deixar só a correção** os desliga.

## 4. Lendo os gráficos

<img src="media/en/cards/EqGraph-dark.png" alt="Resposta do equalizador" width="900">

**Resposta do equalizador** mostra o que o seu EQ faz: a linha contínua é o total (correção, ajuste aos seus ouvidos,
modo, graves e bandas; a média dos dois ouvidos se forem diferentes), e a tracejada é só a correção do fone.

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
| **Do seu jeito** | Seu próprio equilíbrio de graves, vozes e agudos, ajustado à mão ou com o afinador do Laboratório. |
| **Personalizado** | Sem camada de modo: só os seus próprios ajustes. |

Escolher um modo também define os graves e o 3D, que você pode ajustar livremente depois.

<img src="media/en/gif/modes.gif" alt="Trocando de modo" width="600">

### Qual eu uso? Recursos parecidos

| Quero… | Use | Não é o mesmo que |
|---|---|---|
| Que meu fone soe neutro | **Seu fone** (curva-alvo) | O modo **Fidelidade**, que não corrige: só deixa de acrescentar. |
| Que soe como outro | **Seu fone** (outro modelo) | Uma curva-alvo, que é uma referência e não um modelo específico. |
| Compensar o que ouço pior | **Ajuste aos seus ouvidos** | O **afinador**, que busca o que você gosta, não o que ouve. |
| Encontrar meu tom | **Afinador** e modo **Do seu jeito** | O **Equalizador paramétrico**, para retoques finos à mão. |
| Decidir entre dois perfis | **Comparação às cegas** | O **afinador**, que cria um tom novo. |
| Mais graves | **Graves › Reforço** | A **Vibração**, para senti-los em fones que vibram. |
| Graves em fones pequenos | **Graves › Psicoacústicos** | O **Reforço**, que exige mais deles e pode distorcer. |
| Mais volume | **Nível › Volume+** | A **Compensação de loudness**, que cuida de graves e agudos em volume baixo. |
| Sem sustos à noite | **Nível › Modo noturno** | A **Proteção auditiva**, que mede e avisa. |
| Entender os diálogos | **Clareza dos diálogos** | O modo **Voz**, para podcasts e chamadas: muda todo o tom. |
| Som fora da cabeça | **Espaço › 3D** | O **Crossfeed**, que só suaviza a separação entre os ouvidos. |

**O que se atrapalharia não pode ser ligado ao mesmo tempo.** Há um só modo, um só efeito de graves, um só ajuste de nível, um só
espaço e um só destino para a correção. O que pode se somar mas convém saber (por exemplo, reforço de graves e vibração) é avisado
no próprio cartão. Um perfil antigo com dois efeitos ligados continua soando igual, com um botão para ficar com um.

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

O cartão **Graves** tem três posições: **Desligado**, **Reforço** e **Psicoacústicos**. Os dois efeitos fazem o mesmo trabalho
de duas maneiras, então se escolhe um.

- **Reforço**: aumenta os graves de verdade. Intensidade (até +15 dB) e frequência de corte (40–200 Hz). Com **Dinâmico**, ele reforça menos
  quando a música já tem bastante grave: as músicas magras ganham punch e as pesadas não embolam nem distorcem.
- **Psicoacústicos**: adiciona harmônicos dos graves profundos. O ouvido os interpreta como o próprio grave, então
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
É um ou outro: o cartão **Graves** só deixa escolher um.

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
- **Seguir o modo de som**: completa em Cinema, Jogo e Personalizado, 70 % em Música e Do seu jeito, nenhuma em Voz e Fidelidade.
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

Tudo o que muda **onde a música fica** nos fones está no cartão **Espaço**. A linha **Com o efeito agora: …** diz
quais programas estão tocando por essa saída neste momento. Tudo o que toca por ela recebe o efeito, exceto programas
em modo exclusivo ou ASIO.

No topo você escolhe uma única opção, porque elas se excluem entre si:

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
o primeiro do HeSuVi instalado). Se não houver nenhum, com **SOFA** abre a janela para escolher o arquivo e com
**HeSuVi** o cartão explica como consegui-los; enquanto isso, nada muda.

**Como conseguir arquivos HeSuVi, passo a passo:**

1. Baixe o **HeSuVi** (gratuito) em [sourceforge.net/projects/hesuvi](https://sourceforge.net/projects/hesuvi/) e
   instale-o, ou marque-o no instalador do Lamek EQ. O instalador dele só descompacta arquivos dentro da pasta do
   Equalizer APO (`config\HeSuVi`).
2. **Você não precisa abrir o HeSuVi.** Se abrir, não ative a virtualização dele: ela se somaria à do Lamek EQ e você
   ouviria o 3D duas vezes. Se ela estiver ativada, o Lamek EQ avisa no topo do painel: aperte **Desativar HeSuVi**.
   Os arquivos dele continuam disponíveis aqui.
3. Em **Cabeça**, aperte **HeSuVi** (ou **Verificar de novo**, se o cartão estava explicando como instalar): a lista
   inclui os arquivos do HeSuVi instalado; escolha um e ele já começa a tocar. (Se os seus arquivos estiverem em outro
   lugar, use **Importar HeSuVi…**.)
4. Experimente alguns: cada arquivo é um virtualizador ou uma sala diferente. Com **5.1** ou **7.1** você ouve o
   conjunto completo de alto-falantes. Para voltar, aperte **Modelo** ou **KU 100**.

Para voltar a uma cabeça integrada, escolha **Modelo** ou **KU 100**. Os arquivos SOFA e HeSuVi importados continuam
nas listas para a próxima vez.

Não sabe qual escolher? O link **Experimente: mova um som ao seu redor →** abre o Palco 3D do
[Laboratório](#laboratório), com um desafio que diz com qual cabeça você localiza melhor os sons.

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

O cartão guia você: marca os passos já feitos e explica em detalhe o atual.

1. Instale o **VB-CABLE** (grátis, [vb-audio.com/Cable](https://vb-audio.com/Cable/)), que cria um alto-falante virtual chamado
   **CABLE Input**. Você pode marcá-lo no instalador do Lamek EQ ou fazer à mão: baixe o ZIP para Windows, extraia tudo,
   clique com o botão direito em `VBCABLE_Setup_x64` → **Executar como administrador** → **Install Driver** e reinicie.
   Se depois o Windows ficar sem som, escolheu o CABLE Input como saída: escolha de novo o seu fone.
2. Coloque-o em 7.1: no painel de som do Windows (**Abrir configurações de som** no cartão), guia **Reprodução**,
   escolha **CABLE Input** → **Configurar** → **7.1 Surround** → **Avançar** até **Concluir**. No cartão, clique em
   **Verificar de novo**.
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
O cartão **Nível** tem três posições e se escolhe uma, porque Volume+ e o modo noturno puxam em direções diferentes:

- **Normal**: o nível não é alterado.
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
  máximo é moderado. Combina bem com o **Modo noturno**. No modo **Voz** fica em repouso, porque esse modo já
  traz as vozes para frente.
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

O **seletor** ao lado de **Personalizar painel** muda a visualização. Todas mostram a mesma coisa; escolha a que achar
mais confortável:

| Visualização | Para quem é |
|---|---|
| **Cockpit** | Um desenho para cada função, quase tudo em uma só tela. |
| **Cartões** | Tudo à vista, na ordem que você quiser. |
| **Por zona** | Cartões em ordem, com o que está desligado recolhido. |
| **Lista** | Quatro grupos recolhidos; você abre o que precisar. |
| **Cadeia** | O caminho do som, passo a passo. |
| **Índice** | Tudo pelo nome, com busca. |

<img src="media/en/views-dark.png" alt="As seis visualizações do painel" width="900">

Em **Configurações → Visualizações do painel** você escolhe com qual o Lamek EQ abre (a **padrão**) e quais o seletor
oferece. O que você escolhe no seletor vale até fechar o app; na próxima vez, ele abre com a padrão. Se você deixar só
uma, o seletor desaparece. Em uma instalação nova é o cockpit; uma atualização mantém a que você tinha.

A
lista mostra os quatro grupos, um por linha, com os nomes dos cartões que eles contêm: **Personalização** (modo,
equalizador, graves, agudos, loudness…), **Extras** (espectro, proteção auditiva, microfone, mixer, automação),
**Fidelidade** (seus fones, a medição deles e o laboratório) e **Efeitos** (vibração e espaço 3D). Clique num grupo
para abri-lo: você
vê só os cartões dele, em largura total e na sua ordem; **← Grupos** volta para a lista. Ao mudar para a lista ou abrir
o app, os grupos sempre começam recolhidos. Um grupo com todos os cartões ocultos não aparece.

A **cadeia** organiza o painel pelo caminho do som: **1 Fone → 2 Tom → 3 Espaço → 4 Nível**. Cada passo diz como está agora e
abre os seus cartões embaixo; um triângulo avisa que há algo para olhar, por exemplo dois ajustes que se somam. O que se mexe
menos fica recolhido em **Mais ajustes**, e as ferramentas (laboratório, analisador, mixer, microfone e automático) ficam à
parte. A cadeia tem a sua própria ordem: nela você só pode ocultar cartões, não movê-los.

O **índice** põe todas as funções numa coluna, pelo nome e na ordem da cadeia. O ponto colorido diz quais estão fazendo algo e, à
direita, o quê. Escolha uma e os ajustes dela abrem ao lado, com o gráfico que eles mudam embaixo. A **busca** também encontra o
que há dentro de cada cartão: digite “crossfeed” e Espaço aparece. **Enter** abre o primeiro e **Esc** limpa a busca. Como na
cadeia, aqui os cartões podem ser ocultados, mas não movidos.

O **cockpit** e os cartões **por zona** seguem a ordem da cadeia (Fone, Tom, Espaço, Nível) e mantêm sempre no topo
**Tocando agora**: a resposta total dos seus ajustes sobre a música que está tocando naquele momento.
**Música em tempo real** liga ou desliga as barras.

No **cockpit**, cada função é um bloco com um desenho do que ela faz com os valores atuais: colorido quando está ligada,
cinza quando não está. Clique em um e o ajuste principal aparece embaixo, com a sua chave; mover o controle deslizante
liga a função. **Mais ajustes** abre o cartão completo. Os modos de som ficam acima dos blocos, e as ferramentas, abaixo,
com um ponto colorido nas que estão ativas.

**Por zona** mostra por inteiro os cartões do que está ligado, com o desenho na parte de baixo; o que está desligado fica
em uma linha com a sua chave. Clique em um nome para ver os ajustes sem ligá-lo, e de novo para recolher. Nas duas
visualizações os cartões podem ser ocultados, mas não movidos.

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
- **Visualizações do painel**: com qual o Lamek EQ abre e quais o seletor acima do painel oferece (veja a seção 14).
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
   - **VB-CABLE** e **HeSuVi**, marcados como opcionais: para que serve cada um, com o botão para baixar.

   **Verificar de novo** repete a verificação. Você pode **Continuar** mesmo se faltar algo.
3. **Que tipo de usuário você é?**
   - **Sei o que estou fazendo**: você marca **o que usa** (fones, IEMs, fones com vibração, alto-falantes), **o que
     procura** (correção dos fones, equalizador e tom, espaço, microfone, proteção auditiva, ferramentas). **Aplicar**
     deixa visíveis só os cartões correspondentes. Depois você escolhe como ver o painel (veja abaixo) e recebe um resumo
     do que terá, grupo por grupo, e de onde mudar. Dali, **Concluir** ou **Fazer o tour**.
   - **Me guie**: você escolhe para que vai usar mais (**Música**, **Jogos**, **Filmes e séries**, **Voz e chamadas**
     ou **Um pouco de tudo**), o que está conectado e, se quiser, o modelo dos seus fones. O Lamek EQ põe o modo de som
     correspondente (Música, Jogo, Cinema, Voz ou Fidelidade) na saída que está tocando, deixa um painel curto com o
     essencial e busca o seu modelo no AutoEQ: escolha o resultado no cartão **Seu fone**. Depois você
     escolhe como ver o painel, e ele oferece o tour (**Fazer o tour** ou **Agora não**).

**Como você quer ver o painel?** Os dois caminhos passam por esta página. Cada visualização tem o seu esboço: clique na
que mais gostar e o Lamek EQ vai abrir com ela, e desative as que não quiser no seletor. Você pode mudar isso depois em
**Configurações → Visualizações do painel** (seção 14).

O **tour** escurece a janela, menos a parte que explica, e a percorre passo a passo: o cabeçalho da barra lateral
(nome, ajuda, configurações), suas saídas, o motor (Equalizer APO), os perfis, **Efeitos ativados**, os cartões,
**Personalizar painel** e o ícone da área de notificação. Use **Próximo**, **Voltar** ou **Pular o tour**; Esc o fecha
e as setas avançam ou voltam.
Enquanto dura, o Lamek EQ ocupa a tela inteira; no fim, a janela volta ao seu tamanho.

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
Se você usou o instalador, vá em **Configurações do Windows → Aplicativos** e desinstale o Lamek EQ: isso também o
desconecta do Equalizer APO. Na versão portátil, apague a pasta dele, a pasta `config\LamekEQ` dentro da do Equalizer APO
e a linha `Include:` que o Lamek EQ adicionou no final de `config\config.txt`. Suas configurações ficam em
`%APPDATA%\LamekEQ`. Equalizer APO, VB-CABLE e HeSuVi são desinstalados separadamente.

**Espaço (crossfeed ou 3D) não muda nada.**
Veja o aviso laranja no cartão Espaço: ele diz se a saída está em 5.1/7.1 (Espaço só age em estéreo), se não tem o
Equalizer APO, se os efeitos do perfil estão desligados ou se você está ajustando uma saída que não é a que está tocando.
Se não houver aviso e ainda não se ouvir nada, crie um relatório em **Configurações → Relatório de diagnóstico** e envie
com a sua dúvida: ele é salvo na área de trabalho e copiado para a área de transferência, com sua pasta de usuário
oculta. Os detalhes estão na [referência técnica](technical.pt.md).
