# Changelog / Histórico de versões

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
