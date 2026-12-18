# WatchBits 4.1

O WatchBits reúne as proteções e a inicialização do computador local. O executável funciona sozinho, sem instalação. Foi criado para Windows 10 e 11 de 64 bits em PCs Intel e AMD, com .NET Framework 4.8 e Windows PowerShell 5.1. O teste em hardware real usou Windows 11 e processador Intel. Os casos AMD e as mudanças de configuração foram simulados.

## Como usar

Abra `WatchBits.exe`. A navegação no topo segue **Proteções → Hardware → Inicialização → Tweaks**. As quatro páginas compartilham o cabeçalho e o rodapé. O seletor de idioma e de tema vale para as quatro. **Salvar relatório** fica no rodapé.

Se a conta tiver um token administrativo vinculado, o WatchBits pede autorização ao Windows. Cancele o pedido para abrir com as permissões atuais. O comando `WatchBits.exe --normal` pula a solicitação e mantém os privilégios de quem o iniciou. Uma conta padrão abre com seu próprio perfil. Para usar outra conta, clique em **Abrir como administrador** e confira o usuário no botão do rodapé. Aplicativos de inicialização, preferências pessoais e backups locais dependem da conta. O modo `--relatorio` não pede elevação.

Clique em **Sistema** ou na versão do Windows na primeira linha para abrir **Windows Update**. O atalho só abre a página de Configurações. Passe o mouse para consultar a versão, o tempo ligado e a indicação de reinício pendente.

Clique no processador, na memória, na placa-mãe, em uma GPU ou no driver para abrir **Hardware → Visão geral**. Os indicadores térmicos abrem **Hardware → Sensores**. A unidade do Windows abre **Hardware → Discos** e o plano de energia leva a **Tweaks → Energia e CPU**. Cada aba principal lembra a última seção visitada durante a sessão.

A leitura começa automaticamente. O total de processos é atualizado a cada três segundos, excluindo o processo ocioso de ID zero. Clique no contador para abrir o Gerenciador de Tarefas. Use F5 ou **Verificar agora** para atualizar as leituras locais. Em Inicialização, esse comando atualiza apenas a lista aberta. **Copiar relatório** e **Salvar relatório** registram as quatro proteções ou as linhas filtradas da lista de inicialização aberta. O contador do relatório corresponde à hora da coleta.

Abrir o painel e atualizar os dados são operações de leitura. Para aplicar mudanças, revise e confirme a operação. **Abrir como administrador** reabre o painel e exige selecionar a ação novamente. Se usar outra conta para elevar, as entradas e os backups de energia serão os da conta elevada.

## Idioma e aparência

Use **PT / EN** e o seletor de sol e lua no topo. A primeira abertura usa português e tema claro. A troca é imediata e salva as preferências em `%LOCALAPPDATA%\WatchBits\interface.ini` para a conta atual. O editor de perfis de CPU e os controles de VBS e HVCI acompanham essas escolhas.

O relatório TXT acompanha o idioma selecionado. O JSON mantém o esquema em português para compatibilidade e acrescenta o campo `Equipamento`. Nomes de dispositivos, identificadores dos perfis, algumas mensagens técnicas do script de CPU e textos do próprio Windows conservam o idioma original. O modo de console do script de CPU permanece em português.

Para atender um cliente, extraia o ZIP e leve apenas `WatchBits.exe` se preferir. Os perfis de CPU, o controle de VBS e HVCI e o ajuste de MPO funcionam no executável. A comparação de capturas usa o script do Gamer incorporado. O WatchBits cria uma cópia temporária exclusiva, confere seu conteúdo e tenta removê-la ao concluir a comparação. Pode rodar em um pendrive somente leitura e ignora scripts antigos na pasta do programa.

## Dados do computador

O cabeçalho agrupa os dados em três linhas. A primeira reúne Windows, processador, placa-mãe, BIOS e contador de processos. A segunda apresenta memória e armazenamento. A terceira reúne GPUs, drivers, energia, Secure Boot e TPM. O painel ajusta a escala em áreas de trabalho menores. Nomes compridos e placas adicionais podem ocupar mais espaço.

Cada coleta lê o equipamento local. O pacote portátil não inclui os dados de um computador já consultado. Para comparar instalações, use **Salvar relatório** antes de cada intervenção.

### Memória RAM

O título é sempre **Memória RAM** ou **Memory**. O valor reúne o total, a geração detectada, a distribuição dos módulos, a taxa configurada e os canais. O perfil XMP/EXPO aparece no mesmo campo quando aplicável. O painel omite a geração quando ela é desconhecida. A taxa configurada pelo firmware pode diferir da velocidade instantânea.

Passe o mouse sobre o bloco para consultar os slots, a capacidade de cada módulo, a tensão, o código da peça, as posições de intercalação e a origem da estimativa. O painel trata uma informação ausente como desconhecida.

- **Single Channel** indica um canal ocupado. **Dual Channel** indica dois canais com a mesma capacidade total por canal. Quatro módulos podem ocupar apenas dois canais. Dois módulos também podem estar no mesmo canal.
- **SMBIOS** indica que o firmware associou os canais aos dispositivos instalados pelas estruturas 17 e 37 da [especificação SMBIOS](https://www.dmtf.org/sites/default/files/standards/documents/DSP0134_3.7.1.pdf#page=130). A leitura é da distribuição física informada pelo firmware.
- **Provável** indica uma estimativa pelos nomes dos slots ou pela identificação de um único DIMM ou SO-DIMM. Os campos de intercalação do [Win32_PhysicalMemory](https://learn.microsoft.com/pt-br/windows/win32/cimwin32prov/win32-physicalmemory) são complementares. A profundidade de intercalação não informa a quantidade de canais.
- **2 canais assimétricos** indica capacidades totais diferentes. Não é possível afirmar que toda a capacidade opera em Dual Channel. Subcanais internos de um módulo DDR5 não são contados como dois módulos.
- **Canais não confirmados** aparece com rótulos ambíguos ou quando os dados não bastam. Esse resultado é possível em máquinas virtuais, notebooks com RAM soldada e firmwares com informações incompletas. Se o modo ativo for decisivo para o diagnóstico, confirme a leitura na UEFI ou no utilitário do fabricante.

O TXT e o JSON incluem a origem da leitura. O JSON preserva os campos anteriores e acrescenta `CanaisRam`, `QuantidadeCanaisRam`, `FonteCanaisRam` e `IntercalacaoRam` em `Equipamento`.

### Outros indicadores

- **Sistema** indica o tempo desde a inicialização do Windows. Um pedido de reinício do Windows Update ganha destaque no lugar do tempo ligado. Passe o mouse para ver ambos. Outros instaladores podem pedir reinício por caminhos diferentes.
- **BIOS e driver de vídeo** mostram mês e ano quando a data é válida. Um sinal de atenção aparece a partir de 24 meses para a BIOS e 12 para o driver. Com várias GPUs, vale a data mais antiga conhecida. Confira as versões no site do fabricante antes de considerar uma atualização. A comparação de idade é local.

- **GPUs habilitadas** mostra os adaptadores que o Windows informa como habilitados e sem erro. O tipo integrada ou dedicada aparece quando o DXCore permite confirmá-lo. Duas GPUs podem estar habilitadas sem que as duas estejam renderizando o jogo.
- **Unidade do Windows** usa a partição do sistema operacional para localizar o disco correto. Exibe a mídia, o barramento, a capacidade do disco e o espaço livre no volume do Windows. Passe o mouse para ver os demais discos. A primeira linha de cada disco mostra letras, modelo, tipo e capacidade. A segunda reúne espaço por volume, estado, temperatura e vida estimada quando disponíveis. Volumes sem letra ficam sem estimativa de espaço livre. O cabeçalho destaca volumes com menos de 10% livres e também a unidade do Windows abaixo de 10 GiB. Alertas de saúde aparecem separadamente. Controladores RAID, máquinas virtuais e alguns drivers podem limitar as informações.
- **Secure Boot** lê o estado da inicialização segura informado pelo Windows.
- **TPM** exibe a versão e o estado quando disponíveis. “Disponível” indica que o Windows reconheceu o TPM. “Não detectado” pode indicar ausência ou desativação no firmware. “Sem dados” indica que o WatchBits não conseguiu obter uma resposta conclusiva. Uma consulta com privilégios de administrador pode trazer mais detalhes.

### Hardware → Visão geral

A geração e a largura PCIe são as informadas pelo dispositivo na consulta. Atualize com F5 para repetir a leitura. A maior faixa de memória mapeada acima de 256 MiB é exibida como indício de BAR ampliado. Confirme ReBAR no painel do fabricante. A faixa por si só não confirma uso por um jogo. O diagnóstico X3D distingue grupos L3 iguais ou assimétricos, sem atribuir tarefas a chiplets. Cache de gravação, HPET, WPBT, Dynamic Tick e firmware permanecem em consulta.

- A seção **Windows · UEFI** informa a origem de cada valor. “Sem valor explícito” significa que a preferência ou política consultada está ausente. O padrão pode variar. A presença da tabela HPET não confirma que o Windows usa esse temporizador. A tabela WPBT não comprova execução de software. O BCD requer administrador e descreve as opções de inicialização. O cache de gravação corresponde ao dispositivo do Windows indicado pelo driver. Se o driver não responder, a indicação será “Sem dados”. Opções de firmware sem leitura confiável ficam marcadas para conferência na UEFI.

### Hardware → Sensores

O WatchBits consulta as fontes locais e o HWiNFO, quando presente, a cada dois segundos em qualquer aba. A atualização pausa ao minimizar a janela e volta ao restaurá-la. Se uma consulta demorar mais que o intervalo, o painel aguarda a conclusão sem acumular leituras. Passe o mouse sobre o indicador para conferir a hora e a origem.

A primeira linha do resumo mostra a temperatura da CPU e a rotação da ventoinha da CPU em RPM. A terceira linha mostra a temperatura da GPU. Quando nenhuma leitura da CPU está disponível, o atalho **Sensores** continua na primeira linha. O cabeçalho omite as leituras que o equipamento não fornece.

- A CPU prioriza a temperatura do pacote ou do chip. Se houver apenas núcleos individuais, o painel usa a maior leitura compatível. Zonas ACPI sem identificação ficam separadas.
- Para várias GPUs, o resumo usa a maior temperatura de núcleo entre as leituras da fonte prioritária. A dica detalha as leituras disponíveis por placa. Hot spot e memória da GPU ficam fora desse cálculo.
- O painel reconhece nomes como `CPU Fan`, `CPU_FAN` e `Processor Fan`. Um canal genérico como `Fan #1` permanece na lista. A ausência de leitura deixa o campo vazio. Um valor informado de **0 RPM** recebe destaque para conferir a curva de rotação, o conector e o tipo de refrigeração. Alguns equipamentos param a ventoinha em baixa carga.
- A partir de **90 °C na CPU** ou **85 °C na GPU**, o indicador fica âmbar. São referências de triagem do WatchBits. Confira os limites do modelo e a carga antes de concluir que existe um problema.
- O painel prioriza o HWiNFO ao vivo para cada indicador. Quando a leitura deixa de estar disponível, ele volta à amostra local compatível ou oculta o valor. O leitor local continua em atividade se o compartilhamento for interrompido.

### Hardware → Discos

Clique em **Unidade do Windows** ou acesse **Hardware → Discos**. O WatchBits consulta a unidade onde o Windows está instalado, mesmo quando seu número físico é diferente de zero. O estado do Windows vem de um disco físico identificado. “Saudável” nessa linha é a avaliação do Windows. “SMART OK” indica uma leitura SMART válida sem alerta crítico. Nenhum dos dois garante que a unidade continuará funcionando.

- Em NVMe, o painel consulta o [registro de saúde](https://learn.microsoft.com/en-us/windows/win32/api/nvme/ns-nvme-nvme_health_info_log) pelo Windows. Quando o driver fornece os [contadores de confiabilidade](https://learn.microsoft.com/en-us/windows-hardware/drivers/storage/msft-storagereliabilitycounter), eles também podem oferecer temperatura, desgaste ou horas de uso. A disponibilidade varia por dispositivo e permissão.
- Para SSDs com desgaste conhecido, a estimativa de vida restante corresponde a 100% menos o percentual consumido, com mínimo de zero. O desgaste real informado pode passar de 100%. O valor estima a resistência à gravação. Não indica dias de uso ou uma data de falha. Leituras desconhecidas ficam em branco ou indisponíveis. O WatchBits não calcula vida útil percentual para HDs mecânicos.
- Ao passar o mouse sobre **Unidade do Windows** ou abrir **Discos**, o painel tenta completar leituras ausentes de discos SATA secundários com mapeamento físico confirmado. Ele usa `smartctl -j -n standby -i -H -A`, confere o modelo e compartilha o resultado entre as duas visualizações até a próxima coleta. O modo de espera pode impedir a consulta. “Leitura parcial” indica uma resposta incompleta ou um problema de verificação. Os valores disponíveis ficam visíveis e merecem confirmação.
- Para uma segunda leitura da unidade do Windows, clique em **Consultar smartctl**. O [smartctl 7.5](https://github.com/smartmontools/smartmontools/releases/tag/RELEASE_7_5) integrado usa uma cópia temporária verificada por SHA-256. A consulta `-j -a /dev/pdN` usa o número da unidade do Windows. O WatchBits remove a cópia ao terminar. Políticas que impedem a execução em TEMP podem bloquear essa consulta. **Outro EXE…** permite escolher e confirmar uma cópia externa confiável de smartctl.exe com suporte a JSON. O processo herda os privilégios do WatchBits.
- O painel lê os campos estruturados do smartctl, inclusive `endurance_used.current_percent` quando disponível para SSD. Atributos brutos de fabricantes ficam fora do cálculo. A consulta é bloqueada para RAID, discos virtuais, Storage Spaces e unidades sem mapeamento direto.
### Fontes de leitura e licenças

- O [LibreHardwareMonitorLib 0.9.6](https://github.com/LibreHardwareMonitor/LibreHardwareMonitor/releases/tag/v0.9.6) funciona em um processo auxiliar do próprio WatchBits, sem janela. A mesma instância atende às leituras periódicas e encerra ao fechar o painel. A biblioteca e as dependências são carregadas em memória. As leituras de CPU, placa-mãe e GPU dependem do modelo, das permissões e dos drivers. Alguns sensores da CPU e do controlador de ventoinhas da placa-mãe exigem o [PawnIO](https://github.com/LibreHardwareMonitor/LibreHardwareMonitor/blob/v0.9.6/LibreHardwareMonitorLib/PawnIo/PawnIo.cs) já presente. O rodapé de Sensores indica o estado do driver quando o Windows o informa. Mesmo em execução, o driver depende do suporte à placa. O WatchBits não distribui, instala ou remove o PawnIO. O [instalador oficial](https://github.com/namazso/PawnIO.Setup/releases/tag/2.2.0) prevê operações que exigem reinicialização. Não é possível garantir a remoção imediata em todos os PCs.
- As temperaturas ACPI são zonas definidas pelo firmware. O painel as exibe separadamente. Quando faltam informações, o WatchBits também pode consultar a [NVML](https://docs.nvidia.com/deploy/nvml-api/latest/api/group__nvmlDeviceQueries.html) instalada pelo driver NVIDIA ou sensores publicados em WMI pelo LibreHardwareMonitor e pelo Open Hardware Monitor. Passe o mouse sobre um valor para conferir a fonte. A NVML pode informar um alvo em RPM ou percentual. Zero e leitura ausente são situações diferentes.
- **F5** faz uma nova coleta local. Salve o relatório antes de atualizar para conservar a consulta do smartctl. O JSON inclui `Equipamento.Saude`, `Equipamento.Sensores`, `Equipamento.AmostraLocal`, `Equipamento.MonitorIntegrado`, `Equipamento.PawnIO`, `Equipamento.EstadoPawnIO`, `Equipamento.Discos`, `Equipamento.MinutosLigado` e `Equipamento.ReinicioWindowsUpdate`. O modo `--relatorio` usa os dados nativos dos discos e dispensa o smartctl. O WatchBits não instala drivers, não controla ventoinhas e não exige internet para consultar os sensores.
- O botão **Licenças…** salva um novo ZIP com avisos, licenças e fontes. Veja [Componentes de terceiros](TERCEIROS.md). O comando `WatchBits.exe --licencas avisos.zip` exporta o mesmo material sem solicitar elevação.

### HWiNFO portátil

Para levar a um PC de cliente, coloque `WatchBits.exe` e sua cópia autorizada de `HWiNFO64.exe` na mesma pasta. O arquivo `HWiNFO64.INI` é opcional. O WatchBits cria uma configuração inicial quando o arquivo não existe. O `smartctl.exe` já está embutido e dispensa uma cópia externa.

- Se o HWiNFO já estiver aberto, deixe a janela de sensores ativa, mesmo minimizada. Em **Settings → General**, marque **Shared Memory Support**. O WatchBits não muda as opções dessa instância nem a encerra. A leitura reaparece automaticamente na aba **Sensores** quando o compartilhamento volta.
- Para iniciar junto com a interface do WatchBits, coloque sua cópia do [HWiNFO Portable](https://www.hwinfo.com/download/) em uma pasta confiável e gravável ao lado do WatchBits. O painel prefere `HWiNFO64.exe` e aceita `HWiNFO32.exe` na ausência dele. Confere o nome original, a versão mínima 7.0 e a assinatura REALiX com as informações de confiança disponíveis localmente. Falha de assinatura impede o início automático. Se o Windows exigir elevação, abra o WatchBits como administrador.
- Ao iniciar a cópia local, o WatchBits prepara o INI ao lado dela para abrir somente os sensores, minimizar a janela, pular as boas-vindas e desligar a busca por atualizações estáveis e beta. Se precisar editar um INI, guarda o primeiro original em `.ini.watchbits.bak`. Habilita o compartilhamento quando ainda não configurado. Se estiver explicitamente desligado, habilite-o no HWiNFO. Confira as configurações [SensorsOnly=1](https://www.hwinfo.com/forum/threads/prevent-opening-main-window-when-open-sensor-window.6008/) e [SensorsSM=1](https://www.hwinfo.com/forum/threads/settings-tab-not-opening.11030/) em `[Settings]`. O início automático só é tentado ao abrir a interface. Fechar o monitor durante a sessão não provoca reinício automático. A versão do programa, licenças e políticas do Windows podem exigir interação.
- A cada dois segundos, enquanto a janela estiver visível, o WatchBits consulta a [memória compartilhada](https://www.hwinfo.com/forum/threads/important-changes-to-hwinfo64-coming-soon.7092/). A primeira medida é a atual e a segunda é a máxima da sessão do HWiNFO, quando fornecida. Passe o mouse para identificar a fonte. O painel resume os núcleos quando há uma leitura do pacote. Os relatórios preservam as leituras individuais compatíveis. O cabeçalho usa os valores atuais da CPU, GPU e ventoinha. F5 em Hardware repete o inventário completo, incluindo os discos. As consultas periódicas de temperatura e rotação não executam o smartctl.
- Leituras vencidas, interrompidas ou incompatíveis saem da tela. A edição gratuita de 64 bits limita o compartilhamento a 12 horas e pode exigir reativação manual. O WatchBits não reinicia o monitor para renovar esse limite. O JSON inclui `EstadoHWiNFO`, `AmostraHWiNFO` e `Sensores[].Maximo` em `Equipamento`. O comando `--relatorio` usa apenas uma sessão que já esteja compartilhando dados.
- O HWiNFO usa driver próprio. Ao sair, o painel solicita o fechamento apenas da instância iniciada por ele. Confira a bandeja se o HWiNFO estiver configurado para minimizar ao fechar. O [licenciamento](https://www.hwinfo.com/licenses/) rege o uso em clientes. A [redistribuição em um pacote](https://www.hwinfo.com/files/license.pdf) exige autorização do fabricante. O ZIP do WatchBits não contém o HWiNFO.

### Detalhes do equipamento

- **Placa-mãe e BIOS** mostra o modelo e a versão. Passe o mouse sobre o valor para ver o fabricante, a versão completa e a data da BIOS.
- **XMP / EXPO** indica o perfil somente se houver um valor explícito de firmware reconhecido. A consulta inclui interfaces WMI compatíveis de Lenovo, Dell e HP. A disponibilidade varia por modelo. Quando o Windows não recebe essa informação, aparece **Não confirmado**. Em uma placa sem esse suporte, verifique a opção de perfil de memória na UEFI. A frequência e a tensão podem ser iguais em um ajuste manual e em um perfil. Veja [Intel XMP](https://www.intel.com/content/www/us/en/gaming/extreme-memory-profile-xmp.html), [AMD EXPO](https://www.amd.com/en/products/processors/technologies/expo.html) e [Win32_PhysicalMemory](https://learn.microsoft.com/en-us/windows/win32/cimwin32prov/win32-physicalmemory).
- **Driver de vídeo** exibe a versão comercial por GPU habilitada. Ao passar o mouse sobre a versão, você vê o nome da placa, o número completo do Windows, a data do driver e as telas ativas. A tela principal aparece primeiro.
  - Para NVIDIA, o painel segue a [numeração da fabricante](https://www.nvidia.com/en-gb/drivers/drivers-faq/). Por exemplo, 32.0.16.2147 aparece como **NVIDIA 621.47**.
  - Para AMD, o painel consulta a versão Radeon Software na chave do dispositivo ativo. Quando a edição está identificada, pode mostrar **Adrenalin 25.3.1**, por exemplo. Essa edição foi distribuída com a versão Windows 32.0.13031.3015, conforme as [notas da AMD](https://www.amd.com/en/resources/support-articles/release-notes/RN-RAD-WIN-25-3-1.html). Trata-se de um exemplo da AMD, sem relação com a versão 621.47 da NVIDIA.
  - Se a versão comercial estiver ausente, não puder ser confirmada ou divergir do driver ativo, o painel conserva a versão técnica do Windows. A leitura NVIDIA foi validada em uma RTX 4070 e os casos AMD foram simulados.
  - O TXT traz as duas numerações quando disponíveis. O JSON mantém `Equipamento.Drivers` e acrescenta `Equipamento.DriversVideo` com os campos de cada GPU.
- **Plano de energia** identifica o esquema ativo do Windows. A leitura acompanha o esquema clássico, que pode coexistir com o seletor de modo de energia do Windows 11.

## Tweaks → Energia e CPU

Clique em **Energia e CPU** na terceira linha ou abra **Tweaks → Energia e CPU**. O editor funciona no corpo do painel e preserva o rascunho ao trocar de aba ou idioma. F5 renova as leituras e pede confirmação antes de descartar edições manuais pendentes. **Opções de energia** abre o painel clássico do Windows.

O topo separa o plano clássico, o modo efetivo informado pelo Windows e a alimentação no momento da consulta. A linha **Ao vivo** atualiza a cada dois segundos enquanto a seção estiver visível. Para cada classe, ela mostra os núcleos físicos e quantos dos processadores lógicos estão estacionados. Em Intel com classes 0 e 1, as letras E e P indicam a classificação por eficiência relatada pelo Windows. O sistema pode estacionar somente parte das threads de um núcleo.

- **Modo de energia** (Windows Power Mode) usa a preferência do Windows na tomada ou bateria quando a API estiver disponível. A linha superior mostra o modo efetivo. Ele pode diferir da preferência por causa do plano, das políticas ou de outras condições do sistema. Em sistemas sem a API, consulte **Energia do Windows ↗**. O modo é independente do editor de planos.
- **Plano ativo** exibe valores configurados para tomada e bateria. A coluna de bateria também pode existir em desktops. EPP menor indica preferência por desempenho. O mínimo de núcleos não estacionados define um limite do plano. Para ver o comportamento instantâneo, use a linha ao vivo. O mínimo da CPU em 100% não confirma frequência máxima. Firmware, driver e modo de energia podem influenciar o resultado.
- **Intervalo de verificação de desempenho da CPU** (`PERFCHECK`) usa milissegundos. Os limiares para um estado ocioso mais leve (`IDLEDEMOTE`) e mais profundo (`IDLEPROMOTE`) usam porcentagens. Em **Perfis e ajustes**, escolha os valores de tomada e bateria separadamente. Os campos dependem dos limites informados pelo Windows. Se quiser alterar só esses valores, selecione o plano atual como base, use o perfil **Personalizado** e confira as diferenças em **Revisar**.
- **Comparar** usa o plano ativo e outro plano instalado. Escolha a alimentação e desmarque **Só diferenças** para ver todos os índices, inclusive os que não se aplicam ao processador presente. Passe o mouse sobre uma linha para conferir os identificadores. Valores ausentes ficam fora da contagem de diferenças. Em Intel com duas classes 0 e 1 há um exemplo Gaming e em Intel com uma classe 0 há um exemplo HTPC. Os exemplos comparam somente valores da tomada e não constituem recomendações para todo PC. Máquinas AMD mantêm a comparação entre planos reais.
- **Planos** identifica cada esquema pelo início do GUID. Dois planos só aparecem juntos se a leitura estiver completa e as chaves e valores coincidirem tanto na tomada quanto na bateria. Passe o mouse sobre a linha para ver o GUID completo.

Na tela de proteções, **Salvar relatório** inclui o diagnóstico. O TXT registra a leitura pontual. No JSON, `EnergiaCpu` inclui o instante, a topologia, os planos, os grupos equivalentes, as preferências e os índices brutos de `ValoresAtivosACDC` em pares na ordem tomada e bateria. O relatório não guarda uma série temporal. Em um atendimento, registre uma leitura antes e outra depois de uma mudança.

### Perfis e ajustes

O campo **Base** começa no plano Equilibrado (Balanced) instalado, identificado pelo GUID independentemente do idioma. Se a leitura desse plano estiver ausente ou incompatível, o WatchBits avisa e usa o ativo. A lista oferece planos completos com o mesmo conjunto de parâmetros do ativo. O seletor altera somente o rascunho.

A base fornece os valores da tomada. A bateria e a exigência de desbloqueio após suspensão conservam os valores do plano ativo. Trocar a base ou o perfil refaz a proposta. Em **Personalizado** é possível ajustar tomada e bateria separadamente. **Recomeçar** retorna à base selecionada. **Revisar** mostra todas as diferenças com o plano ativo, inclusive as herdadas da base e índices ocultos. Confira especialmente os temporizadores de tela, suspensão e disco. Cancele para sair sem gravar.

| Perfil | Proposta para testar |
| --- | --- |
| Gaming | Em Intel com classes 0 e 1, EPP 25% e 10% respectivamente e mínimo de 100% de P-cores não estacionados. Nas demais topologias, EPP 15% e estacionamento preservado. |
| Uso diário | EPP 50%, com 25% na classe 1 de Intel híbrido. |
| Eficiência | EPP 75% e economia máxima de link PCIe quando disponível. |
| HTPC | EPP 25%. Em Intel com uma única classe 0, mínimo de 100% de núcleos não estacionados. |
| Baixa latência | Em Intel com classes 0 e 1, EPP 10% e 0% respectivamente, núcleos não estacionados. Nas demais topologias, EPP 0%. Desliga a suspensão seletiva USB na tomada. |
| Desempenho | EPP 10%, boost agressivo e economia do link PCIe desligada. |
| Mídia | EPP 60%, boost habilitado e economia moderada do link PCIe. |
| Padrão Windows | Usa a base Equilibrado instalada, com as regras de preservação descritas acima. Se alguém já personalizou esse plano, as personalizações permanecem. Não recria planos de fábrica. |

Os perfis são pontos de partida experimentais. Confira todas as diferenças na prévia e avalie desempenho, consumo e temperatura na carga de trabalho do cliente. O editor oferece opções que o Windows informa no computador e omite classes não detectadas. Os perfis gerais de AMD preservam o estacionamento e o agendamento. Em CPUs identificadas como X3D, o editor também omite os campos manuais de estacionamento e agendamento entre classes. O modo efetivo do Windows, opções da UEFI e ajustes de segurança ficam fora dos perfis de energia.

### Cópia, ativação e retorno

1. Se a leitura do plano ativo estiver incompleta, atualize com F5. A edição exige leitura completa. Confira os valores de mínimo e máximo para cada classe e alimentação.
2. Ao confirmar, o WatchBits duplica a base selecionada, grava as diferenças na cópia inativa e lê os valores de volta. Se já houver um plano equivalente, a prévia oferece ativá-lo. **Planos → Ativar** permite selecionar outro plano instalado. Tanto a base como o plano anteriormente ativo permanecem instalados.
3. Antes de ativar, o aplicativo salva um JSON com o identificador e os pares de valores de tomada e bateria em `%LOCALAPPDATA%\WatchBits\Energia`. Com privilégios de administrador, também exporta o arquivo nativo `.pow`. Se o backup falhar, a troca é interrompida. A pasta fica no PC consultado. Para abri-la, use **Planos → Backups**.
4. Após a ativação, a leitura precisa coincidir com a prévia. Se falhar, o WatchBits tenta reativar o original se o destino ainda estiver ativo. Somente uma cópia recém-criada pela operação que falhou pode ser descartada automaticamente.
5. Em **Planos → Restaurar**, confirme o plano anterior na mesma conta e no mesmo computador, inclusive após reabrir o aplicativo. O JSON permite conferir a identidade e os valores do plano instalado. Se alguém o removeu ou alterou, a restauração automática fica indisponível. O JSON não recria um plano removido. O arquivo `.pow` é uma cópia nativa adicional para recuperação manual. A restauração mantém a cópia de teste instalada.

Algumas políticas de clientes podem impedir a criação ou a troca de planos. Se o Windows negar acesso, use **Abrir como administrador** no painel principal com a conta autorizada. Consulte o [roteiro de teste em outro PC](TESTE-4.1.md).

### Por aplicativo

Crie os planos desejados em **Energia e CPU**. Em **Energia e CPU → Por aplicativo**, escolha um plano instalado, adicione o executável e confira a lista antes de iniciar a sessão. Dois programas com o mesmo nome em pastas distintas podem ter regras diferentes. O WatchBits não abre os executáveis. As regras ficam apenas na memória e não instalam serviços.

Mantenha o WatchBits aberto ou minimizado. A sessão continua ao mudar de página. Use **Por aplicativo → Parar e voltar** antes de editar planos. Na tomada, duas observações consecutivas do aplicativo em primeiro plano acionam a regra. A troca afeta o PC inteiro. Ao mudar para um programa sem regra, usar bateria ou encerrar normalmente a sessão ou o WatchBits, o WatchBits procura restaurar o plano inicial. Se outro programa mudar o plano, o WatchBits para de atuar. Encerramento forçado ou perda de energia pode impedir o retorno. Nesse caso, confira o plano inicial salvo na pasta de backups e selecione-o em **Planos → Ativar**.

## Tweaks → Windows

Use **Tweaks → Windows** para configurar os ajustes individuais. A lista mostra a preferência lida, o original, a sugestão quando houver e o momento de atualização. Passe o mouse pelo nome para ver a finalidade. Selecione um valor e confirme **Aplicar**. **Restaurar** recupera o estado anterior à primeira alteração feita pelo WatchBits nessa conta, inclusive a ausência de valor explícito.

- **Jogos e processamento** inclui Modo de Jogo, HAGS, prioridade de programas ou serviços, Game DVR e gravação em segundo plano. Para o HAGS, confira o suporte e o estado efetivo por GPU depois de reiniciar. Os ajustes globais exigem elevação. Políticas de captura detectadas são respeitadas.
- **Multi-Plane Overlay (MPO)** fica logo abaixo de HAGS. **Gamer → Ajustar MPO** leva à mesma linha. O indicador mostra a preferência global do Windows. O uso de sobreposições em uma cena depende do [hardware e do driver](https://learn.microsoft.com/en-us/windows-hardware/drivers/display/multiplane-overlay-support). O WatchBits não mede esse uso.
- **Aplicativos e aparência** inclui transparência e a política do Edge em segundo plano para a conta atual. O Edge pode exibir a indicação de navegador gerenciado. O WatchBits preserva políticas já detectadas.

Os originais ficam em `%LOCALAPPDATA%\WatchBits\Tweaks` da conta que aplicou cada mudança. O aplicativo grava apenas o ajuste confirmado e lê o valor de volta. Se falhar, tenta desfazer a gravação. Volte à mesma conta para restaurar. Uma política corporativa ou atualização do Windows pode prevalecer sobre um valor do registro.

Para investigar cintilação, selecione **Desativado** na linha de MPO, confirme **Aplicar** e reinicie. Compare o mesmo aplicativo e monitor. Desativar MPO pode aumentar o consumo de energia. **Restaurar** recupera a preferência original, inclusive se o recurso já estava desativado antes do teste. **Padrão do Windows** devolve a decisão ao sistema. Reinicie após cada mudança.

O ajuste corresponde aos [arquivos de configuração publicados pela NVIDIA](https://nvidia.custhelp.com/app/answers/detail/a_id/5157). Em `HKLM\SOFTWARE\Microsoft\Windows\Dwm`, o valor DWORD `OverlayTestMode` igual a 5 indica desativação solicitada. O padrão corresponde à ausência do valor. Outros valores e tipos ficam bloqueados para edição.

## CTT WinUtil

Clique em **CTT WinUtil** no rodapé e confirme. O Windows pode pedir autorização de administrador. A janela do Windows PowerShell abre antes da consulta à [última versão estável do projeto](https://github.com/ChrisTitusTech/winutil/releases/latest). O PowerShell mostra a versão, baixa `winutil.ps1`, confere o tamanho e o SHA-256 publicado pelo GitHub e inicia a interface do WinUtil sem aplicar perfis automaticamente.

Em caso de falha de rede, confira a conexão, o proxy e os bloqueios de saída HTTPS do `powershell.exe` no Windows Firewall Control, se instalado. A consulta usa `api.github.com`, `github.com` e os servidores de arquivos do GitHub. Se houver erro HTTP, confira também a disponibilidade da versão e o limite da API. Se faltar o hash ou a validação falhar, o WinUtil não é executado. O WatchBits oferece um link para a página oficial. O programa não cria regras de firewall nem altera a política de execução.

## Perfis de CPU

Abra **Proteções → Mitigações de CPU → Gerenciar perfis de CPU**. O editor roda dentro do WatchBits, inclusive em PCs com a política `Restricted`. A abertura, a prévia, o relatório, a aplicação e os backups usam código nativo do aplicativo e dispensam o Windows PowerShell. A política de execução do cliente permanece intacta.

- O editor filtra o catálogo de 12 perfis para o processador Intel ou AMD identificado. O lado direito compara as preferências salvas com a seleção. **Em vigor nesta inicialização** mostra a leitura do kernel. É possível ter preferências salvas que ainda dependem de reinicialização.
- Escolha **Padrão do Windows** sozinho ou combine outros perfis compatíveis. A seleção substitui o conjunto de preferências. Confira a prévia e as opções em vermelho, que reduzem a proteção. O programa não garante ganho de desempenho. Consulte [KB4073119](https://support.microsoft.com/help/4073119).
- **Relatório TXT** exporta as preferências, a prévia, quando disponível, e as mitigações lidas. Para alterar configurações, use **Abrir como administrador** no rodapé e selecione o perfil novamente. A elevação não aplica a seleção.
- **Criar backup** salva o estado atual. **Revisar e aplicar** e **Restaurar** exigem confirmação e um backup prévio verificado. O programa cancela a gravação se a configuração mudar durante a revisão. Reinicie manualmente e confira o estado das mitigações.
- Os backups ficam em `%ProgramData%\MitigacoesEspeculativas\Backup`. A versão 3.6 preserva as cópias antigas. O editor lista pares de arquivos de memória e virtualização da versão 3.5.1 e confere os proprietários, permissões, tipos e valores antes de restaurar. Não importa arquivos de Registro arbitrários.
- O script independente `WatchBits-CPU.ps1` continua no código-fonte para quem usa o console ou o módulo Microsoft SpeculationControl. O executável não inclui esse script. A consulta nativa do kernel permanece disponível sem o módulo.

## Tweaks → Gamer

**Perfil Gamer** mostra a preferência atual, a proposta e as restrições de cada ajuste. Quando aplicáveis, o perfil sugere ativar o Modo de Jogo, desativar as capturas e a gravação em segundo plano e usar Melhor desempenho na tomada. Essas mudanças podem afetar a gravação, o consumo e a temperatura. O perfil mantém o HAGS. O MPO começa desmarcado e é opcional para diagnóstico. As opções indisponíveis trazem o motivo na última coluna.

Confira as marcas e clique em **Revisar**. A prévia inclui apenas a seleção. O WatchBits verifica todos os itens antes da primeira gravação e confere cada valor gravado. Se alguma etapa falhar, ele para e informa quais itens foram concluídos. Para desfazer, abra **Restaurar…**, escolha os itens e revise os originais da conta. Os backups são compartilhados com os ajustes individuais, inclusive os feitos fora do perfil.

Na linha **Plano de energia**, **Revisar** prepara o perfil Gaming a partir do Equilibrado instalado quando compatível. Confira a base e as diferenças antes de ativar. Em modo de restauração, esse atalho abre **Planos** para consultar o plano anterior. As ações de proteção continuam separadas do perfil.

**Tela e gráficos** mostra o plano de energia e os modos de tela da última coleta. Use **Telas** para conferir a frequência no monitor do jogo. Em **Gráficos**, confira a GPU preferida do executável e, se o jogo for compatível, as [otimizações para jogos em janela](https://support.microsoft.com/en-us/windows/hardware/display-graphics/optimizations-for-windowed-games-in-windows-11). Em **Capturas**, revise a gravação de replays em segundo plano. **Energia** abre os planos disponíveis. Os atalhos abrem as telas do Windows para você escolher os ajustes.

**Revisar CPU** leva à página de proteções sem aplicar mudanças. Use F5 para renovar os dados. **Comparar antes e depois** mostra os resultados na página Gamer. Nessa página, somente a comparação de capturas usa o script `Windows-Gamer.ps1`. O CFG ainda usa o módulo ProcessMitigations do Windows PowerShell em Proteções.

### Teste de virtualização

**Proteções → VBS** e **Gamer** oferecem o mesmo teste de VBS e Integridade da Memória (HVCI). O teste e a restauração usam WMI e o Registro diretamente, sem executar PowerShell ou mudar políticas de execução. Em Proteções, confira as preferências locais e os indicadores de execução separadamente.

1. Registre o estado das proteções e faça as capturas de referência com a mesma cena, resolução e limite de FPS.
2. Use **Abrir como administrador** no WatchBits, depois **Gamer**. O botão de teste só fica disponível com VBS em execução e sem bloqueios detectados.
3. Em **Desativar VBS e HVCI**, confira os dois valores antes de confirmar. Isso reduz o isolamento do kernel e pode impedir a abertura de jogos com anticheat. O WatchBits salva e verifica as duas preferências antes de solicitar a desativação.
4. Reinicie manualmente e confira os indicadores em **Gamer**. Se o Windows ainda informar VBS ou HVCI configurado ou ativo, o pedido local não bastou. O WatchBits respeita as restrições detectadas e preserva a proteção da LSA, o Credential Guard, o CFG e as mitigações de CPU.
5. Para voltar, use **Restaurar VBS e HVCI**, confira a prévia, confirme e reinicie. O WatchBits recupera as duas preferências, inclusive valores originalmente ausentes. Ele só apaga o backup após verificar ambas. Se houver uma interrupção, confira a prévia novamente antes de concluir a restauração.

O backup deste PC permanece em `HKLM\SOFTWARE\Vigia\GamerV1`, no valor `EstadoOriginal`. A 4.1 reconhece e grava o mesmo formato v1 da 3.6. Abra o WatchBits no computador do teste para restaurar uma cópia anterior. Políticas detectadas, bloqueios, outros serviços dependentes, cópias inválidas e conflitos com mudanças externas impedem a operação. O relatório registra a presença da cópia sem incluir seu conteúdo.

### Como medir

Selecione **Comparar antes e depois**. Use o mesmo número de capturas do [PresentMon](https://github.com/GameTechDev/PresentMon/blob/main/README-ConsoleApplication.md) para cada etapa, de preferência três ou mais. Selecione um jogo e uma única fila de apresentação por CSV. São necessários Application, ProcessID, SwapChainAddress e MsBetweenPresents. Cada arquivo deve conter ao menos 500 intervalos positivos e 30 segundos de dados. A diferença entre as durações não pode ultrapassar 10%.

O FPS de cada arquivo é 1000 dividido pelo intervalo médio em milissegundos entre chamadas de apresentação. O P99 é o percentil 99 desses intervalos. Um P99 mais alto sugere pior regularidade. O comparador mostra a mediana de cada grupo. O limite de 3% é uma heurística de triagem, sem garantia de significância estatística. Verifique também estabilidade, erros ao iniciar e compatibilidade com o anticheat. O WatchBits não instala o PresentMon.

 [Documentação do VBS e da integridade da memória](https://learn.microsoft.com/en-us/windows/security/hardware-security/enable-virtualization-based-protection-of-code-integrity) · [Requisitos do Vanguard](https://support-leagueoflegends.riotgames.com/hc/en-us/articles/49277523219859-Error-VAN-RESTRICTION-5)

## Antes de ajustar

Salve as leituras que pretende comparar. Anote o tipo de início anterior de cada serviço para poder restaurá-lo. Os relatórios são registros de consulta. O WatchBits não os importa como cópias de restauração.

- Em **Proteções**, o botão do Defender abre a Segurança do Windows. O painel não instala o Defender Control. O botão do CFG abre a proteção contra exploits.
- Em **VBS**, **Ativar VBS** e **Usar padrão** afetam somente a preferência local de VBS. A desativação e a restauração do teste abrangem VBS e HVCI juntos.
- Em **Inicialização → Aplicativos**, as chaves Run do usuário e do computador, inclusive a área de 32 bits do computador, e as pastas Inicializar usam as preferências StartupApproved. O WatchBits reconhece os formatos binários usuais e preserva o comando e o atalho. O formato pode variar entre versões do Windows. Use **Apps de inicialização** para aplicativos empacotados e outras entradas geridas pelo Windows. As entradas RunOnce e de política são informativas.
- **Serviços** mostra os modos de início e o estado atual. Para os serviços elegíveis, escolha Automático, Manual ou Desativado. Manual permite que um programa, dependência ou gatilho inicie o serviço. Desativado impede novas inicializações e pode afetar dependentes. Nenhuma opção encerra um serviço em execução. Serviços de sistema, com atraso ou identificados como sensíveis são encaminhados ao console do Windows.
- **Tarefas** abre com os gatilhos de boot, logon e mudança de sessão. Use **Todas as tarefas** para consultar as demais. A alteração de uma tarefa elegível vale para todos os gatilhos dela. As tarefas do Windows, sem gatilhos iniciais ativos ou com ações especiais ficam para o Agendador. A permissão efetiva depende da tarefa.

A coluna **Ajuste** indica se a ação é direta, requer elevação ou abre a ferramenta nativa. O botão **Autoruns** abre a página da Microsoft para outros locais de inicialização, como extensões do Explorer e drivers. A lista do painel não representa todas as formas de inicialização do Windows.

## O que os resultados significam

- **Microsoft Defender** consulta o serviço, o modo, o antivírus, a proteção em tempo real, o bloqueio de adulterações e as assinaturas. Os nomes da Central de Segurança indicam apenas o registro dos produtos. Confira o provedor ativo em Segurança do Windows → Proteção contra vírus e ameaças → Gerenciar provedores.
- **Proteção da LSA** aparece como ativa quando o Windows registra o [evento Wininit 12, nível 4](https://learn.microsoft.com/pt-br/windows-server/security/credentials-protection-and-management/configuring-additional-lsa-protection) nesta inicialização. Sem confirmação no log do Sistema, o painel mostra **Não confirmado**.
- **VBS** usa Win32_DeviceGuard. O valor 0 indica que o recurso está desativado. Com 1, o recurso está configurado e parado. Com 2, está em execução. A integridade da memória e o Credential Guard têm indicadores próprios.
- **Mitigações de CPU** usa as classes 201 e 196 de NtQuerySystemInformation. A leitura inclui Spectre v2, Meltdown e SSBD. Para Intel, inclui BHB, MDS, MMIO, GDS e RFDS. Para AMD, inclui Retbleed, SRSO e divisão por zero. Os indicadores seguem a interpretação do SpeculationControl 1.0.19 nas verificações cobertas. O estado global do SSBD pode diferir do estado de cada processo. Uma proteção dispensada indica que o Windows ou o hardware não exige aquela mitigação. As leituras dependem da versão do Windows, do hardware e dos dados expostos pelo hipervisor. A lista não cobre todas as falhas de CPU nem verifica a versão do firmware.
- **Control Flow Guard** usa `Get-ProcessMitigation -System` para a política global e `-FullPolicy` para as regras por aplicativo. `NOTSET` no sistema indica o padrão ativo para programas compatíveis. O painel lista as regras explícitas, com as que desativam o CFG primeiro. Nomes e caminhos identificam as regras cadastradas, mesmo com o aplicativo fechado. A lista não mede a execução de cada processo. Se a consulta falhar, o painel mostra **Consulta indisponível**. Confira os caminhos nos relatórios TXT e JSON antes de compartilhá-los.
  - **Desativar CFG global** reduz a proteção dos aplicativos compatíveis do PC. **Ativar CFG global (padrão)** remove a desativação e restaura `NOTSET`, ativo por padrão. O botão requer administrador e confirmação. As regras por aplicativo são preservadas.
  - O WatchBits confere o estado antes da alteração e relê o resultado. Se a leitura global falhar ou se o programa detectar uma política de gerenciamento da proteção contra exploits, fica disponível o atalho para a Segurança do Windows. Reabra os aplicativos afetados depois da mudança. Consulte [Set-ProcessMitigation](https://learn.microsoft.com/en-us/powershell/module/processmitigations/set-processmitigation?view=windowsserver2025-ps).

## Gerar arquivo pelo PowerShell

Na pasta do executável, execute um dos comandos. Um destino já existente será substituído.

~~~powershell
.\WatchBits.exe --relatorio ".\relatorio.txt" | Out-Null
.\WatchBits.exe --relatorio ".\relatorio.json" | Out-Null
~~~

O código de saída 0 indica gravação concluída, inclusive quando há indicadores indisponíveis. O código 1 indica erro de execução ou gravação. O código 2 indica argumentos inválidos. O relatório inclui a versão do sistema, o processador, a memória, as GPUs habilitadas, a unidade do Windows, Secure Boot, TPM, os nomes de antivírus registrados e a hora local.

## Compilar e testar

Para usar o WatchBits em um cliente, leve apenas o EXE. Para compilar a partir do código-fonte, prepare os componentes no computador de desenvolvimento. O script baixa os arquivos oficiais, verifica os hashes e usa o 7-Zip para extrair o smartctl sem executar o instalador. Ajuste o caminho do 7-Zip se necessário.

~~~powershell
.\Componentes.ps1 -SeteZip "C:\Program Files\7-Zip\7z.exe"
.\Compilar.cmd
~~~

O compilador do .NET Framework gera WatchBits.exe. Para manter o executável da pasta principal, use `Compilar.cmd portatil` e procure `bin\4.1\WatchBits.exe`. As compilações seguintes usam os recursos em `bin\deps32`. Para reproduzir os testes de interpretação e de interface, execute na pasta do código-fonte os comandos abaixo.

~~~powershell
.\Compilar.cmd testes
.\Compilar.cmd interface
~~~

O primeiro comando testa a interpretação dos indicadores, a triagem de versões do WinUtil e a verificação de integridade sem baixar scripts. Ele usa dados simulados para cenários como duas GPUs habilitadas e uma terceira desabilitada. O segundo testa a interface, o idioma e os filtros usando entradas fictícias. Nenhum deles modifica a inicialização do computador.

## Documentação da Microsoft

- [Preferência de modo de energia na tomada](https://learn.microsoft.com/en-us/windows/win32/api/powrprof/nf-powrprof-powersetuserconfiguredacpowermode) e [na bateria](https://learn.microsoft.com/en-us/windows/win32/api/powrprof/nf-powrprof-powersetuserconfigureddcpowermode)
- [Configurações do Windows 11](https://learn.microsoft.com/en-us/windows/apps/develop/settings/settings-windows-11) e [Edge em segundo plano](https://learn.microsoft.com/en-us/deployedge/microsoft-edge-browser-policies/backgroundmodeenabled)
- [Suporte ao Resizable BAR](https://learn.microsoft.com/en-us/windows-hardware/drivers/display/resizable-bar-support)

- [Aplicativos de inicialização](https://support.microsoft.com/en-us/windows/experience/startup-boot/configure-startup-applications-in-windows)
- [Serviços do Windows](https://learn.microsoft.com/en-us/windows/win32/cimwin32prov/win32-service)
- [Gatilhos do Agendador](https://learn.microsoft.com/en-us/windows/win32/api/taskschd/ne-taskschd-task_trigger_type2)
- [Autoruns](https://learn.microsoft.com/pt-br/sysinternals/downloads/autoruns)

- [Estado do Defender e provedores de antivírus](https://learn.microsoft.com/en-us/defender-endpoint/microsoft-defender-antivirus-windows)
- [VBS e indicadores de Win32_DeviceGuard](https://learn.microsoft.com/en-us/windows/security/hardware-security/enable-virtualization-based-protection-of-code-integrity)
- [Referência dos indicadores de CPU no SpeculationControl](https://www.powershellgallery.com/packages/SpeculationControl/1.0.19/Content/SpeculationControl.psm1)
- [Interpretação das mitigações de CPU](https://support.microsoft.com/en-us/servicing/os/windows-11/2020/09/kb4074629-understanding-speculationcontrol-powershell-script-output)
- [Políticas de proteção contra exploits](https://learn.microsoft.com/en-us/defender-endpoint/customize-exploit-protection)
- [Padrão do Control Flow Guard](https://learn.microsoft.com/en-us/defender-endpoint/exploit-protection-reference)
