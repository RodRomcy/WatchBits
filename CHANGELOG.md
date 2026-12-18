# Changelog / Histórico de versões

## WatchBits 4.1

### English

- CPU and GPU temperatures and identified CPU fan RPM now refresh automatically from local sources every two seconds while the dashboard is visible. Hardware and driver support still determine which sensors are available.
- Fixed HWiNFO detection when the shared memory reservation exceeds 16 MiB. The reader validates and copies only the range occupied by the sensor records.
- Added local sample times to the sensor page, tooltips and reports. The dashboard shows when a portable HWiNFO instance is starting or has exited.

### PT-BR

- O painel visível atualiza automaticamente as temperaturas da CPU e da GPU e a rotação da ventoinha identificada como CPU a cada dois segundos pelas fontes locais. Os sensores disponíveis dependem do hardware e dos drivers.
- Correção da detecção do HWiNFO quando a reserva de memória compartilhada passa de 16 MiB. O leitor valida e copia apenas a faixa usada pelos registros.
- A página de sensores, as dicas e os relatórios mostram a hora da coleta local. O painel indica quando a cópia portátil do HWiNFO está iniciando ou foi encerrada.

## WatchBits 4.0

### English

- Hardware groups Overview, Sensors and Storage. The three fixed rows link to the relevant pages and display CPU and GPU temperatures and identified CPU fan RPM. The dashboard reads shared HWiNFO data every two seconds while visible. F5 in Hardware refreshes local samples.
- Tweaks groups Windows, Power & CPU and Gamer. The integrated editor keeps manual changes while you switch tabs and brings Power Mode together with plans, comparisons and app rules.
- The gaming preset shows current and proposed settings with a review step and per-setting restore. Power plan drafts and security controls have independent reviews.

### PT-BR

- Hardware reúne Visão geral, Sensores e Discos. As três linhas fixas dão acesso a essas páginas e exibem as temperaturas da CPU e da GPU e a rotação da ventoinha identificada como CPU. O painel visível lê os dados compartilhados pelo HWiNFO a cada dois segundos. Em Hardware, F5 atualiza as amostras locais.
- Tweaks reúne Windows, Energia e CPU e Gamer. O editor integrado preserva alterações manuais ao trocar de aba e reúne modo de energia, planos, comparações e regras por aplicativo.
- O perfil Gamer mostra valores atuais e propostos com revisão e restauração por ajuste. O rascunho do plano de energia e as proteções têm revisões independentes.

## WatchBits 3.7

### English

- VBS and Memory integrity now share a native test and restore action in Protection and Gamer. WatchBits reads the existing v1 backup, shows both preferences before confirmation and verifies both before clearing the backup. Detected policy restrictions, conflicting edits and unreadable settings block changes.
- Gamer shows the Multi-Plane Overlay preference and links to its optional setting in Windows Tweaks. Custom values stay read-only. TXT and JSON reports include the MPO and HVCI preferences and whether a VBS backup exists.

### PT-BR

- Proteções e Gamer agora oferecem o teste e a restauração de VBS e Integridade da Memória sem PowerShell. O WatchBits lê o backup v1 existente, exibe as duas preferências antes da confirmação e confere ambas antes de apagar o backup. Políticas detectadas, conflitos e leituras incompletas bloqueiam mudanças.
- Gamer mostra a preferência de Multi-Plane Overlay e leva ao ajuste opcional em Windows Tweaks. Valores personalizados ficam disponíveis apenas para consulta. Os relatórios TXT e JSON incluem as preferências de MPO e HVCI e a existência de backup de VBS.

## WatchBits 3.6

### English

- CPU profiles open in the dashboard without a PowerShell script. The editor filters profiles for Intel and AMD, compares pending values against saved settings, displays kernel readings and exports TXT reports.
- The editor verifies the backup before a change and recognizes complete backup pairs from 3.5.1. Confirm changes as administrator and restart manually.
- VBS and Gamer now open the same reversible VBS and Memory integrity test. LSA protection has its own read-only status. This test still requires Windows PowerShell.

### PT-BR

- O editor de perfis de CPU abre no painel sem executar scripts. Filtra os perfis para Intel e AMD, compara a seleção com os valores salvos, exibe as leituras do kernel e exporta relatórios TXT.
- O editor verifica o backup antes de gravar e reconhece os pares completos da 3.5.1. Confirme as alterações como administrador e reinicie manualmente.
- VBS e Gamer abrem o mesmo teste reversível de VBS e Integridade da Memória. A proteção da LSA tem um indicador próprio, somente para consulta. O teste ainda exige o Windows PowerShell.

## WatchBits 3.5.1

### English

- Added a read-only view for common CPU profile launch failures. Copy the Windows PowerShell diagnostics without account names or temporary paths. The editor still requires permission to run its script.
- Added a global Control Flow Guard button with administrator confirmation and a fresh status check. Restoring the Windows default preserves per-app rules.

### PT-BR

- O painel mantém a consulta das mitigações quando o gerenciador de perfis não abre. Copie o diagnóstico do Windows PowerShell sem nomes de conta nem caminhos temporários. A edição ainda depende da permissão para executar o script.
- O novo botão de Control Flow Guard global pede confirmação de administrador e confere o estado atualizado. A volta ao padrão do Windows preserva as regras por aplicativo.

## WatchBits 3.5

### English

- Added **Processor performance time check interval** (ms), **Processor idle demote threshold** (%) and **Processor idle promote threshold** (%) to Power & CPU. View, compare and edit plugged-in and battery values separately.
- Fixed missing per-app Control Flow Guard rules. The dashboard shows the global policy, flags exceptions and lists each executable with its configured path when available. TXT and JSON reports include the rules.
- Click the Windows version in the header to open Windows Update.

### PT-BR

- **Energia e CPU** agora permite consultar, comparar e editar o intervalo de verificação de desempenho (ms) e os limiares para um estado ocioso mais leve ou mais profundo (%), com valores separados para tomada e bateria.
- Corrigida a leitura de regras por aplicativo do Control Flow Guard. O painel mostra a política global, destaca as exceções e lista cada executável com o caminho cadastrado, quando disponível. Os relatórios TXT e JSON incluem as regras.
- Clique na versão do Windows no cabeçalho para abrir o Windows Update.

## WatchBits 3.4

### English

- Added live CPU and board temperatures, RPM and session highs from HWiNFO shared memory. The Sensors panel discards stale readings. TXT and JSON include sensor sources and available peaks.
- Reuse running HWiNFO sessions. The GUI can start a signed portable copy from the same folder with minimized sensors and update checks disabled. HWiNFO remains a separate download.

### PT-BR

- Acrescenta à aba Sensores as temperaturas da CPU e da placa-mãe, rotações e máximas de uma sessão do HWiNFO. Descarta leituras vencidas. TXT e JSON incluem fontes e máximas disponíveis.
- Aproveita a instância em execução. A interface pode iniciar a cópia portátil assinada da mesma pasta com sensores minimizados e busca por atualizações desativada. O HWiNFO continua sendo distribuído separadamente.

## WatchBits 3.3

### English

- Moved foreground app rules to **Power & CPU → By app**. The session continues when the editor closes. Windows Power Mode stays in Windows Tweaks.
- Added uptime, Windows Update restart requests, BIOS and graphics driver dates, low space warnings and health alerts to the fixed overview.
- Added two lines per disk on hover, disk details in Sensors and reports, and a shared on-demand smartctl reading for secondary SATA drives. Partial readings carry a warning.
- Show the existing PawnIO driver state when available. The portable executable installs no drivers.

### PT-BR

- Reúne as regras por aplicativo em **Energia e CPU → Por aplicativo**. A sessão continua ao fechar o editor. O modo de energia do Windows permanece em Windows Tweaks.
- Acrescenta ao resumo fixo o tempo ligado, pedidos de reinício do Windows Update, datas da BIOS e do driver de vídeo, alertas de pouco espaço e avisos de saúde.
- Mostra duas linhas por disco ao passar o mouse, inclui os discos em Sensores e nos relatórios e compartilha a leitura sob demanda do smartctl para SATA secundário. Sinaliza leituras parciais.
- Informa o estado do PawnIO existente quando disponível. O executável portátil não instala drivers.

## WatchBits 3.2

### English

- Embedded LibreHardwareMonitorLib 0.9.6 and smartctl 7.5 in the portable EXE. Sensor reads run in a time-limited process. The optional smartctl query verifies its temporary copy and removes it after use.
- Added firmware thermal zones, sensor sources, PawnIO detection and support for the smartctl endurance field. The package installs no drivers. Third-party notices and source archives can be saved offline.

### PT-BR

- Integra o LibreHardwareMonitorLib 0.9.6 e o smartctl 7.5 ao EXE portátil. A coleta de sensores tem processo separado e limite de tempo. A consulta opcional com smartctl verifica a cópia temporária e a remove após o uso.
- Mostra zonas térmicas do firmware, fontes e detecção de PawnIO. Lê o indicador de desgaste do smartctl. O pacote não instala drivers. Os avisos de terceiros e arquivos de fontes podem ser exportados sem internet.

## WatchBits 3.1

### English

- Moved Windows Tweaks and Gamer into the main navigation. Save report is now in the footer. The Gamer summary and shortcuts work without starting PowerShell.
- Added a launch-time elevation request for administrators with a linked token. Standard accounts retain their profile. Use `--normal` to skip the request.
- Added a Windows drive shortcut to Sensors, native NVMe and Windows health information, estimated SSD endurance, optional smartctl JSON, and temperature and fan readings from NVML and available WMI monitors. TXT and JSON include the readings.

### PT-BR

- Windows Tweaks e Gamer agora abrem na área principal. Salvar relatório passou para o rodapé. O resumo e os atalhos do Gamer funcionam sem iniciar o PowerShell.
- Contas administrativas com token vinculado recebem o pedido de elevação ao abrir. Contas padrão preservam o próprio perfil. Use `--normal` para pular o pedido.
- O bloco da unidade do Windows abre Sensores. Inclui dados nativos de saúde do Windows e de NVMe, vida estimada do SSD, integração opcional com smartctl e leituras de temperatura e ventoinhas via NVML e monitores WMI. As leituras aparecem no TXT e no JSON.

## WatchBits 3.0

### English

- Balanced is the default AC base when available. Choose any compatible installed plan. Preview inherited changes, preserve battery settings and restore the previously active plan.
- Added Performance, Media and installed Windows default presets. Expanded HTPC and Low latency to more CPU layouts.
- Added Windows Tweaks with per-setting confirmation, local backups, restore, and separate AC/DC power mode preferences where supported.
- Added opt-in foreground application plan switching and per-GPU PCIe, BAR and hardware scheduling diagnostics. X3D diagnostics show the L3 groups reported by Windows.

### PT-BR

- O Equilibrado é a base padrão da tomada quando disponível. É possível escolher outro plano compatível. A revisão inclui as diferenças herdadas e a restauração volta ao plano anterior. A bateria mantém os valores atuais.
- Inclui Desempenho, Mídia e Padrão Windows instalado. Amplia HTPC e Baixa latência para mais topologias de CPU.
- Inclui Windows Tweaks com confirmação, backup local, restauração por ajuste e preferências de modo de energia separadas por alimentação quando disponíveis.
- Permite trocar planos conforme o aplicativo em primeiro plano durante uma sessão. Mostra PCIe, BAR e agendamento por GPU e os grupos de cache L3 de processadores X3D.

## WatchBits 2.9

### English

- Added a power plan editor, hardware-aware AC presets, separate manual battery settings, and a review of every change before activation.
- Preserves the original plan, verifies all AC/DC indices against the preview, and reuses matching installed plans. AMD presets leave core parking untouched.
- Added local JSON backups, additional .pow exports when elevated, previous-plan restoration, and a [field test checklist](TESTE-2.9.md).

### PT-BR

- Adiciona editor de planos, perfis de tomada conforme a CPU detectada, edição manual de bateria e revisão de cada diferença antes de ativar.
- Mantém o original, confere os índices de tomada e bateria com a prévia e reutiliza planos equivalentes. Os perfis AMD preservam o estacionamento dos núcleos.
- Inclui backup JSON local, exportação adicional .pow com elevação, retorno ao plano anterior e [roteiro de teste](TESTE-2.9.md).

## WatchBits 2.8

### English

- Added **Power & CPU** to the PC overview. The panel reads AC and battery settings, effective power mode, CPU classes, and live parking every two seconds.
- Compare the active plan with installed plans, filter differences and identify equivalent AC/DC settings. Compatible Intel machines also get an optional Gaming or HTPC comparison example.
- Review Windows preferences, storage write cache, ACPI tables and boot options. TXT and JSON reports include power diagnostics. The new panel makes no configuration changes.

### PT-BR

- Adiciona **Energia e CPU** ao resumo do computador. O painel mostra os ajustes na tomada e na bateria, o modo efetivo, as classes de CPU e o estacionamento ao vivo a cada dois segundos.
- Compara o plano ativo com os demais, filtra diferenças e identifica valores equivalentes nas duas fontes. Em máquinas Intel compatíveis, inclui um exemplo opcional Gaming ou HTPC para comparação.
- Mostra preferências do Windows, cache de gravação, tabelas ACPI e opções de inicialização. Inclui o diagnóstico de energia nos relatórios TXT e JSON. O novo painel não altera configurações.

## WatchBits 2.7.1

### English

- Fixed Windows PowerShell 5.1 parsing of the Gamer and CPU panels. The executable now uses its bundled scripts, even on a read-only USB drive.
- Gamer refreshes displays and power settings without repeating the full inventory. Basic shortcuts remain available if scripts cannot run.
- CTT WinUtil opens a visible administrator PowerShell window before connecting to GitHub. It checks the stable release and SHA-256 and reports connection failures separately from invalid downloads.

### PT-BR

- Corrige a leitura dos painéis Gamer e CPU no Windows PowerShell 5.1. O executável usa os scripts incorporados mesmo em um pendrive somente leitura.
- Gamer atualiza as telas e o plano de energia sem repetir o inventário completo. Se os scripts não puderem ser executados, os atalhos básicos continuam disponíveis.
- CTT WinUtil abre uma janela visível do PowerShell como administrador antes de se conectar ao GitHub. Confere a versão estável e o SHA-256 e diferencia falhas de conexão de downloads inválidos.

## WatchBits 2.7

### PT-BR

- Rebatiza o Vigia para WatchBits e aplica a identidade com órbita quadrada, azul elétrico `#36C5F0` e grafite `#101820`.
- Atualiza o ícone, a marca no painel e a paleta, preservando idioma e tema escolhidos durante a migração das preferências.

### English

- Renames Vigia to WatchBits and applies the square-orbit identity with electric blue `#36C5F0` and deep graphite `#101820`.
- Updates the app icon, dashboard wordmark, and palette while migrating saved language and theme preferences.

## Vigia 2.6

### PT-BR

- Organiza o resumo do computador em linhas para Windows/CPU/placa-mãe, memória/armazenamento e GPUs/drivers/segurança.
- Refina a identificação dos canais de memória como confirmada, estimada ou desconhecida e melhora a adaptação a áreas de trabalho menores.

### English

- Arranges the system overview into Windows/CPU/motherboard, memory/storage, and GPU/driver/security rows.
- Refines memory-channel reporting as confirmed, estimated, or unknown and improves scaling for smaller work areas.

## Vigia 2.5

### PT-BR

- Exibe versões comerciais dos drivers NVIDIA e AMD por GPU habilitada, mantendo a versão técnica do Windows nos detalhes.
- Amplia os detalhes de hardware e as informações incluídas nos relatórios.

### English

- Shows consumer-facing NVIDIA and AMD driver versions for enabled GPUs while retaining the Windows driver version in details.
- Expands hardware details and report data.

## Vigia 2.4

### PT-BR

- Expande o inventário com placa-mãe, BIOS, velocidade da memória e indicação XMP/EXPO quando informada pelo firmware.
- Adiciona o atalho do CTT WinUtil com conferência de integridade da publicação.

### English

- Expands hardware inventory with motherboard, BIOS, memory speed, and XMP/EXPO status when exposed by firmware.
- Adds the CTT WinUtil shortcut with publication integrity checks.

## Vigia 2.3

### PT-BR

- Reúne os estados do Defender, VBS, mitigações de CPU e Control Flow Guard.
- Adiciona informações de RAM, GPUs, unidade do Windows, Secure Boot e TPM.
- Integra perfis de mitigação Intel/AMD e comparações de desempenho na seção Windows Gamer.

### English

- Brings Defender, VBS, CPU mitigation, and Control Flow Guard status into one dashboard.
- Adds RAM, GPU, Windows drive, Secure Boot, and TPM information.
- Integrates Intel/AMD mitigation profiles and performance comparisons in Windows Gamer.

## Vigia 2.2

### PT-BR

- Snapshot inicial do código-fonte preservado neste histórico.

### English

- Initial source snapshot preserved in this history.
