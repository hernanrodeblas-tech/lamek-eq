# Referência técnica do Lamek EQ

[Guia do usuário](guide.pt.md) · [English version](technical.md) · [Versión en español](tecnico.md)

Esta referência explica o que o Lamek EQ faz por dentro, o que ele precisa do seu PC e como funciona cada controle. É
mais técnica que o [guia do usuário](guide.pt.md): se você quer um tour passo a passo com capturas de tela, comece pelo
guia. Tudo aqui vem do código-fonte da versão atual; os nomes dos controles são os rótulos do app em português.

**Conteúdo**

1. [O que é o Lamek EQ e como funciona](#1-o-que-é-o-lamek-eq-e-como-funciona)
2. [O que ele precisa de você](#2-o-que-ele-precisa-de-você)
3. [A cadeia de processamento](#3-a-cadeia-de-processamento)
4. [Recursos, cartão por cartão](#4-recursos-cartão-por-cartão)
5. [Perfis e dispositivos](#5-perfis-e-dispositivos)
6. [Arquivos, configurações e dados](#6-arquivos-configurações-e-dados)
7. [Bandeja, iniciar com o Windows, aparência e atualizações](#7-bandeja-iniciar-com-o-windows-aparência-e-atualizações)
8. [Diagnóstico e solução de problemas](#8-diagnóstico-e-solução-de-problemas)
9. [Desinstalação](#9-desinstalação)

---

## 1. O que é o Lamek EQ e como funciona

O Lamek EQ é uma interface e um gerador de configuração para o **Equalizer APO**, um motor de áudio gratuito que se
instala como efeito de áudio (APO) dentro do motor de áudio do Windows, saída por saída. O Lamek EQ não fica no caminho
do áudio: ele transforma os seus ajustes num arquivo de texto na sintaxe do Equalizer APO, e o Equalizer APO o aplica a
tudo o que toca em cada saída.

### Arquitetura

| Parte | O que faz |
|---|---|
| `LamekEQ.exe` (app WPF, .NET 8) | Mostra os ajustes, salva-os e escreve a configuração do Equalizer APO. |
| Equalizer APO | Aplica filtros, convoluções e o plugin dentro do motor de áudio do Windows, por saída. |
| `lamekeq.txt` | O arquivo que o Lamek EQ gera, incluído a partir do `config.txt` do Equalizer APO. Uma seção `Device:` por saída. |
| Respostas ao impulso `dev-*` | Arquivos WAV usados pelo 3D, gerados pelo Lamek EQ para cada saída e cada taxa de amostragem suportada. |
| `LamekEQDsp.dll` | O plugin VST 2 próprio do Lamek EQ, escrito em C, que o Equalizer APO carrega para os efeitos dinâmicos e o limitador. |

Sempre que você muda algo, o app espera 450 ms sem novas mudanças, salva `settings.json` e reescreve `lamekeq.txt` de
forma atômica (arquivo temporário e depois renomeação). O status do app mostra «Aplicado» com o horário. As respostas ao
impulso do 3D só são regeneradas quando mudam os ajustes de 3D daquela saída; as mudanças de EQ são imediatas.

### O que o próprio app processa

O Lamek EQ só lida com áudio em três casos, e nenhum deles muda o que você ouve, exceto o último:

- **Analisador de espectro e proteção auditiva**: escutam uma cópia da mixagem da saída padrão por meio da captura
  *loopback* do WASAPI. Nada é adicionado ao som.
- **Teste de vibração**: toca um tom senoidal no fone escolhido.
- **7.1 real**: captura o que o Windows envia ao VB-CABLE, renderiza em 3D e toca no seu fone. É o único caso em que o
  app fica no caminho do áudio.

### O que continua funcionando com o app fechado

Tudo o que está escrito em `lamekeq.txt` é aplicado pelo Equalizer APO mesmo quando o Lamek EQ não está aberto: correção
do fone, bandas, modos, graves, efeitos do plugin, loudness, diálogos, crossfeed, 3D, balanço e microfone.

Estes precisam do app aberto (na bandeja já basta): 7.1 real, o analisador, a proteção auditiva, o modo automático por
app, os atalhos de teclado, o menu da bandeja, o mixer e a procura de atualizações. Ao sair, se o 7.1 real estava
ligado, a saída do Windows volta para o seu fone e os ajustes de 3D dele são escritos de novo em `lamekeq.txt`.

---

## 2. O que ele precisa de você

### Equalizer APO instalado e ativado em cada saída

O Lamek EQ encontra o Equalizer APO no registro, em `HKLM\SOFTWARE\EqualizerAPO` (valores `InstallPath` e
`ConfigPath`). Se eles não existirem, tenta `C:\Program Files\EqualizerAPO` e a pasta `config` dele.

Instalar o Equalizer APO não basta: ele precisa ser ativado em cada saída com o **Seletor de dispositivos** dele
(`DeviceSelector.exe` desde o Equalizer APO 1.4, `Configurator.exe` antes disso) e o PC reiniciado. O botão
**Seletor de dispositivos** do app o abre com direitos de administrador; quando ele fecha, o app se reconecta à lista
de dispositivos do Windows e lê tudo de novo.

Para saber se uma saída tem o Equalizer APO, o app lê os efeitos registrados do dispositivo em
`HKLM\SOFTWARE\Microsoft\Windows\CurrentVersion\MMDevices\Audio\Render\{GUID}\FxProperties` e verifica se algum deles é
uma classe COM servida pelo `EqualizerAPO.dll`. Se não for, a saída recebe a etiqueta **Sem APO** e aparece um aviso com
o botão **Abrir seletor**. Para microfones, é verificado o ramo `Capture`.

O guia explica isso passo a passo em [Antes de começar: Equalizer APO](guide.pt.md#1-antes-de-começar-equalizer-apo).

### A conexão única com o Equalizer APO

Na primeira vez, o botão **Conectar ao Equalizer APO** faz duas coisas:

1. Acrescenta ao `config\config.txt` uma linha de comentário e a linha `Include: <config folder>\LamekEQ\lamekeq.txt`.
   Se o `config.txt` ainda for a configuração de demonstração que o Equalizer APO instala (pré-amplificador de −6 dB,
   `Include: example.txt` e um `GraphicEQ` plano), ele é salvo como `config.txt.antes-de-lamekeq` e substituído. Se
   tiver ajustes seus, eles são mantidos e só o include é adicionado.
2. Dá ao usuário atual direitos de modificação na pasta `config\LamekEQ`, e só nela. Como ela fica dentro de
   `Program Files`, isso normalmente exige um pedido do UAC: o app se reinicia elevado com
   `--setup-apo <config folder> <user SID>`.

A conexão é considerada pronta quando o `config.txt` inclui o arquivo, não sobra nenhum include do nome anterior do app
(OpenAural) e a pasta tem permissão de escrita. Se o `config.txt` tiver outras linhas ativas, o status diz que esses
ajustes se somam ao Lamek EQ em todos os dispositivos.

### Formato da saída

- **Espaço (crossfeed e 3D) e Clareza dos diálogos** só agem quando a saída leva **2 canais**: todas as linhas deles
  ficam dentro de `If: ... inputChannelCount == 2`. Uma saída configurada como 5.1 ou 7.1 no Windows não recebe esses
  efeitos.
- **Taxas de amostragem**: o 3D tem respostas ao impulso para 44.1, 48, 88.2, 96, 176.4 e 192 kHz. Em qualquer outra
  taxa, o bloco do 3D não é aplicado. O crossfeed tem coeficientes exatos para 32, 44.1, 48, 88.2, 96, 176.4, 192, 352.8
  e 384 kHz; nas outras taxas, usa os de 48 kHz. Todos os demais filtros e o plugin funcionam em qualquer taxa.
- **Modo compartilhado**: o Equalizer APO trabalha dentro do motor de áudio compartilhado do Windows. Programas que abrem
  a saída em modo exclusivo ou via ASIO passam por fora dele e, portanto, também do Lamek EQ.

### O plugin DSP

Volume+, Modo noturno, graves dinâmicos, graves psicoacústicos, Brilho dos agudos, Vibração e o gate e o ganho do
microfone precisam do `LamekEQDsp.dll` junto do `LamekEQ.exe`. Se ele estiver faltando, esses cartões mostram «O plugin
Lamek EQ DSP (LamekEQDsp.dll) não está junto do app, então isto não tem efeito», a linha `VSTPlugin` não é escrita e os
graves dinâmicos passam a funcionar como a prateleira fixa.

### VB-CABLE, só para o 7.1 real

O 7.1 real precisa do VB-CABLE (gratuito, da VB-Audio). O app procura uma saída cujo nome comece com "CABLE Input" e
contenha "VB-Audio", e exige que o Windows a mixe com 6 canais ou mais: ela precisa estar em 7.1 nas configurações de
som. O instalador do Lamek EQ pode baixá-lo e instalá-lo do site oficial se você marcar a opção.

### Volume do Windows e sensibilidade do fone

A proteção auditiva estima o nível no ouvido a partir do sinal digital, do volume do Windows daquela saída e de quão
alto o seu fone toca um sinal em escala cheia com 100 % de volume. Se esse último valor estiver errado, a estimativa
também estará; o padrão é 100 dB SPL.

### Internet

Usada só para buscar e baixar correções (AutoEQ e squig.link) e para procurar atualizações no GitHub. Todo o resto
funciona offline. Detalhes em [Privacidade](#privacidade).

---

## 3. A cadeia de processamento

Para cada saída com um perfil ativo e os efeitos ligados, `lamekeq.txt` tem uma seção que começa com `Device:` e o GUID
do dispositivo (em minúsculas e maiúsculas). O Equalizer APO executa as linhas em ordem, então esta é a ordem real de
processamento:

| Etapa | O quê | Onde |
|---|---|---|
| 1 | `Preamp`: pré-amplificador automático anti-saturação | Equalizer APO |
| 2 | Correção do fone (AutoEQ ou squig.link), por ouvido quando é por ouvido, com o ganho de cada canal (balanço) | Equalizer APO |
| 3 | Suas bandas paramétricas | Equalizer APO |
| 4 | EQ do modo de som | Equalizer APO |
| 5 | Prateleira de graves fixa (quando os graves não são dinâmicos) | Equalizer APO |
| 6 | `LoudnessCorrection`: compensação de loudness | Equalizer APO |
| 7 | Clareza dos diálogos (mid/side, só estéreo) | Equalizer APO |
| 8 | Crossfeed (mid/side, só estéreo) ou 3D (convolução mid/side, só estéreo e taxas suportadas) | Equalizer APO |
| 9 | Plugin: gate, graves psicoacústicos, graves dinâmicos, vibração, brilho dos agudos, modo noturno e Volume+, limitador | `LamekEQDsp.dll` |

Depois de todas as saídas vem a seção do microfone, se estiver ativado, e no final `Device: all`, para que o que vier
depois no `config.txt` volte a se aplicar a todos os dispositivos.

### Exemplo simplificado

Uma saída com uma correção AutoEQ, modo Música, 3D e o plugin. Os valores do pré-amplificador e dos filtros de correção
são exemplos; as linhas do modo Música e dos graves são o que esse modo gera.

```
# Generado por Lamek EQ. No lo edites a mano: se sobrescribe al guardar.

# Headphones — Profile 1
Device: {ed4e4670-82a2-4d0f-8f35-52d6d1c7b925}; {ED4E4670-82A2-4D0F-8F35-52D6D1C7B925}
Preamp: -7.4 dB
# AutoEQ: Sennheiser HD 600 (oratory1990)
Filter: ON LSC Fc 105 Hz Gain 6.5 dB Q 0.7
Filter: ON PK Fc 2400 Hz Gain -2.8 dB Q 2.1
Filter: ON HSC Fc 9000 Hz Gain 1 dB Q 0.7
Filter: ON LSC Fc 100 Hz Gain 3 dB Q 0.707
# Envolvente 3D: virtualizador binaural en dominio mid/side (solo salidas estéreo)
If: sampleRate == 44100 and inputChannelCount == 2
Copy: L=L+R
Copy: R=L+-2*R
Channel: L
Convolution: dev-52d6d1c7b925/mid_44100.wav
Channel: R
Convolution: dev-52d6d1c7b925/side_44100.wav
Channel: all
Copy: L=L+R
Copy: R=L+-2*R
ElseIf: sampleRate == 48000 and inputChannelCount == 2
# ... the same block with mid_48000.wav and side_48000.wav, and so on up to 192000 ...
EndIf:
# Plugin Lamek EQ DSP (...) con limitador (techo −1 dBFS)
VSTPlugin: Library "C:\Program Files\EqualizerAPO\config\LamekEQ\LamekEQDsp-0123456789ab.dll" ChunkData "Qm9vc3Q9..."

# Restaurar: lo que venga después en config.txt vuelve a aplicarse a todos los dispositivos
Device: all
```

Os comentários que o app escreve no arquivo estão em espanhol. Como lê-lo:

1. `Preamp` é o pré-amplificador automático (veja abaixo).
2. As linhas `Filter:` são biquads de segunda ordem: `PK` sino, `LSC` prateleira de graves, `HSC` prateleira de agudos,
   com frequência, ganho e Q. Primeiro a correção, depois as suas bandas, depois o modo (aqui o `HSC` de 9 kHz do
   Música) e por último a prateleira de graves.
3. O bloco do 3D converte L/R em mid/side com `Copy` (L vira L+R e R vira L−R), faz a convolução de cada sinal com a
   sua resposta ao impulso e volta para L/R. Há um `If`/`ElseIf` por taxa de amostragem; sem `Else`, qualquer outra
   taxa ou número de canais não recebe nada.
4. `VSTPlugin` carrega a cópia do plugin e passa os ajustes dele em `ChunkData`: um texto como
   `Boost=0.500;Night=0.000;Bass=...` codificado em base64, cada valor entre 0 e 1.

### O pré-amplificador automático

O Lamek EQ calcula o `Preamp` para que a cadeia nunca sature, o que quer que você adicione. Numa grade de 48 pontos por
oitava de 20 Hz a 20 kHz, ele encontra o maior ganho de:

- o EQ completo de cada ouvido (correção, bandas, modo, prateleira de graves e ganho do canal), calculado a 48 kHz;
- mais o ganho do 3D, tomado como 2·max(|Mid|, |Side|) e com média de potência em ±1/12 de oitava, para não seguir os
  picos estreitos das reflexões;
- mais o reforço da Clareza dos diálogos na banda da voz.

O resultado é `Preamp = −(max(0, peak) + 0.3 dB + harmonics)`, em que «harmônicos» reserva 3 dB × intensidade dos
graves psicoacústicos mais 2 dB × intensidade do brilho dos agudos. É arredondado a 0.1 dB. Um perfil também pode levar
um ganho extra (`extraPreampDb`, só valores negativos contam) que não tem controle na janela. A linha `Preamp:` do
arquivo do AutoEQ não é usada: o Lamek EQ só pega os filtros dele.

O pré-amplificador também é passado ao plugin (parâmetro `Pre`, até 30 dB), para que os detectores de nível dele
avaliem o nível original da faixa e não o atenuado.

---

## 4. Recursos, cartão por cartão

Na vista de lista, o app agrupa os cartões em **Personalização**, **Extras**, **Fidelidade** e **Efeitos**. Aqui eles
são descritos nesta ordem: Personalização, Fidelidade, Efeitos e Extras.

**Grupo Personalização**

### Modo de som

Um modo é uma camada de EQ (a voz do modo) aplicada enquanto ele está ativo, mais valores de graves e de 3D que são
copiados para o perfil quando você o escolhe e que você ainda pode ajustar.

| Modo | EQ do modo | Graves ao escolher | 3D ao escolher |
|---|---|---|---|
| Fidelidade | nenhum | desligado | desligado |
| Música | HSC 9 kHz +1 dB Q 0.7 | +3 dB, 100 Hz | estéreo, largura 35 %, sala 15 % |
| Cinema | PK 300 Hz −1 dB Q 0.8; PK 2.5 kHz +2 dB Q 1 | +6 dB, 80 Hz | 7.1, largura 65 %, sala 45 %, central 75 %, traseiras 65 % |
| Jogo | LSC 120 Hz −2.5 dB Q 0.7; PK 3.2 kHz +3 dB Q 0.9; HSC 8 kHz +1.5 dB Q 0.7 | desligado | 7.1, largura 80 %, sala 12 %, central 40 %, traseiras 80 % |
| Voz | LSC 160 Hz −6 dB Q 0.7; PK 3 kHz +3 dB Q 1; PK 6.5 kHz −1.5 dB Q 2 | desligado | desligado |
| Personalizado | nenhum | sem mudança | sem mudança |

Trocar de modo mantém as suas escolhas pessoais: graves fixos ou dinâmicos, a cabeça (HRTF), o tipo de sala e o 7.1, se
você o tinha escolhido. Um modo com 3D, e também Fidelidade, desliga o crossfeed. A voz do modo não é editável; você a
vê somada no gráfico.

### Resposta do equalizador

Desenha a soma em dB da correção, das suas bandas, do EQ do modo e da prateleira de graves (curva **Total**), e só a
correção (**Só a correção do fone**). É calculada a partir dos coeficientes dos biquads a 48 kHz, com 12 pontos por
oitava. Não inclui 3D, crossfeed, diálogos, loudness nem os efeitos do plugin. Com uma correção por ouvido, mostra o
ouvido esquerdo.

### Equalizador paramétrico

Suas próprias bandas, aplicadas depois da correção do fone. Cada banda é um biquad do "Audio EQ Cookbook" de RBJ, a
forma que o Equalizer APO usa para `PK`, `LSC` e `HSC` com Q.

| Parâmetro | Faixa |
|---|---|
| Tipo | Sino (`PK`), Prateleira de graves (`LSC`), Prateleira de agudos (`HSC`) |
| Frequência | 20 Hz – 20 kHz |
| Ganho | −24 a +24 dB |
| Q | 0.1 – 20 |

Uma banda nova começa como um sino de 1 kHz, 0 dB, Q 1. Cada banda pode ser desligada sem ser excluída. **Limpar**
remove todas. O pré-amplificador é recalculado automaticamente.

### Reforço de graves

Uma prateleira de graves com Q 0.707.

| Parâmetro | Faixa | Padrão |
|---|---|---|
| Intensidade | 0 – 15 dB | 6 dB |
| Até | 40 – 200 Hz | 90 Hz |
| Dinâmico | sim / não | não |

- **Fixo**: um `Filter: ON LSC` no Equalizer APO.
- **Dinâmico**: a prateleira passa para o plugin e o ganho dela acompanha a música. Um detector pega o sinal central
  ((L+R)/2), aplica um passa-baixas (Q 0.707) na mesma frequência e mede a média quadrática dele com uma constante de
  tempo de 50 ms. Se os graves reforçados passariam de −12 dBFS, o ganho é puxado de volta em direção a esse teto com
  um joelho suave de 6 dB e uma razão de 4:1, nunca abaixo de 0 dB (a prateleira nunca corta). Ataque de 30 ms,
  liberação de 400 ms. A prateleira é um filtro de variáveis de estado (SVF trapezoidal) que aceita mudanças de
  coeficientes sem cliques.

Sem o plugin, os graves dinâmicos funcionam como a prateleira fixa.

### Graves psicoacústicos

Adiciona harmônicos dos graves profundos para que o ouvido perceba a fundamental mesmo quando o driver não a reproduz.
Precisa do plugin.

| Parâmetro | Faixa | Padrão |
|---|---|---|
| Intensidade | 0 – 100 % | 50 % |
| Graves abaixo de | 40 – 160 Hz | 100 Hz |

Processamento: sinal central (L+R)/2 → passa-baixas Butterworth de 4ª ordem na frequência escolhida → retificador de
onda completa (|x|, que produz a oitava e outros harmônicos pares) → passa-altas Butterworth de 4ª ordem na mesma
frequência → passa-baixas de 2ª ordem a 4 vezes essa frequência → ganho 2 × intensidade → somado aos dois canais.

### Brilho dos agudos

Um excitador: gera harmônicos de agudos em vez de aumentar o nível dos agudos. Precisa do plugin.

| Parâmetro | Faixa | Padrão |
|---|---|---|
| Intensidade | 0 – 100 % | 40 % |
| Agudos acima de | 2 – 8 kHz (passos de 100 Hz) | 4 kHz |

Processamento, por canal para manter a imagem estéreo: passa-altas Butterworth de 4ª ordem na frequência escolhida →
retificador de onda completa → passa-altas de 4ª ordem a 1.4 vez essa frequência (mantém fora os produtos graves do
retificador) → passa-baixas de 2ª ordem a 18 kHz → ganho 1.5 × intensidade → somado ao sinal.

### Compensação de loudness

Usa o comando `LoudnessCorrection` do próprio Equalizer APO, que acompanha o volume do Windows daquela saída: abaixo do
volume de referência, ele mantém graves e agudos enquanto os médios descem, seguindo as curvas de igual audibilidade.

| Parâmetro | Faixa | Padrão |
|---|---|---|
| Neutro com o volume do Windows em | −40 a 0 dB (passos de 1 dB) | o volume atual na primeira vez em que é ativado |
| Intensidade | 0 – 100 % | 50 % |

Linha gerada:
`LoudnessCorrection: State 1 ReferenceLevel <reference> ReferenceOffset 0 Attenuation <strength>`.
**Usar o volume atual** copia o volume do Windows daquela saída, em dB, como referência.

### Volume+

De 0 a 12 dB de ganho (padrão 6 dB) dentro do plugin, antes do limitador dele. Pode tocar mais alto que os 100 % do
Windows sem passar de −1 dBFS. Precisa do plugin.

### Modo noturno

Um nivelador dentro do plugin. Precisa do plugin.

- Detector: média quadrática de um polo com constante de tempo de 30 ms, com o pré-amplificador somado de volta para
  medir o nível original.
- Compressão acima de −24 dBFS com joelho suave de 12 dB e razão de 1 + 4 × intensidade (de 1:1 a 5:1).
- Ganho de compensação de 10 × intensidade dB que levanta as passagens baixas; ele some entre −50 e −60 dBFS para não
  levantar o ruído de fundo.
- Ataque de 10 ms, liberação de 250 ms. A saída passa pelo limitador.

### Clareza dos diálogos

Processada no Equalizer APO, só com 2 canais. Converte para mid/side, aplica um sino de 2.5 kHz com Q 0.6 de
+6 × intensidade dB ao centro (mid) e −2 × intensidade dB às laterais (side), e volta para L/R. Intensidade de 0 a
100 %, padrão 50 %. Realçar o centro também estreita a imagem nessa banda: um som totalmente panoramizado vaza para o
outro lado a cerca de −12 dB com 50 %. O reforço do centro entra no cálculo do pré-amplificador.

### Balanço

De −6 a +6 dB. Um valor positivo abaixa o canal esquerdo e um negativo, o direito; nenhum canal é aumentado. Com
balanço ou com uma correção por ouvido, a seção do dispositivo usa `Channel: L` e `Channel: R` com um `Preamp` próprio
(no Equalizer APO, os pré-amplificadores de um canal se somam ao global) e depois `Channel: all` para os filtros
compartilhados.

**Grupo Fidelidade**

### Seu fone (AutoEQ e squig.link)

Duas fontes, escolhidas com o seletor **AutoEQ | squig.link**:

- **AutoEQ**: o app baixa o índice `results/INDEX.md` do repositório público do AutoEQ (GitHub) e o guarda por 7 dias.
  A busca ignora maiúsculas e acentos, exige todas as palavras e, entre resultados parecidos, prefere as fontes nesta
  ordem: oratory1990, crinacle, Rtings, Innerfidelity, Headphone.com Legacy. Escolher um modelo baixa o arquivo
  `ParametricEQ.txt` dele e usa os seus filtros.
- **squig.link**: o app lê a lista de sites do squig.link e o `phone_book.json` de cada base (tempo limite de 15 s por
  base), deixa de fora os avaliadores que optaram por não aparecer na busca entre sites e guarda o índice por 7 dias.
  Escolher uma medição a baixa junto com a **Curva-alvo** e calcula uma correção própria.

Curvas-alvo disponíveis para o squig.link: Harman IE 2019 e Super 22 (IEMs e earbuds), Diffuse Field (B&K 5128) e
Harman 2015 (over-ear).

O ajuste do squig.link (`EqOptimizer`):

- Amostra a medição e a curva-alvo numa grade de 1/24 de oitava, suaviza a medição (mais nos agudos) e alinha os
  níveis entre 300 Hz e 3 kHz.
- Pondera o erro: peso total de 30 Hz a 6 kHz, decrescente até 16 kHz e zero acima disso.
- Limita o que a correção pede a +8 dB de reforço e −15 dB de corte.
- Coloca uma prateleira de graves (105 Hz) e uma de agudos (10 kHz), depois até 8 sinos no maior desvio restante, com Q
  entre 0.4 e 6, refinando tudo por descida coordenada. Para quando o erro ponderado fica abaixo de 0.4 dB e descarta
  filtros abaixo de 0.4 dB.

Outras opções com o squig.link:

- **Tirar a média com mais N medição(ões)**: usa a média normalizada das medições de outros avaliadores do mesmo
  modelo.
- **Corrigir cada ouvido separadamente** (só com uma única medição): ajusta os canais esquerdo e direito
  separadamente e iguala a diferença de nível nos médios abaixando o lado mais alto.
- **Ver medição** abre o gráfico do avaliador.

O interruptor do cartão desativa a correção sem excluí-la; **Remover** a exclui. Se o perfil ainda tiver um nome
automático («Perfil 1»), ele recebe o nome do fone.

### Medição e curva-alvo

Só aparece quando a correção tem uma medição disponível. Desenha a medição (**Medida**), o **Alvo** e a medição mais
todo o EQ do perfil (**Com seu EQ**), alinhados entre 300 Hz e 3 kHz. Abaixo, informa o desvio RMS ponderado em
relação ao alvo sem EQ e com o seu EQ, com a mesma ponderação do ajuste. Com uma correção por ouvido, desenha cada
ouvido; o direito numa cor mais clara.

**Grupo Efeitos**

### Vibração

Para fones com drivers hápticos, que vibram com os graves profundos. Reforça a banda à qual eles reagem. Precisa do
plugin.

| Parâmetro | Faixa | Padrão |
|---|---|---|
| Força | 0 – 100 % (até cerca de +14 dB na banda) | 50 % |
| Faixa de vibração: início, pico, fim | 15 – 150 Hz (escala logarítmica) | 15 – 80 Hz, pico 48 Hz |
| Vibração extra | 0 – 100 % | 30 % |
| Só batidas | 0 – 100 % | 0 % |
| Seguir o modo de som | sim / não | sim |

Processamento no plugin, sobre o sinal central (L+R)/2:

- **Banda**: até 9 filtros passa-banda de segunda ordem distribuídos em escala logarítmica entre o início e o pico e
  entre o pico e o fim (cerca de dois por oitava), com peso 1 no pico e 0.2 nas bordas, com Q entre 1.4 e 4 conforme o
  espaçamento. A soma deles é normalizada para ganho unitário no pico e **somada** ao sinal, então nenhuma frequência é
  cortada. Uma faixa mais estreita que 5 % é um único sino com Q 2.
- **Vibração extra**: pega a oitava acima do pico (passa-banda a 2× o pico, Q 1), usa um flip-flop com histerese para
  gerar uma onda na metade da frequência dela, suaviza-a com um passa-baixas de 4ª ordem a 1.3× o pico e a soma.
- **Só batidas**: compara a potência de curto prazo (30 ms) e de longo prazo (400 ms) e deixa a vibração passar nos
  ataques; uma nota grave sustentada para de vibrar.
- **Limitador próprio**: o sinal de vibração adicionado nunca passa de 0.35 da escala cheia (cerca de −9 dBFS), com
  ataque de 1 ms e liberação de 150 ms. Depois ele passa pelo limitador principal.
- **Seguir o modo de som**: multiplica a força por 1 em Cinema, Jogo e Personalizado, por 0.7 em Música e por 0 em Voz
  e Fidelidade.

O **Teste de vibração…** toca um tom senoidal de 15 a 150 Hz nesse fone, à mão ou como uma varredura de 30 s, enquanto
você marca onde ele vibra mais. Enquanto o tom toca, o app escreve esse dispositivo com os efeitos desligados para que
o EQ não molde o teste; os seus ajustes salvos não mudam e, se você fechar o app com o teste aberto, a configuração
normal é escrita de novo ao sair.

### Espaço

Uma única escolha: **Desligado**, **Crossfeed** ou **3D**. Os dois moldam a imagem estéreo e nunca são combinados:
ligar um desliga o outro, e se um perfil tivesse os dois, só o 3D seria escrito. Os dois precisam de uma saída de 2
canais. Enquanto o 7.1 real toca no fone em edição, essa escolha fica oculta (veja «7.1 real» mais abaixo). O guia
trata disso em [Espaço: 3D e crossfeed](guide.pt.md#8-espaço-3d-e-crossfeed).

#### Crossfeed

Cada ouvido recebe parte do canal oposto, com passa-baixas e levemente atrasada, como acontece com caixas de som. É
construído em mid/side para que os sons centrais mantenham exatamente o seu timbre:

- Caminho cruzado X = g / (1 + s/ωc), um passa-baixas de primeira ordem com o canto em 700 Hz. O atraso de grupo dele,
  de cerca de 0.2 ms, funciona como o atraso interaural.
- Com L' = L + X·R e R' = R + X·L normalizados pelo ganho do centro (1 + X), o mid fica intacto e o side passa por
  (1 − X)/(1 + X): uma prateleira de graves de primeira ordem que estreita a imagem só nos graves.
- O filtro é escrito como `Filter: ON IIR Order 1 Coefficients b0 b1 1 a1`, pela transformação bilinear com
  pré-distorção no canto, para cada taxa de amostragem da lista (veja a seção 2).

**Intensidade** de 0 a 100 % (padrão 50 %) leva o nível do caminho cruzado nas baixas frequências de −12 dB a −4.5 dB
(fórmula: −12 + 7.5 × intensidade). O cartão mostra esse valor como «Mistura … dB».

#### 3D

Um virtualizador binaural: alto-falantes virtuais numa sala, renderizados para cada ouvido e aplicados por convolução.

**Como é aplicado.** Como a disposição dos alto-falantes é simétrica, tudo se reduz a duas respostas ao impulso, *Mid*
e *Side*: com M = L + R e S = L − R, ouvido esquerdo = Mid∗M + Side∗S e ouvido direito = Mid∗M − Side∗S. Isso equivale
exatamente a fazer a convolução de cada alto-falante virtual com o seu próprio par de respostas da cabeça. O Lamek EQ
gera `mid_<fs>.wav` e `side_<fs>.wav` (mono, WAV float de 32 bits) para as seis taxas suportadas, na pasta
`dev-<last 12 hex digits of the GUID>` de cada saída.

**Cabeça (HRTF).** Um seletor segmentado **Modelo · KU 100 · SOFA · HeSuVi**: uma só fonte por vez, salva no perfil
como um único arquivo de cabeça (escolher outra substitui a anterior). Abaixo, o cartão mostra a fonte em uso e só o
painel da escolhida; Modelo e KU 100 não têm painel.

- **Modelo**: o modelo de cabeça esférica de Brown e Duda (1998), raio de 8.75 cm, velocidade do som de 343 m/s.
  Atraso interaural no estilo de Woodworth e um filtro de sombra da cabeça de um polo e um zero, por transformação
  bilinear. Atrasos fracionários com sinc janelado.
- **KU 100**: a cabeça artificial Neumann KU 100 medida no conjunto SADIE II (sujeito D1, Universidade de York,
  licença Apache 2.0). Vem junto com o app como `Hrtf\sadie-ii-d1.oahrtf`.
- **SOFA**: arquivos AES69 "SimpleFreeFieldHRIR" (SADIE II, HUTUBS, ARI, conversões do CIPIC…), lidos com o PureHDF.
  **Importar SOFA…** mantém só as direções a até ±15° do plano horizontal e salva uma cópia compacta (`.oahrtf`) em
  `%APPDATA%\LamekEQ\hrtf`; um arquivo sem medições a até ±30° de elevação é recusado. Para cada direção, é usada a
  medição mais próxima (distância de grande círculo), reamostrada quando necessário (sinc com janela de Hann, 32
  cruzamentos por zero de cada lado). O painel lista as cópias `.oahrtf` dessa pasta, da mais recente para a mais
  antiga (data de modificação); escolher uma a carrega sem ler de novo o SOFA original.
- **HeSuVi**: um WAV HRIR do HeSuVi com 7 ou 14 canais (inteiro de 16/24/32 bits ou float de 32/64 bits), com a
  resposta de cada alto-falante de uma disposição 7.1 em cada ouvido. É lido no máximo 1 s. Cada par é tornado
  simétrico (média do alto-falante esquerdo e do direito espelhado) e o central é tomado com ganho 2, já que o HeSuVi o
  divide. Ao ser usado, o arquivo é copiado para `%APPDATA%\LamekEQ\hrir`. O painel lista primeiro essas cópias (da
  mais recente para a mais antiga por data de modificação) e depois os arquivos de um HeSuVi instalado
  (`config\HeSuVi\hrir`) ainda não copiados (mesmo nome de arquivo); **Importar HeSuVi…** abre a janela nessa pasta, se
  ela existir. Um arquivo HeSuVi traz as suas próprias posições e sala, então **Largura do palco** e a sala não se
  aplicam e ficam ocultas, e o painel avisa. O Lamek EQ não inclui arquivos HeSuVi.
- Apertar **SOFA** ou **HeSuVi** carrega o primeiro arquivo da sua lista (o mais recente; no HeSuVi, sem cópias, o
  primeiro do HeSuVi instalado). Com a lista vazia, abre a janela de importação; se ela for cancelada, a cabeça não
  muda. Carregar um arquivo SOFA ou HeSuVi põe Espaço em 3D. **Modelo** e **KU 100** voltam às cabeças integradas; as
  cópias importadas são mantidas.

**Alto-falantes virtuais.**

| Disposição | Alto-falantes |
|---|---|
| Estéreo | par frontal a ±(20° + 25° × largura), de 20° a 45° |
| 5.1 | frontal + central a 0° alimentado pelo mid + traseiras a ±110° alimentadas pelo side, 12 ms atrasadas |
| 7.1 | frontal + central + laterais a ±90° (10 ms) + posteriores a ±145° (19 ms), cada par −3 dB em relação às traseiras do 5.1 |

**Canal central (vozes)** dá ao central um ganho de 0.6 × nível e **Canais traseiros (ambiente)** 0.8 × nível, ambos
de 0 a 100 % (padrão 50 %). Os atrasos mantêm os alto-falantes derivados separados dos frontais.

**Palco e sala.** A sala é uma caixa retangular com reflexões iniciais pelo método das fontes-imagem até a 3ª ordem
(paredes mais refletoras que piso e teto) e uma cauda difusa de ruído com passa-baixas a 6 kHz e decaimento
exponencial, independente para cada ouvido. Reflexões e cauda passam por um passa-altas Butterworth de 4ª ordem a
150 Hz: a sala não leva graves.

| Tipo de sala | Tamanho | Alto-falantes a | Reverberação (RT60, sala 0 → 100 %) | Duração da resposta |
|---|---|---|---|---|
| Estúdio | 5 × 4.2 × 2.8 m | 1.4 m | 0.12 → 0.28 s | 0.30 s |
| Sala de estar | 5.5 × 6.5 × 2.8 m | 1.8 m | 0.18 → 0.50 s | 0.30 s |
| Cinema | 14 × 10 × 6 m | 4 m | 0.35 → 0.95 s | 0.70 s |

**Sala (reflexões e reverberação)** de 0 a 100 % (padrão 40 %) define o nível das reflexões e da cauda e o RT60. Com a
sala em 0, as respostas duram 0.10 s e só resta o som direto. **Largura do palco** (padrão 50 %) move o par frontal.

**Compensação de timbre e de nível.** Depois que as respostas são geradas, um filtro de fase mínima inverte a coloração
delas suavizada por frações de oitava (limitada a −12…+9 dB e mantida constante fora de 30 Hz – 16 kHz), para que o 3D
adicione espaço sem mudar o equilíbrio tonal; a ondulação estreita é deixada de lado de propósito. Depois o nível é
igualado por energia entre 200 Hz e 4 kHz para fontes centrais e panoramizadas, para que ligar o 3D não soe mais alto
que desligado.

#### 7.1 real

Para jogos e filmes com 5.1 ou 7.1 de verdade. O Windows envia o áudio para o "CABLE Input" do VB-CABLE, configurado em
7.1; o Lamek EQ o captura, coloca cada canal em 3D e o toca no fone daquele cartão. Precisa do app aberto.

- **Captura**: loopback WASAPI no cabo com buffer de 30 ms, por polling, com a resolução do timer do Windows em 1 ms
  enquanto roda.
- **Processamento**: blocos de 256 amostras e convolução FFT particionada uniformemente (overlap-save, FFT de 512
  pontos). Dois ramos rodam lado a lado: o 3D estéreo comum no par frontal, e um ramo discreto em que cada canal toca
  no seu próprio alto-falante virtual (frontais na largura escolhida, laterais a ±90°, posteriores a ±145°, os
  surrounds de uma fonte 5.1 a ±110°, e o central). Enquanto os canais extras levam som (acima de cerca de −100 dBFS),
  toca o ramo discreto; depois de 2 s de silêncio neles, volta para o estéreo, com um crossfade de 0.2 s. O LFE passa
  por um passa-baixas de 4ª ordem a 120 Hz, a −6 dB, alinhado com o central, para os dois ouvidos.
- **Saída**: WASAPI em modo compartilhado para o fone com 30 ms de latência. Como cada dispositivo funciona com o seu
  próprio relógio, o leitor reamostra com interpolação cúbica (Catmull-Rom) numa razão que corrige o desvio, no máximo
  ±0.3 %. O atraso total que o cartão mostra é uma estimativa, cerca de 80 ms.
- **Volume**: o VB-CABLE não aplica volume próprio, então o cabo começa com o volume do fone e cada mudança de volume
  ou de silenciamento no cabo é copiada para o fone.
- **Ajustes**: usa os ajustes de 3D (cabeça, sala, largura…) do perfil ativo daquele fone, qualquer que seja a escolha
  de Espaço. Enquanto roda, o 3D e o crossfeed daquele fone ficam fora do `lamekeq.txt` (a ponte faz o 3D); o EQ, os
  graves, a vibração e o resto continuam no Equalizer APO. O analisador e a proteção auditiva escutam o fone, não o
  cabo.
- **O cartão enquanto roda**: quando a ponte toca no fone em edição, o cartão Espaço oculta a escolha Desligado /
  Crossfeed / 3D, a descrição dela e o painel do crossfeed, porque não contam, e mostra sempre as opções de 3D
  (cabeça, alto-falantes, palco e sala) com uma nota de que a ponte faz o 3D com elas. **Alto-falantes virtuais**
  continua visível com uma nota: com o 7.1 real, só afeta o ramo estéreo (o que chega ao cabo em 2 canais, como a
  música); o ramo discreto usa os canais reais da fonte. Quando a ponte é desligada, ou outra saída é editada, o cartão
  volta ao normal.
- **Salvaguardas**: ao desligar, quando o app fecha ou quando ele falha, a saída do Windows volta para o fone. Depois
  de uma falha, ele tenta de novo uma vez. Se estava ligado, volta a iniciar no próximo início do app; se o fone não
  estiver mais lá, a saída do Windows é tirada do cabo. Escolher outra saída manualmente o interrompe.

**Grupo Extras**

### Analisador de espectro

Captura loopback da saída padrão (ou do fone do 7.1 real) só enquanto o cartão está ativado e a janela está na tela.
Saídas com mais de 2 canais são reduzidas a dois como num downmix (central e surrounds a −3 dB, LFE fora). FFT de 4096
amostras com janela de Hann, bandas de 1/6 de oitava de 20 Hz a 20 kHz, atualizadas a cada 33 ms, escala de −84 a
−6 dBFS. As barras sobem rápido e descem cerca de 36 dB/s; os picos ficam por cerca de 1 s. Um watchdog verifica a
captura a cada 2 s e a reinicia se o Windows a encerrou, se a saída padrão mudou ou se não chegaram dados por 10 s.

### Proteção auditiva

Ligada por padrão. Roda em segundo plano enquanto o app está aberto, mesmo com a janela fechada. A cada 0.25 s:

1. Pega o espectro da captura loopback e calcula o nível ponderado A (IEC 61672) em dBFS.
2. Estima o nível no ouvido: **dB(A) ≈ seu fone a 100 % + nível ponderado A em dBFS + volume do Windows em dB**. O
   volume é lido a cada 2 s; com a saída silenciada ou sem leitura de volume, nada é somado.
3. Soma a dose seguindo a orientação de escuta segura da OMS / ITU-T H.870: 80 dB(A) por 40 horas por semana são
   100 %, com taxa de troca de 3 dB (cada +3 dB reduz o tempo pela metade).

A semana é a soma dos últimos 7 dias. Com **Avisar ao chegar a 100 %**, o aviso aparece no máximo uma vez por dia.
**Seu fone a 100 % do volume** vai de 85 a 125 dB (padrão 100). O histórico (dose e segundos por dia, últimas cinco
semanas) fica em `hearing.json`; o áudio nunca é guardado. **Limpar histórico** o esvazia.

### Microfone

Processa uma entrada de captura com uma seção `Device:` própria em `lamekeq.txt`. O Equalizer APO precisa estar ativado
nesse microfone (aba de dispositivos de captura do seletor); se não estiver, o cartão avisa. Aplica-se a todos os
programas que gravam a partir dele.

| Controle | O que escreve | Faixa / padrão |
|---|---|---|
| Corte de graves | `Filter: ON HPQ Fc 80 Hz Q 0.707` | sim / não, padrão sim |
| Clareza da voz | sino de 250 Hz a −3 × valor dB e sino de 3.5 kHz a +5 × valor dB, ambos Q 1 | 0 – 100 %, padrão 50 % |
| Noise gate | plugin: limiar de −65 a −35 dBFS, expansão 1:4, no máximo −40 dB | 0 – 100 % (0 = desligado), padrão 40 % |
| Ganho | plugin: 0 a +12 dB para o limitador de −1 dBFS | 0 dB |

O gate mede o pico com ataque de 1 ms e liberação de 50 ms, fica aberto por 80 ms depois do último sinal, abre em 2 ms
e fecha em 120 ms. O limitador do plugin está sempre ligado para o microfone. Sem o plugin, o corte de graves e o EQ de
voz se aplicam, mas o gate e o ganho não.

### Mixer

Lista as sessões de áudio da saída padrão (sons do sistema incluídos) e escreve o volume delas (0 a 100) e o
silenciamento diretamente no Windows. Atualizado a cada 1.5 s enquanto a janela está na tela.

### Modo automático por app

A cada 1.5 s, olha o programa em primeiro plano e os programas com uma sessão de áudio ativa na saída padrão. A regra
do programa em primeiro plano vence; na falta dela, a primeira regra cujo programa esteja tocando. O modo dela é
aplicado ao perfil ativo da saída padrão e, quando a regra deixa de valer, o modo anterior volta. Se você mudar o modo
à mão enquanto uma regra está ativa, a sua escolha vence. Os nomes são comparados sem ".exe" e sem diferenciar
maiúsculas de minúsculas.

### Atalhos de teclado

Atalhos globais registrados com `RegisterHotKey` numa janela oculta, então funcionam com a janela fechada. Cada um
precisa de pelo menos um modificador (Ctrl, Alt, Shift ou Win). Se outro programa já usa a combinação, ela é marcada
como inválida.

| Ação | Padrão |
|---|---|
| Ativar / desativar efeitos | Ctrl+Alt+E |
| Próximo modo de som | Ctrl+Alt+M |
| Próximo perfil | Ctrl+Alt+P |
| Próxima saída de áudio | Ctrl+Alt+O |

Eles agem sobre a saída padrão. O ciclo de modos segue a ordem Fidelidade, Música, Cinema, Jogo, Voz, Personalizado.
«Próxima saída de áudio» pula as saídas ocultas.

---

## 5. Perfis e dispositivos

- **Por saída**: cada saída do Windows é identificada pelo GUID do seu endpoint e tem a sua própria lista de perfis.
  Só um, o **perfil ativo**, é escrito em `lamekeq.txt`. Trocar de perfil se aplica na hora.
- **Saídas sem perfil salvo**: até você mudar algo numa saída, ela não tem seção em `lamekeq.txt` e o Equalizer APO não
  recebe nada do Lamek EQ para ela.
- **Efeitos ativados** desligado: o perfil é mantido, mas a seção dele não é escrita.
- **+ Novo**, **Duplicar** e **Excluir** (só quando sobra pelo menos outro perfil) gerenciam a lista. Um perfil novo
  começa neutro, no modo Personalizado.

### Exportar e importar

**Exportar…** salva o perfil como `.lamekeq`: JSON indentado, com nomes de propriedades em camelCase e valores
enumerados como texto, dentro de um envelope:

```
{
  "format": "lamekeq-profile",
  "version": 1,
  "profile": { "name": "...", "mode": "Music", "bass": { ... }, "surround": { ... }, ... }
}
```

**Importar…** aceita `.lamekeq` e o antigo `.oaprofile` (formato `openaural-profile`), aceita vários arquivos de uma
vez, adiciona-os à saída selecionada com um novo id e torna o último ativo. Se o perfil apontar para uma cabeça SOFA ou
HeSuVi que não existe neste PC, essa referência é descartada e o 3D usa o modelo esférico.

### Ordem e visibilidade das saídas

A ordem da lista lateral é mudada arrastando ou no modo **Ordenar**; as saídas nunca posicionadas vão depois, por nome.
**Ocultar da lista** tira uma saída da lista, do menu da bandeja e do atalho de próxima saída; os perfis dela continuam
se aplicando. Um clique duplo ou **Usar como saída do Windows** a torna a padrão (funções de console e multimídia, como
«Definir como Dispositivo Padrão» no painel de controle de Som).

---

## 6. Arquivos, configurações e dados

### Na sua pasta de usuário: `%APPDATA%\LamekEQ`

| Arquivo ou pasta | Conteúdo |
|---|---|
| `settings.json` | Todos os ajustes e perfis. Se estiver danificado, é copiado para `settings.json.broken` e o app inicia com os padrões. |
| `hearing.json` | Histórico da proteção auditiva: dose e segundos por dia, cinco semanas. |
| `autoeq-index.md`, `eq\` | Índice do AutoEQ (válido por 7 dias) e arquivos `ParametricEQ.txt` baixados. |
| `squig-index.json` | Índice do squig.link (válido por 7 dias). |
| `downloads\` | Medições e curvas-alvo baixadas; reutilizadas e disponíveis offline. |
| `hrtf\`, `hrir\` | Cópias das cabeças SOFA importadas (formato compacto) e dos arquivos HeSuVi. |
| `crash.log` | Erros não tratados, com data e hora. |

### Na pasta do Equalizer APO: `<config>`

| Caminho | Conteúdo |
|---|---|
| `config.txt` | O arquivo principal do Equalizer APO. O Lamek EQ só adiciona o seu comentário e a sua linha `Include:`. |
| `config.txt.antes-de-lamekeq` | Cópia da configuração de demonstração, só se era isso que ele tinha no momento da conexão. |
| `LamekEQ\lamekeq.txt` | O que o Lamek EQ gera. Não o edite: ele é sobrescrito ao salvar. |
| `LamekEQ\dev-xxxxxxxxxxxx\` | Os `mid_<fs>.wav` e `side_<fs>.wav` do 3D de cada saída. Excluídos quando essa saída deixa de usar o 3D. |
| `LamekEQ\LamekEQDsp-<hash>.dll` | Cópia do plugin nomeada com os 12 primeiros dígitos do seu SHA-256, para que uma DLL que o motor de áudio carregou nunca precise ser sobrescrita. As cópias antigas são excluídas quando ficam livres. |

### No registro

| Chave | Uso |
|---|---|
| `HKCU\Software\Microsoft\Windows\CurrentVersion\Run`, valor `LamekEQ` | Iniciar com o Windows: `"<path>\LamekEQ.exe" --minimized`. |
| `HKLM\SOFTWARE\EqualizerAPO` | Só leitura: onde está o Equalizer APO. |
| `HKLM\...\MMDevices\Audio\Render` e `Capture` | Só leitura: se o Equalizer APO está ativado em cada dispositivo. |
| `HKLM\...\Uninstall\{7E3A2C5B-4F1D-4C8E-9B2A-6D5E4F3C2B1A}_is1` | Só leitura: se esta cópia é a instalada (para as atualizações). |

### Privacidade

O que vai para a internet:

- Buscas no AutoEQ: downloads de `raw.githubusercontent.com` (o repositório público do AutoEQ).
- Buscas no squig.link: a lista de sites, o índice de cada base, as medições e as curvas-alvo.
- Procura de atualizações: uma requisição à API pública do GitHub e, se você atualizar, o download do instalador.
- Cada requisição leva o nome e a versão do app como user agent (`LamekEQ/<version>`).

O que nunca sai do seu PC: o áudio, os níveis da proteção auditiva, os seus ajustes e perfis, e o relatório de
diagnóstico, que só é salvo na sua área de trabalho. Os botões que abrem páginas da web (Equalizer APO, VB-CABLE, o
site do Lamek EQ, notas de versão) usam o seu navegador.

---

## 7. Bandeja, iniciar com o Windows, aparência e atualizações

### Bandeja

O ícone perto do relógio tem um menu reconstruído toda vez que ele abre. Em **Configurações → Menu da área de
notificação** você escolhe as seções dele: **Dispositivos de saída** (clique para tornar um o padrão), **Perfis** e
**Modos de escuta** da saída padrão, **Efeitos ativados** e **Silenciar um app**. **Compacto** coloca cada lista num
submenu cujo título mostra a escolha atual. **Abrir o Lamek EQ**, **Configurações…** e **Sair** estão sempre lá.

Com **Ao fechar a janela, o Lamek EQ continua perto do relógio** (ligado por padrão), fechar a janela a oculta; se você
desligar, fechar sai do app. De qualquer forma, o seu som continua configurado. Só uma instância pode rodar: abri-lo de
novo traz a janela para a frente.

### Iniciar com o Windows

Escreve o valor `LamekEQ` na chave `Run` do usuário atual, com o argumento `--minimized`: o app inicia na bandeja sem
mostrar a janela. Não são necessários direitos de administrador. O instalador escreve o mesmo valor se você marcar essa
opção, então qualquer um dos dois pode removê-lo.

### Aparência

- **Tema**: Como o Windows, Escuro, Claro ou Preto puro (OLED). **Cor de destaque**: oito opções, incluindo a do
  próprio Windows.
- **Vista**: **Cartões** (disposição livre, lado a lado) ou **Lista**. A lista mostra os quatro grupos
  (Personalização, Extras, Fidelidade, Efeitos) como linhas com os nomes dos cartões visíveis deles; um grupo sem
  cartões visíveis não aparece. Um clique num grupo o abre e mostra só os cartões dele, em largura total e na ordem do
  usuário; **← Grupos** volta para a lista. Os grupos não se recolhem nem se expandem um a um: ao mudar para a lista e
  ao iniciar o app, sempre se começa na lista de grupos, e abrir um grupo ou voltar leva o painel ao topo. Só a vista é
  salva (`ui.layout` no `settings.json`); o grupo aberto não é lembrado e `collapsedGroups` é sempre gravado vazio. Com
  **Personalizar painel** você move, alarga ou oculta cartões; **Restaurar layout** volta à ordem padrão.
- **Idioma**: inglês, espanhol, francês, alemão, italiano e português (Brasil).
- A janela é desenhada por software para evitar janelas em branco com alguns drivers de vídeo. A variável de ambiente
  `LAMEKEQ_GPU_RENDER=1` reativa a GPU.
- O nome do app leva ao site dele, no seu idioma.

### Atualizações

Em **Configurações → Atualizações**:

1. Com **Procurar atualizações automaticamente** ligado, o app pergunta à API pública do GitHub pela última versão
   publicada do repositório do projeto 20 s depois de iniciar e depois a cada 12 horas. Rascunhos e pré-lançamentos são
   ignorados. **Procurar agora** pergunta à mão.
2. Se houver uma versão mais nova, aparece um aviso no painel. **Agora não** para de anunciar essa versão (uma
   posterior é anunciada).
3. **Atualizar agora** baixa o instalador só se o endereço dele estiver entre os downloads de versões do próprio
   projeto, para `%TEMP%\LamekEQ-update`. Verifica se o tamanho corresponde ao que o GitHub publica e, se o GitHub
   informar o SHA-256, se o hash corresponde; caso contrário, o exclui e não instala nada.
4. Executa-o com direitos de administrador e os argumentos `/SILENT /SUPPRESSMSGBOXES /NORESTART /NOCANCEL /UPDATE=1`.
   O Lamek EQ fecha (o 7.1 real primeiro devolve o som ao seu fone) e o instalador o abre de novo no final, como o seu
   usuário.

Com `/UPDATE=1`, o instalador não baixa nem instala o Equalizer APO ou o VB-CABLE e mantém as opções escolhidas na
instalação. Não mexe nos seus ajustes em `%APPDATA%\LamekEQ`. Uma cópia que não está instalada (a do ZIP) só abre a
página de download.

### Assistente inicial e tour

**Quando aparece.** Ao iniciar, o app verifica se `settings.json` existe antes de carregá-lo, e guarda o estado em
`ui.welcomeDone`:

| Valor | Significado |
|---|---|
| `false` | Instalação nova (não havia `settings.json`). O assistente abre ao iniciar, sobre a janela principal, que é mostrada mesmo se o app foi iniciado minimizado. Continua pendente até ser concluído ou pulado. |
| `true` | Concluído ou pulado. Não abre mais sozinho. |
| ausente | Configurações de uma versão anterior ao assistente (uma atualização). Não abre sozinho. |

Fechar a janela do assistente de qualquer forma (**Pular o assistente**, Esc, o X, **Concluir**, **Agora não**, **Fazer
o tour**) grava `true`. **Configurações → Assistente inicial → Abrir o assistente** o abre de novo a qualquer momento
(se já estiver aberto, ele vem para a frente). Não abre na instância de demonstração nem durante a geração das capturas
da documentação.

**Páginas.** Oi → Seu equipamento → Que tipo de usuário você é? → um dos dois ramos. **Voltar** está em todas as
páginas depois da verificação, e **Pular o assistente** em todas.

**Seu equipamento.** Lê de novo o estado do Equalizer APO e o formato das saídas e mostra uma linha por verificação,
com o botão de correção. As verificações bloqueantes só mudam a mensagem («Sem isto nada vai ser ouvido…»):
**Continuar** nunca é desativado, e **Verificar de novo** lê tudo outra vez.

| Verificação | Passa se | Botão | Bloqueante |
|---|---|---|---|
| Equalizer APO | Está instalado. | Baixar o Equalizer APO | sim |
| Conexão com o Lamek EQ (se o Equalizer APO estiver instalado) | O `config.txt` inclui o `lamekeq.txt` (veja a seção 2). | Conectar ao Equalizer APO | sim |
| Saída tocando: *nome* (se o Equalizer APO estiver instalado) | O Equalizer APO está ativado na saída padrão. | Abrir seletor | sim |
| Formato estéreo | A saída padrão tem 2 canais (ou o formato dela é desconhecido). | Abrir configurações de som | não |
| Nenhuma saída de áudio (no lugar das duas anteriores) | O Windows não tem saída ativa. | — | sim |
| Plugin Lamek EQ DSP | O `LamekEQDsp.dll` está junto do app. | — | não |

**Ramo «Sei o que estou fazendo».** Interruptores de **O que você usa** (Fones, IEMs, Fones com vibração,
Alto-falantes; por padrão só Fones), **O que você procura** (por padrão os três primeiros) e a **Vista** (a atual).
**Aplicar** deixa visíveis exatamente esses cartões, oculta os outros, define a vista e salva; não muda nenhum ajuste de
som.

| Resposta | Cartões visíveis |
|---|---|
| Sempre | Modo de som, Resposta do equalizador |
| Correção dos fones, com Fones ou IEMs | Seu fone, Medição e curva-alvo |
| Equalizador, graves, agudos e volume | Equalizador paramétrico, Reforço de graves, Graves psicoacústicos, Brilho dos agudos, Compensação de loudness, Volume+, Modo noturno, Clareza dos diálogos, Balanço |
| Espaço, com Fones, IEMs ou Fones com vibração | Espaço |
| Fones com vibração | Vibração |
| Processamento do microfone | Microfone |
| Proteção auditiva | Proteção auditiva |
| Ferramentas | Analisador de espectro, Mixer, Modo automático por app, Atalhos de teclado |

Depois, **Isto é o que você terá** lista por grupo os cartões visíveis e explica onde mudá-los; dali, **Concluir** ou
**Fazer o tour**. **Voltar** retorna às perguntas, e aplicar de novo substitui a escolha anterior.

**Ramo «Me guie».** Uma única escolha de uso e uma de equipamento (Fones por padrão), e um campo opcional com o modelo
dos fones. Cada uso corresponde a um modo de som:

| Uso | Modo |
|---|---|
| Música | Música |
| Jogos | Jogo |
| Filmes e séries | Cinema |
| Voz e chamadas | Voz |
| Um pouco de tudo | Fidelidade |

**Continuar**:

1. Seleciona na lista lateral a saída padrão do Windows e aplica nela esse modo como se fosse escolhido no cartão dele
   (com os valores de graves e 3D que o modo copia).
2. Deixa visíveis só Modo de som, Reforço de graves, Compensação de loudness e Proteção auditiva; além de Seu fone e
   Espaço, exceto com Alto-falantes, Vibração com Fones com vibração, Clareza dos diálogos e Microfone com Voz e
   chamadas, e Clareza dos diálogos com Filmes e séries. A vista passa a Cartões.
3. Se um modelo foi digitado (e o equipamento não é Alto-falantes), ele o coloca na busca do AutoEQ do cartão Seu fone.
   Nenhuma correção é aplicada: o resultado é escolhido no cartão.

A última página oferece **Fazer o tour** ou **Agora não**.

**Tour.** Uma camada sobre a janela principal a escurece, menos um recorte com um anel em volta da parte explicada, e
um balão ao lado (à direita ou à esquerda se couber, senão abaixo ou acima, sempre dentro da janela; ele é reposicionado
quando a janela muda de tamanho). Antes de começar, expande a barra lateral, sai de **Personalizar painel** e, se a
janela estava na bandeja, a mostra. Passos: o cabeçalho da barra lateral (nome, ajuda, configurações), a lista de
saídas, o status do motor, a barra de perfis, **Efeitos ativados**, o painel de cartões, **Personalizar painel** e,
centralizado e sem recorte, o ícone da bandeja. Botões **Próximo** (**Concluir** no último passo), **Voltar** (a partir
do segundo) e **Pular o tour** (menos no último); teclado: Esc fecha, → ou Enter avança, ← volta. O tour não muda
nenhum ajuste.

Tudo o que o assistente escolhe é um valor de partida: os cartões ocultos continuam em **Personalizar painel** e o modo
é mudado no cartão dele.

---

## 8. Diagnóstico e solução de problemas

### Os avisos do cartão Espaço

Quando Espaço não está em Desligado, o cartão verifica a saída que você está editando e mostra o primeiro problema que
encontra, nesta ordem:

| Aviso | Condição | O que fazer |
|---|---|---|
| «Os efeitos deste perfil estão desligados…» | O perfil está com **Efeitos ativados** desligado. | Ligue-o no topo. |
| «Esta saída não tem o Equalizer APO ativado…» | O Equalizer APO está instalado, mas não está entre os efeitos dessa saída. | **Seletor de dispositivos**, marque a saída e reinicie. |
| «O Windows está com esta saída em 5.1 / 7.1 / mono…» | O formato de mixagem da saída não tem 2 canais. | Configurações de som → a saída → Configurar → Estéreo. Para jogos em 7.1, use o 7.1 real. |
| «Esta saída funciona a … kHz…» | O 3D está escolhido e a taxa da saída não é uma das seis suportadas. | Configurações de som → a saída → Propriedades → Avançado. |
| «Você está ajustando uma saída pela qual o Windows não está tocando agora…» | A saída sendo editada não é a padrão (a menos que o 7.1 real rode nela). | Dê um clique duplo na saída, ou ajuste a marcada **Padrão**. |

Os avisos de formato têm o botão **Abrir configurações de som**. O formato é perguntado ao Windows uma vez por mudança
de dispositivo.

### O relatório de diagnóstico

**Configurações → Relatório de diagnóstico → Criar relatório** monta um texto com:

- a versão do Lamek EQ, se é a cópia instalada ou uma portátil, arquitetura, versão do Windows, idioma, tema e vista;
- Equalizer APO: se está instalado, os caminhos dele, se o `config.txt` inclui o Lamek EQ, se sobrou a linha antiga do
  OpenAural, se o `config.txt` tem outros ajustes, se falta a conexão, tamanho e data do `lamekeq.txt`, quais cópias do
  plugin estão implantadas e se o plugin está junto do app;
- a saída padrão, o estado do 7.1 real (cabo encontrado e os canais dele) e o aviso atual de Espaço;
- todas as saídas (as ocultas também): marcas `[PLAYING]`, `[EDITING]` e `[hidden]`, os últimos caracteres do GUID, o
  formato (canais e Hz), se tem o Equalizer APO e, para o perfil ativo: efeitos, modo, graves, bandas, AutoEQ, Espaço
  com os seus valores, vibração, diálogos, loudness e se precisa do plugin;
- o estado do microfone;
- o conteúdo de `lamekeq.txt` e `config.txt` (até 400 linhas cada, linhas com mais de 300 caracteres cortadas).

Antes de salvar, o caminho da sua pasta de usuário é substituído por `%USERPROFILE%` e o seu nome de usuário por
`<user>`. É salvo na área de trabalho como `LamekEQ-diagnostico-YYYYMMDD-HHMM.txt` (ou na pasta de dados, se não houver
área de trabalho), copiado para a área de transferência, e o Explorador de Arquivos o mostra selecionado. O app não o
envia para lugar nenhum: você decide se o envia.

### «Não ouço nenhuma diferença»: lista de verificação

1. **Equalizer APO ativo nessa saída.** Nenhuma etiqueta **Sem APO** na lista. No relatório: `Equalizer APO: yes` na
   saída.
2. **Conexão feita.** O status do motor diz «Conectado ao Equalizer APO.». No relatório:
   `config.txt includes Lamek EQ: yes` e `Needs setup (button in the app): False`.
3. **Você está editando a saída que toca.** No relatório, a mesma saída leva `[PLAYING]` e `[EDITING]`.
4. **Efeitos ativados.** No relatório: `effects on`. Se o perfil estiver desligado, a seção dele não existe em
   `lamekeq.txt`.
5. **A seção está escrita.** O `lamekeq.txt` do relatório precisa ter uma linha `Device:` cujo GUID termine como o
   `id …` dessa saída, e o status do app precisa dizer «Aplicado» com um horário recente.
6. **Formato estéreo para Espaço e diálogos.** No relatório: `format: 2 ch`. Com 6 ou 8 canais, crossfeed, 3D e
   clareza dos diálogos não são aplicados.
7. **Taxa suportada para o 3D.** `format: … 44100 / 48000 / 88200 / 96000 / 176400 / 192000 Hz`. Em qualquer outra
   taxa, o 3D não é aplicado (o crossfeed é, com os coeficientes de 48 kHz).
8. **O 3D está no arquivo.** Procure linhas `Convolution: dev-…/mid_….wav`. Se o 7.1 real roda nesse fone, elas faltam
   de propósito: a ponte faz o 3D.
9. **Plugin presente.** Para Volume+, modo noturno, graves dinâmicos e psicoacústicos, brilho dos agudos, vibração e o
   gate do microfone: `next to the app: True` e uma linha `VSTPlugin:` em `lamekeq.txt`.
10. **Nada passa por fora do Equalizer APO.** Um programa em modo exclusivo ou usando ASIO não passa pelo motor
    compartilhado do Windows.
11. **Outros ajustes no `config.txt`.** Se o status diz que o `config.txt` tem outros ajustes, eles se somam ao Lamek EQ
    em todas as saídas e podem mascarar ou dobrar o efeito.
12. **Diferenças sutis por design.** Trocar de modo só muda o EQ do modo e os valores de graves e de 3D. O 3D compensa
    a sua coloração tonal e iguala o seu volume ao do som sem 3D, e o pré-amplificador abaixa o nível quando você
    adiciona reforços. Então, entre modos, com a saída em 5.1/7.1 ou numa taxa não suportada, a diferença se resume a
    alguns dB de EQ.

O guia tem mais casos em [Solução de problemas](guide.pt.md#16-solução-de-problemas). Se nada disso explicar, crie o
relatório e envie-o com a sua dúvida.

---

## 9. Desinstalação

O desinstalador executa `LamekEQ.exe --uninstall-apo` (oculto, esperando que termine), que:

- remove do `config.txt` a linha `Include:` do Lamek EQ, o comentário dele e qualquer linha do nome anterior
  (OpenAural), deixando o resto das suas linhas como estavam;
- exclui a pasta `config\LamekEQ` (e a antiga `config\OpenAural`, se existir). Se o motor de áudio ainda tiver uma
  cópia do plugin carregada, ela pode não ser excluída até reiniciar; sem a linha `Include:`, ela deixa de ser
  aplicada;
- exclui o valor `LamekEQ` da chave `Run` (iniciar com o Windows).

O que fica no PC:

- `%APPDATA%\LamekEQ`: ajustes, perfis, caches, histórico auditivo e cabeças importadas. Apague-a à mão se quiser.
- `config.txt.antes-de-lamekeq`, se foi criado: a configuração de demonstração original do Equalizer APO.
- Equalizer APO e VB-CABLE, que têm os seus próprios desinstaladores.
- Perfis exportados, relatórios de diagnóstico na área de trabalho e instaladores baixados em `%TEMP%\LamekEQ-update`.
