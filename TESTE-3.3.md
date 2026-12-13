# WatchBits 3.3 · Field test / Teste em outro computador

## English

1. Copy only `WatchBits.exe` to a local folder or USB drive. Run `WatchBits.exe --normal` to keep the current privileges. Check the three header rows, both languages and both themes.
2. Check uptime or a Windows Update restart request. Hover over the BIOS and graphics driver dates. The age reminders start at 24 and 12 months respectively. They use local dates.
3. Hover over **Windows drive** and compare drive letters and space with File Explorer. The Windows disk should appear first. A volume below 10% free or a Windows volume below 10 GiB free should be flagged. Use existing data and leave the volumes untouched.
4. Select **Sensors**. Check that missing temperature or RPM readings stay unavailable. Compare the PawnIO state with the drivers already present. A secondary SATA drive can show a partial reading. Press F5 to start another collection. Save TXT and JSON reports locally and check the drive list.
5. Open **Power & CPU → By app**. Confirm that Windows Tweaks retains Windows Power Mode and has no second list of rules. You can inspect the editor without starting a session.

**Optional test on an authorized test PC** · Record the active plan first. Pick another installed plan, add a test executable and start a session. Close the power editor. On AC, focus the selected application for several seconds, then switch to an application without a rule. Check the active plan with `powercfg /getactivescheme` after each transition, using a delayed check so the terminal does not take focus. Verify restoration on battery when applicable and after a normal exit. If the session ends unexpectedly, check the initial plan manually.

## Português (Brasil)

1. Copie apenas `WatchBits.exe` para uma pasta local ou pendrive. Execute `WatchBits.exe --normal` para manter os privilégios atuais. Confira as três linhas do cabeçalho, os dois idiomas e os dois temas.
2. Confira o tempo ligado ou o pedido de reinício do Windows Update. Passe o mouse sobre as datas da BIOS e do driver de vídeo. Os lembretes de revisão começam aos 24 e 12 meses, respectivamente, com base nas datas locais.
3. Passe o mouse sobre **Unidade do Windows** e compare as letras e o espaço com o Explorador de Arquivos. O disco do Windows deve aparecer primeiro. O painel deve destacar volumes com menos de 10% livres e a unidade do Windows com menos de 10 GiB livres. Use os dados existentes sem preencher os discos.
4. Clique em **Sensores**. Confira se temperaturas e rotações ausentes ficam indisponíveis. Compare o estado do PawnIO com os drivers já presentes. Um SATA secundário pode exibir leitura parcial. Use F5 para repetir a coleta. Salve os relatórios TXT e JSON localmente e confira a lista de discos.
5. Abra **Energia e CPU → Por aplicativo**. Confira se Windows Tweaks mantém o modo de energia do Windows e se a lista de regras aparece apenas no editor de energia. Você pode revisar a tela sem iniciar uma sessão.

**Teste opcional em um PC autorizado para testes** · Anote o plano ativo. Escolha outro plano instalado, adicione um executável de teste e inicie a sessão. Feche o editor de energia. Na tomada, mantenha o aplicativo em primeiro plano por alguns segundos e depois alterne para um programa sem regra. Confira o plano com `powercfg /getactivescheme` após cada transição. Agende a consulta com atraso para que o terminal não roube o foco. Verifique o retorno ao usar a bateria, se houver, e ao fechar normalmente o WatchBits. Em caso de interrupção, confira o plano inicial manualmente.
