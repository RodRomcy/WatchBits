![WatchBits — Advanced Windows Insights & Tweaks](WatchBits-banner.png)

# WatchBits

**Advanced Windows Insights & Tweaks**

> **EN:** Portable dashboard for Windows security, hardware, and startup diagnostics.  
> **PT-BR:** Painel portátil para consultar proteções, hardware e inicialização do Windows.

## English

WatchBits brings the status of Microsoft Defender, VBS, Intel/AMD CPU mitigations, and Control Flow Guard into one dashboard. It also summarizes the PC and manages startup entries, services, and scheduled tasks.

The system overview can include Windows, processor, motherboard and BIOS, memory and channels, enabled GPUs, consumer driver version, Windows drive, power plan, Secure Boot, and TPM. Available details depend on the firmware and Windows.

The app is portable and installs no services. It includes Portuguese and English, light and dark themes, TXT/JSON reports, a shortcut to the latest CTT WinUtil, and a Windows Gamer section.

**New in 4.1** · Local CPU and GPU temperatures and CPU fan speed refresh automatically every two seconds while the dashboard is visible. Available readings depend on the hardware and drivers. This also fixes detection of HWiNFO sessions with large shared memory allocations.

**New in 4.0** · Switch between **Protection**, **Hardware**, **Startup** and **Tweaks** in one window. Click the processor, memory, motherboard, GPU or driver to open **Hardware → Overview**. The Windows drive opens **Storage** for SMART, remaining SSD endurance and power-on hours.

The three fixed rows show CPU and GPU temperatures and CPU fan RPM when available. Click a reading for **Hardware → Sensors**. Hover for the sensor name and source. Generic fan numbers stay in the sensor list. A reported 0 RPM prompts a check of the fan curve and connector. The tooltip includes the reading time. F5 still refreshes the full hardware inventory.

**Tweaks → Power & CPU** brings Windows Power Mode, plan comparisons, profiles and per-app rules together. Switch tabs without losing your draft. **Tweaks → Gamer** compares current and proposed values. Select settings, review and confirm. The Gaming plan opens as a separate draft. Security controls have their own confirmations.

When the signed-in administrator has a linked elevated token, WatchBits requests elevation at launch. Cancel to keep the current privileges or start with `WatchBits.exe --normal`. Standard accounts retain their own startup entries and preferences. Reports run without requesting elevation.

**New in 3.7** · **Protection → VBS** and **Gamer** now let you turn off VBS and Memory integrity (HVCI) together for a test and restore both settings inside WatchBits. These actions work without PowerShell and recognize existing v1 backups. Review the preview, confirm as administrator and restart manually. Check the running state after restarting. LSA protection and Credential Guard remain unchanged.

**Gamer → MPO settings** opens **Tweaks → Windows → Gaming and processing**. Check the Multi-Plane Overlay preference, disable it for troubleshooting or restore the original setting. Restart after changing it. Windows default leaves the decision to Windows and the display driver. The dashboard does not measure live overlay use.

**New in 3.6** · **Protection → CPU mitigations → Manage CPU profiles** opens inside WatchBits. Preview compatible profiles, save a TXT report and manage local backups without PowerShell. Changes require administrator rights and confirmation. The global CFG control preserves per-app rules.

**New in 3.5** · Click the Windows version to open Windows Update. **Protection → Control Flow Guard** lists per-app rules separately from the system policy. Reports can include full executable paths.

**Power & CPU → Profiles & tweaks** adds the processor performance time check interval (ms) and idle demote and promote thresholds (%). Plugged-in and battery values are independent.

**Hardware → Sensors** reads live CPU, GPU and motherboard temperatures, fan speeds and session peaks from an optional [HWiNFO Portable](https://www.hwinfo.com/download/) instance. Enable **Shared Memory Support** in HWiNFO. The dashboard refreshes these readings every two seconds while visible.

WatchBits reuses a running instance. To start it automatically, put a signed `HWiNFO64.exe` or `HWiNFO32.exe` (7.0 or later) beside `WatchBits.exe` in a trusted, writable folder. WatchBits prepares the matching INI if missing. The GUI requests minimized Sensors-only mode and disables update checks in the portable INI. Windows and vendor prompts may still appear. HWiNFO is distributed separately and uses its own driver. See the [license terms](https://www.hwinfo.com/licenses/) for commercial use.

Hover over **Windows drive** for two lines per disk. The header flags low space on any mapped volume, shows BIOS and graphics driver dates, and gives priority to a Windows Update restart request over uptime. Dates are age indicators only.

One executable includes [LibreHardwareMonitorLib 0.9.6](https://github.com/LibreHardwareMonitor/LibreHardwareMonitor/releases/tag/v0.9.6) and [smartctl 7.5](https://github.com/smartmontools/smartmontools/releases/tag/RELEASE_7_5). **Sensors** samples compatible GPUs, CPUs and motherboards. Some on-board sensors require an existing PawnIO driver. WatchBits installs no drivers or services. Opening the drive summary or Storage can trigger a supplemental smartctl query on a secondary SATA drive. The Windows drive has a separate **Run smartctl** button. WatchBits verifies and removes its temporary copy after use. See [third-party notices](TERCEIROS.md).

**Power & CPU → Profiles & tweaks** starts with the installed Balanced plan for AC power. Choose another base, preview all changes, and restore the previously active plan from **Plans**. Presets keep the current battery settings.

**Power & CPU → By app** temporarily switches the whole PC's power plan based on the foreground app while plugged in. The session continues when you switch tabs. Stopping it or closing WatchBits normally restores the starting plan.

**Tweaks → Windows** shows Game Mode, GPU and CPU scheduling, capture preferences, Edge background activity and transparency. Apply or restore one setting at a time. Hardware diagnostics include negotiated PCIe links, evidence of a large GPU BAR, HAGS and X3D cache groups.

[Download WatchBits 4.1 for Windows x64](WatchBits-4.1-Portable.zip) · [Field test](TESTE-4.1.md) · [Version history](CHANGELOG.md) · [Guide in Brazilian Portuguese](LEIA-ME.md)

Extract the ZIP and run `WatchBits.exe`. You can also copy just the executable to a USB drive. **Gamer** works offline. PresentMon CSV comparison and CFG still use Windows PowerShell. **CTT WinUtil** asks for confirmation, opens Windows PowerShell as administrator, and checks the latest stable download against GitHub's SHA-256 before starting it.

### Requirements

- 64-bit Windows 10 or 11
- .NET Framework 4.8 and Windows PowerShell 5.1
- Some management actions require administrator privileges

### Security

The dashboard starts with read-only checks. Configuration changes require confirmation. Disabling VBS/HVCI or CPU mitigations reduces Windows protections and may affect compatibility, anti-cheat, or other software. Review the impact and recovery path before applying these profiles.

### Build from source

On the build PC, run `Componentes.ps1` with 7-Zip available to download and verify the pinned dependencies. Then run `Compilar.cmd` with the .NET Framework compiler. The [detailed guide](LEIA-ME.md) documents the commands and the limits of each check.

## Português (Brasil)

O WatchBits reúne em um painel o estado do Microsoft Defender, VBS, mitigações de CPU Intel/AMD e Control Flow Guard. Também resume o equipamento e gerencia itens de inicialização, serviços e tarefas agendadas.

O resumo pode incluir Windows, processador, placa-mãe e BIOS, memória e canais, GPUs habilitadas, versão comercial do driver, unidade do Windows, plano de energia, Secure Boot e TPM. Os dados dependem do que o firmware e o Windows disponibilizam.

O pacote é portátil e não instala serviços. A interface oferece português e inglês, temas claro e escuro, relatórios TXT/JSON, atalho para a versão atual do CTT WinUtil e a seção Windows Gamer.

**Novidades da 4.1** · As temperaturas da CPU e da GPU e a rotação da ventoinha da CPU passam a atualizar automaticamente a cada dois segundos com o painel visível, mesmo sem HWiNFO. A disponibilidade depende do equipamento e dos drivers. A versão também corrige a leitura de sessões do HWiNFO com grandes reservas de memória compartilhada.

**Novidades da 4.0** · Navegue por **Proteções**, **Hardware**, **Inicialização** e **Tweaks** na mesma janela. Clique no processador, na memória, na placa-mãe, na GPU ou no driver para abrir **Hardware → Visão geral**. A unidade do Windows abre **Discos** com SMART, vida útil estimada do SSD e horas de uso.

As três linhas fixas mostram temperaturas da CPU e da GPU e a rotação da ventoinha da CPU em RPM quando disponíveis. Clique em uma leitura para abrir **Hardware → Sensores**. Passe o mouse para identificar o sensor e a fonte. Ventoinhas com numeração genérica ficam na lista de sensores. Uma leitura de 0 RPM pede uma conferência da curva e do conector. A dica mostra a hora da leitura. F5 continua atualizando o inventário completo em Hardware.

**Tweaks → Energia e CPU** reúne modo de energia do Windows, comparação de planos, perfis e regras por aplicativo. O rascunho permanece ao trocar de aba. **Tweaks → Gamer** compara valores atuais e propostos. Selecione os ajustes, revise e confirme. O plano Gaming abre como rascunho separado. As proteções têm confirmações próprias.

Se a conta administrativa atual permitir elevação, o WatchBits solicita autorização ao abrir. Cancele para manter as permissões atuais ou execute `WatchBits.exe --normal`. Contas padrão mantêm os próprios itens de inicialização e preferências. A geração de relatórios pela linha de comando dispensa a solicitação.

**Novidades da 3.7** · Em **Proteções → VBS** e **Gamer**, você pode desativar VBS e Integridade da Memória (HVCI) juntos para um teste e restaurar as duas preferências no WatchBits. Essas ações dispensam PowerShell e reconhecem os backups v1 existentes. Revise a prévia, confirme como administrador e reinicie manualmente. Confira os indicadores de execução após o reinício. A proteção da LSA e o Credential Guard são preservados.

**Gamer → Ajustar MPO** abre **Tweaks → Windows → Jogos e processamento**. Consulte a preferência de Multi-Plane Overlay, desative o recurso para investigar falhas gráficas ou restaure o valor original. Reinicie depois de alterar. No padrão do Windows, o sistema e o driver de vídeo decidem quando usar o recurso. O painel não mede o uso em tempo real.

**Novidades da 3.6** · **Proteções → Mitigações de CPU → Gerenciar perfis de CPU** abre dentro do WatchBits. Consulte perfis compatíveis, salve um relatório TXT e gerencie backups locais sem PowerShell. Alterações exigem administrador e confirmação. O controle de CFG global mantém as regras por aplicativo.

**Novidades da 3.5** · Clique na versão do Windows para abrir o Windows Update. **Proteções → Control Flow Guard** separa as regras por aplicativo da política do sistema. Os relatórios podem incluir o caminho completo dos executáveis.

Em **Energia e CPU → Perfis e ajustes**, edite o intervalo de verificação de desempenho (ms) e os limiares de transição entre estados ociosos da CPU (%). Os valores de tomada e bateria são independentes.

**Hardware → Sensores** mostra temperaturas da CPU, da GPU e da placa-mãe, rotações e máximas da sessão com o [HWiNFO Portable](https://www.hwinfo.com/download/) opcional. Habilite **Shared Memory Support** no HWiNFO. O painel atualiza essas leituras a cada dois segundos enquanto o WatchBits está visível.

O WatchBits aproveita o HWiNFO em execução. Para iniciá-lo automaticamente, coloque o `HWiNFO64.exe` ou `HWiNFO32.exe` assinado (7.0 ou superior) ao lado do `WatchBits.exe` em uma pasta confiável e gravável. Se faltar o INI, o WatchBits cria o arquivo correspondente. A interface solicita o modo de sensores minimizado e desativa a busca por atualizações no INI portátil. Avisos do Windows e do fabricante podem aparecer. O HWiNFO é distribuído separadamente e usa driver próprio. Consulte o [licenciamento para uso comercial](https://www.hwinfo.com/licenses/).

Passe o mouse sobre **Unidade do Windows** para ver duas linhas por disco. O cabeçalho alerta sobre pouco espaço em qualquer volume mapeado, mostra as datas da BIOS e do driver de vídeo e prioriza um pedido de reinício do Windows Update sobre o tempo ligado. As datas indicam a idade das versões.

Um único EXE inclui o [LibreHardwareMonitorLib 0.9.6](https://github.com/LibreHardwareMonitor/LibreHardwareMonitor/releases/tag/v0.9.6) e o [smartctl 7.5](https://github.com/smartmontools/smartmontools/releases/tag/RELEASE_7_5). **Sensores** consulta GPU, CPU e placa-mãe compatíveis. Alguns sensores exigem o PawnIO já instalado. O WatchBits não instala drivers ou serviços. Ao abrir o resumo dos discos ou a aba Discos, o WatchBits pode complementar os dados de discos SATA secundários com o smartctl. A unidade do Windows tem o botão **Consultar smartctl**. O WatchBits verifica a cópia temporária e a remove ao terminar. Consulte os [avisos de terceiros](TERCEIROS.md).

**Energia e CPU → Perfis e ajustes** começa com o plano Equilibrado instalado como base da tomada. Escolha outra base, revise todas as diferenças e retorne ao plano anterior em **Planos → Restaurar**. Os perfis mantêm os valores atuais da bateria.

**Energia e CPU → Por aplicativo** troca temporariamente o plano de todo o PC conforme o aplicativo em primeiro plano, na tomada. A sessão continua ao trocar de aba. Ao encerrar a sessão ou fechar o WatchBits normalmente, o plano inicial volta a ficar ativo.

**Tweaks → Windows** reúne Modo de Jogo, agendamento da GPU e da CPU, capturas, Edge em segundo plano e transparência. Aplique ou restaure um ajuste por vez. Os diagnósticos incluem link PCIe negociado, indícios de BAR ampliado, HAGS e grupos de cache X3D.

[Baixar WatchBits 4.1 para Windows x64](WatchBits-4.1-Portable.zip) · [Roteiro de teste](TESTE-4.1.md) · [Histórico de versões](CHANGELOG.md) · [Guia em PT-BR](LEIA-ME.md)

Extraia o ZIP e abra `WatchBits.exe`. Para levar em um pendrive, basta copiar o executável. **Gamer** funciona offline. A comparação de capturas do PresentMon e o CFG ainda usam Windows PowerShell. **CTT WinUtil** pede confirmação, abre o Windows PowerShell como administrador e confere o SHA-256 da versão estável mais recente antes de executá-la.

### Requisitos

- Windows 10 ou 11, 64 bits
- .NET Framework 4.8 e Windows PowerShell 5.1
- Algumas operações de gerenciamento precisam de privilégios de administrador

### Segurança

O painel começa fazendo consultas. Mudanças de configuração pedem confirmação. Desativar VBS/HVCI ou mitigações de CPU reduz proteções do Windows e pode afetar compatibilidade, anticheat ou outros programas. Avalie o impacto e saiba como restaurar os valores anteriores antes de aplicar esses perfis.

### Compilar

No computador de compilação, execute `Componentes.ps1` com o 7-Zip disponível para baixar e verificar as dependências. Depois execute `Compilar.cmd` com o compilador do .NET Framework. O [guia detalhado](LEIA-ME.md) explica os comandos e as limitações das leituras.

## Project history / Histórico do projeto

The commit history preserves source snapshots from Vigia 2.2 through WatchBits 2.7. It was reconstructed from the available source packages and records snapshot order without claiming original commit dates. See [CHANGELOG.md](CHANGELOG.md).

O histórico de commits preserva snapshots de código de Vigia 2.2 a WatchBits 2.7. A sequência foi reconstruída a partir dos pacotes-fonte disponíveis: ela registra a ordem dos snapshots, sem alegar as datas originais dos commits. Consulte [CHANGELOG.md](CHANGELOG.md).
