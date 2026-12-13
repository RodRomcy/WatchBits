# WatchBits 3.4 · Portable sensors / Sensores portáteis

## English

1. Run WatchBits alone. Open **Windows Tweaks → Sensors** and confirm the built-in disk and sensor readings still work. Use F5 to refresh them.
2. With an authorized HWiNFO session already open, enable **Shared Memory Support** and start the sensor monitor. Launch WatchBits. Confirm a single HWiNFO instance and compare CPU temperatures, fan RPM and available peaks with the same HWiNFO session. Leave the sensor tab open for several polling cycles.
3. Close WatchBits and verify the pre-existing HWiNFO instance stays open. Close HWiNFO yourself before the next test.
4. In a trusted, writable folder, put a signed HWiNFO Portable executable next to WatchBits. Use a separate copy for this test. Start WatchBits as administrator. Check Sensors-only mode, minimization, update preferences and the new or backed-up INI. Vendor prompts can still appear.
5. Switch languages and themes. Save TXT and JSON. Check the HWiNFO values, units, timestamp and source. Close the monitor and check that its readings disappear while integrated readings remain.
6. Start the pair again. Close WatchBits normally. Check the system tray because the monitor can minimize instead of exiting. With no monitor running, verify that `WatchBits.exe --relatorio teste.json` does not launch HWiNFO.

## Português (Brasil)

1. Inicie o WatchBits sozinho. Confira as leituras dos discos e sensores integrados em **Windows Tweaks → Sensores**. Atualize com F5.
2. Em uma sessão autorizada do HWiNFO já aberta, habilite **Shared Memory Support** e abra os sensores. Inicie o WatchBits. Verifique se há uma única instância do HWiNFO e compare temperaturas da CPU, RPM e máximas disponíveis com a mesma sessão. Observe a atualização por vários ciclos.
3. Feche o WatchBits e confirme que a instância anterior do HWiNFO permanece aberta. Feche o monitor antes do próximo teste.
4. Em uma pasta confiável e gravável, coloque uma cópia separada do HWiNFO Portable assinado ao lado do WatchBits. Abra o WatchBits como administrador. Confira a inicialização minimizada em modo de sensores, a preferência de atualizações e o INI criado ou preservado em backup. Podem surgir avisos do fabricante.
5. Alterne idioma e tema. Salve TXT e JSON. Confira valores, unidades, horário e origem das leituras. Encerre o monitor e verifique se as leituras dele desaparecem e as integradas continuam.
6. Inicie a dupla novamente. Feche o WatchBits normalmente. Confira a bandeja, pois o monitor pode minimizar ao fechar. Sem ele em execução, verifique se `WatchBits.exe --relatorio teste.json` gera o arquivo sem iniciar o HWiNFO.
