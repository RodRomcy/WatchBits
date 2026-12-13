# WatchBits · Third-party software / Componentes de terceiros

## English

The following software is bundled in its original binary form. Use **Windows Tweaks → Sensors → Licenses** or `WatchBits.exe --licencas notices.zip` to save the license texts and source archives offline. Choose a new file. These components are provided without warranty under their respective licenses.

- [LibreHardwareMonitorLib 0.9.6](https://github.com/LibreHardwareMonitor/LibreHardwareMonitor/tree/v0.9.6/LibreHardwareMonitorLib) by the LibreHardwareMonitor contributors, MPL 2.0. [Exact source](https://github.com/LibreHardwareMonitor/LibreHardwareMonitor/archive/refs/tags/v0.9.6.zip). See LHM-LICENSE.txt and LHM-THIRD-PARTY-NOTICES.txt. The library contains [PawnIO modules 0.1.6](https://github.com/namazso/PawnIO.Modules/tree/0.1.6) under LGPL 2.1. Their source is included. The PawnIO driver and installer are not included.
- [smartctl 7.5](https://github.com/smartmontools/smartmontools/releases/tag/RELEASE_7_5) from smartmontools. Copyright 2002–2025 Bruce Allen, Christian Franke and other contributors. GPL v2. See COPYING.txt, AUTHORS.txt and smartmontools-7.5.tar.gz for the corresponding source and build files. WatchBits invokes the standalone program via its command line and reads its JSON output.
- System.Memory, System.Buffers, System.Numerics.Vectors and System.Runtime.CompilerServices.Unsafe from the LibreHardwareMonitor distribution. Copyright .NET Foundation and contributors, MIT. See dotnet-LICENSE.txt and dotnet-THIRD-PARTY-NOTICES.txt.

## Português (Brasil)

Os binários originais mantêm suas licenças e são fornecidos sem garantia. Para obter os textos e os arquivos de código-fonte sem internet, use **Windows Tweaks → Sensores → Licenças** ou `WatchBits.exe --licencas avisos.zip`. Escolha um arquivo novo.

- O [código da biblioteca LibreHardwareMonitor 0.9.6](https://github.com/LibreHardwareMonitor/LibreHardwareMonitor/archive/refs/tags/v0.9.6.zip) está disponível sob MPL 2.0. O arquivo inclui o código dos módulos PawnIO 0.1.6 sob LGPL 2.1. O driver PawnIO e o instalador ficam fora do pacote.
- O smartctl 7.5 é um programa separado do projeto smartmontools, licenciado sob GPL v2. O arquivo inclui seu código-fonte correspondente em smartmontools-7.5.tar.gz, os avisos e os autores. O WatchBits lê a saída JSON pela linha de comando.
- As bibliotecas .NET listadas acima são distribuídas sob licença MIT. O arquivo inclui os avisos e os textos das licenças.
