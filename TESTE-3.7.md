# WatchBits 3.7 · Field test / Teste em outro PC

## English

### Read-only checks on a client PC

1. Launch `WatchBits.exe --normal`. In **Protection → VBS**, compare both running states with System Information. Check that the local preferences appear separately. If the PC has a 3.6 backup, check the original values in the restore preview with a permitted administrator account. Cancel the confirmation.
2. In **Gamer**, check the same VBS action or restriction. Check the MPO preference. Select **MPO settings** and confirm it brings the full row into view in **Windows Tweaks**, even in a small window. Switch language and theme.
3. Export TXT and JSON. Compare the MPO and HVCI preferences and the VBS backup indicator. The backup contents should stay off the report. Leave the client's settings untouched.

### Optional tests on an authorized lab PC

1. Record the initial settings. On an unmanaged test PC with VBS running, verify that the native preview works under an existing `Restricted` script policy. Disabling VBS and HVCI reduces kernel protection. If authorized, confirm the test, restart manually and check the running states. Restore the original settings, restart and check both preferences and the backup indicator. Leave detected policy restrictions in place.
2. Test MPO separately. Record the original value, disable MPO, restart and compare the same monitor and app. Use **Restore** from the same account, restart and check the original preference. The Windows default does not confirm active overlay use.

## PT-BR

### Consultas no PC do cliente

1. Abra `WatchBits.exe --normal`. Em **Proteções → VBS**, compare os dois estados de execução com as Informações do Sistema. Confira as preferências locais em separado. Se já existir backup da 3.6, confira os valores originais na prévia de restauração com uma conta administrativa autorizada. Cancele a confirmação.
2. Em **Gamer**, confira a mesma ação ou restrição de VBS. Veja a preferência de MPO. Selecione **Ajustar MPO** e confirme que a linha aparece inteira em **Windows Tweaks**, inclusive em janela pequena. Troque o idioma e o tema.
3. Exporte TXT e JSON. Compare as preferências de MPO e HVCI e a indicação de backup de VBS. O conteúdo do backup deve permanecer fora do relatório. Preserve as configurações do cliente.

### Testes opcionais em laboratório autorizado

1. Registre os valores iniciais. Em um PC de testes sem gerenciamento, com VBS em execução, confira a prévia nativa sob uma política de scripts `Restricted` já existente. Desativar VBS e HVCI reduz a proteção do kernel. Se autorizado, confirme o teste, reinicie manualmente e confira os estados de execução. Restaure, reinicie e confira as duas preferências e a indicação do backup. Mantenha as restrições detectadas.
2. Teste o MPO separadamente. Registre o valor original, desative o MPO, reinicie e compare o mesmo monitor e aplicativo. Use **Restaurar** na mesma conta, reinicie e confira a preferência original. O padrão do Windows não confirma o uso de sobreposições.
