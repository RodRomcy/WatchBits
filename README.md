![WatchBits — Advanced Windows Insights & Tweaks](WatchBits-banner.png)

# WatchBits

**Advanced Windows Insights & Tweaks**

> **EN:** Portable dashboard for Windows security, hardware, and startup diagnostics.  
> **PT-BR:** Painel portátil para consultar proteções, hardware e inicialização do Windows.

## English

WatchBits brings the status of Microsoft Defender, VBS, Intel/AMD CPU mitigations, and Control Flow Guard into one dashboard. It also summarizes the PC and manages startup entries, services, and scheduled tasks.

The system overview can include Windows, processor, motherboard and BIOS, memory and channels, enabled GPUs, consumer driver version, Windows drive, power plan, Secure Boot, and TPM. Available details depend on the firmware and Windows.

The app is portable and installs no services. It includes Portuguese and English, light and dark themes, TXT/JSON reports, a shortcut to the latest CTT WinUtil, and a Windows Gamer section.

**New in 2.9** · Open **Power & CPU → Profiles & tweaks**. Preview a preset or edit AC and battery values individually. After confirmation, WatchBits saves the current settings locally and activates a verified copy or a matching installed plan. The original stays installed. Use **Plans → Restore** to switch back. The dashboard also shows live parking by CPU class, Windows settings and firmware indicators.

[Download WatchBits 2.9 for Windows x64](WatchBits-2.9-Portable.zip) · [Field test](TESTE-2.9.md) · [Version history](CHANGELOG.md) · [Guide in Brazilian Portuguese](LEIA-ME.md)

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

**Novidade da 2.9** · Abra **Energia e CPU → Perfis e ajustes**. Revise um perfil pronto ou edite separadamente os valores de tomada e bateria. Após confirmação, o WatchBits salva os valores atuais no computador e ativa uma cópia verificada ou um plano equivalente já instalado. O original continua disponível. Use **Planos → Restaurar** para voltar. O painel também mostra o estacionamento ao vivo por classe da CPU, ajustes do Windows e indicadores do firmware.

[Baixar WatchBits 2.9 para Windows x64](WatchBits-2.9-Portable.zip) · [Roteiro de teste](TESTE-2.9.md) · [Histórico de versões](CHANGELOG.md) · [Guia em PT-BR](LEIA-ME.md)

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
