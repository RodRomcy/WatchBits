# Changelog / Histórico de versões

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
