![WatchBits — Advanced Windows Insights & Tweaks](WatchBits-banner.png)

# WatchBits

**Advanced Windows Insights & Tweaks**

> **EN:** Portable dashboard for Windows security, hardware, and startup diagnostics.  
> **PT-BR:** Painel portátil para consultar proteções, hardware e inicialização do Windows.

## English

WatchBits brings the status of Microsoft Defender, VBS, Intel/AMD CPU mitigations, and Control Flow Guard into one dashboard. It also summarizes the PC and manages startup entries, services, and scheduled tasks.

The system overview can include Windows, processor, motherboard and BIOS, memory and channels, enabled GPUs, consumer driver version, Windows drive, power plan, Secure Boot, and TPM. Available details depend on the firmware and Windows.

The app is portable and installs no services. It includes Portuguese and English, light and dark themes, TXT/JSON reports, a shortcut to the latest CTT WinUtil, and a Windows Gamer section.

**New in 3.1** · Switch between **Protection → Startup → Windows Tweaks → Gamer** in the same window. Select **Windows drive** to view available SMART health, estimated SSD endurance, power-on hours, temperatures and fans. F5 refreshes native readings.

When the signed-in administrator has a linked elevated token, WatchBits requests elevation at launch. Cancel to keep the current privileges or start with `WatchBits.exe --normal`. Standard accounts retain their own startup entries and preferences. Reports run without requesting elevation.

The EXE includes the Windows and NVMe readers. A trusted [smartctl.exe](https://github.com/smartmontools/smartmontools/releases) is optional and runs only after selection and confirmation. GPU readings use the installed NVIDIA driver where supported. Other sensors can come from an active [LibreHardwareMonitor](https://github.com/LibreHardwareMonitor/LibreHardwareMonitor) or Open Hardware Monitor WMI provider. No monitoring driver is installed.

**Power & CPU → Profiles & tweaks** starts with the installed Balanced plan for AC power. Choose another base, preview all changes, and restore the previously active plan from **Plans**. Presets keep the current battery settings.

**Windows Tweaks** shows Windows Power Mode, Game Mode, GPU and CPU scheduling, capture preferences, Edge background activity and transparency. Apply or restore one setting at a time. Optional foreground app rules run only during a session. Hardware diagnostics include negotiated PCIe links, evidence of a large GPU BAR, HAGS and X3D cache groups.

[Download WatchBits 3.1 for Windows x64](WatchBits-3.1-Portable.zip) · [Field test](TESTE-3.1.md) · [Version history](CHANGELOG.md) · [Guide in Brazilian Portuguese](LEIA-ME.md)

Extract the ZIP and run `WatchBits.exe`. You can also copy just the executable to a USB drive. **Gamer** works offline and offers basic shortcuts if PowerShell scripts are blocked. **CTT WinUtil** asks for confirmation, opens Windows PowerShell as administrator, and checks the latest stable download against GitHub's SHA-256 before starting it.

### Requirements

- 64-bit Windows 10 or 11
- .NET Framework 4.8 and Windows PowerShell 5.1
- Some management actions require administrator privileges

### Security

The dashboard starts with read-only checks. Configuration changes require confirmation. Disabling VBS/HVCI or CPU mitigations reduces Windows protections and may affect compatibility, anti-cheat, or other software. Review the impact and recovery path before applying these profiles.

### Build from source

Extract the source package and run `Compilar.cmd` on Windows with the .NET Framework compiler installed. The [detailed guide](LEIA-ME.md) documents the commands and the limits of each check.

## Português (Brasil)

O WatchBits reúne em um painel o estado do Microsoft Defender, VBS, mitigações de CPU Intel/AMD e Control Flow Guard. Também resume o equipamento e gerencia itens de inicialização, serviços e tarefas agendadas.

O resumo pode incluir Windows, processador, placa-mãe e BIOS, memória e canais, GPUs habilitadas, versão comercial do driver, unidade do Windows, plano de energia, Secure Boot e TPM. Os dados dependem do que o firmware e o Windows disponibilizam.

O pacote é portátil e não instala serviços. A interface oferece português e inglês, temas claro e escuro, relatórios TXT/JSON, atalho para a versão atual do CTT WinUtil e a seção Windows Gamer.

**Novidade da 3.1** · Navegue por **Proteções → Inicialização → Windows Tweaks → Gamer** na mesma janela. Clique em **Unidade do Windows** para consultar SMART, vida útil estimada do SSD, horas de uso, temperaturas e ventoinhas quando disponíveis. F5 atualiza as leituras nativas.

Se a conta administrativa atual permitir elevação, o WatchBits solicita autorização ao abrir. Cancele para manter as permissões atuais ou execute `WatchBits.exe --normal`. Contas padrão mantêm os próprios itens de inicialização e preferências. A geração de relatórios pela linha de comando dispensa a solicitação.

O EXE inclui as leituras do Windows e de NVMe. O [smartctl.exe](https://github.com/smartmontools/smartmontools/releases) é opcional e só roda após seleção e confirmação. Os sensores usam o driver NVIDIA compatível e os dados que o [LibreHardwareMonitor](https://github.com/LibreHardwareMonitor/LibreHardwareMonitor) ou Open Hardware Monitor disponibilizarem por WMI. O WatchBits não instala drivers de monitoramento.

**Energia e CPU → Perfis e ajustes** começa com o plano Equilibrado instalado como base da tomada. Escolha outra base, revise todas as diferenças e retorne ao plano anterior em **Planos → Restaurar**. Os perfis mantêm os valores atuais da bateria.

**Windows Tweaks** reúne o modo de energia do Windows, Modo de Jogo, agendamento da GPU e da CPU, capturas, Edge em segundo plano e transparência. Aplique ou restaure um ajuste por vez. A troca opcional de plano por aplicativo dura apenas uma sessão. Os diagnósticos incluem link PCIe negociado, indícios de BAR ampliado, HAGS e grupos de cache X3D.

[Baixar WatchBits 3.1 para Windows x64](WatchBits-3.1-Portable.zip) · [Roteiro de teste](TESTE-3.1.md) · [Histórico de versões](CHANGELOG.md) · [Guia em PT-BR](LEIA-ME.md)

Extraia o ZIP e abra `WatchBits.exe`. Para levar em um pendrive, basta copiar o executável. **Gamer** funciona offline e oferece atalhos básicos se o PC bloquear scripts do PowerShell. **CTT WinUtil** pede confirmação, abre o Windows PowerShell como administrador e confere o SHA-256 da versão estável mais recente antes de executá-la.

### Requisitos

- Windows 10 ou 11, 64 bits
- .NET Framework 4.8 e Windows PowerShell 5.1
- Algumas operações de gerenciamento precisam de privilégios de administrador

### Segurança

O painel começa fazendo consultas. Mudanças de configuração pedem confirmação. Desativar VBS/HVCI ou mitigações de CPU reduz proteções do Windows e pode afetar compatibilidade, anticheat ou outros programas. Avalie o impacto e saiba como restaurar os valores anteriores antes de aplicar esses perfis.

### Compilar

Extraia o pacote de código-fonte e execute `Compilar.cmd` em um Windows com o compilador do .NET Framework instalado. O [guia detalhado](LEIA-ME.md) explica os comandos e as limitações das leituras.

## Project history / Histórico do projeto

The commit history preserves source snapshots from Vigia 2.2 through WatchBits 2.7. It was reconstructed from the available source packages and records snapshot order without claiming original commit dates. See [CHANGELOG.md](CHANGELOG.md).

O histórico de commits preserva snapshots de código de Vigia 2.2 a WatchBits 2.7. A sequência foi reconstruída a partir dos pacotes-fonte disponíveis: ela registra a ordem dos snapshots, sem alegar as datas originais dos commits. Consulte [CHANGELOG.md](CHANGELOG.md).
