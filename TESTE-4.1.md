# WatchBits 4.1 · Field test / Teste em outro PC

## English

1. Start with only `WatchBits.exe` in a folder on a test PC without HWiNFO running. Go to **Hardware → Sensors**. Check that the local sample time advances without F5. A temperature can stay constant across several readings.
2. Compare the CPU and GPU temperatures and CPU fan RPM in the three fixed rows with the available sources. Unidentified channels and GPU fans must stay out of the CPU fan field. Check the time and source in the tooltip on a different tab.
3. Minimize and restore the dashboard. The sensor timer should resume. Save a JSON report and check `Equipamento.AmostraLocal` and `Equipamento.Sensores`.
4. With permission to use HWiNFO Portable, put its signed `HWiNFO64.exe` beside WatchBits in a trusted writable folder. Use a copy of your INI or allow WatchBits to create it. Launch WatchBits. Check the HWiNFO status and readings, including whether shared memory is enabled. Windows or HWiNFO may require interaction.
5. Repeat with HWiNFO already sharing sensors. WatchBits should use the existing session without changing its INI or closing it on exit. If sharing stops during the test, check that local sensors keep refreshing and expired readings disappear.
6. Open **Hardware → Storage**. If supported, use **Run smartctl** without an external copy. Confirm the local reader closes with WatchBits. These checks require no changes to protection settings or power plans.

## Português (Brasil)

1. Em um PC de teste sem HWiNFO aberto, comece com apenas `WatchBits.exe` na pasta. Em **Hardware → Sensores**, confira se a hora da coleta local avança sem F5. Uma temperatura pode permanecer constante por várias leituras.
2. Compare as temperaturas da CPU e da GPU e a rotação da ventoinha da CPU nas três linhas fixas com as fontes disponíveis. Canais sem identificação e ventoinhas da GPU devem ficar fora do campo de RPM da CPU. Em outra aba, passe o mouse e confira a hora e a origem.
3. Minimize e restaure o painel. A atualização deve voltar. Salve um relatório JSON e confira `Equipamento.AmostraLocal` e `Equipamento.Sensores`.
4. Com autorização para usar o HWiNFO Portable, coloque o `HWiNFO64.exe` assinado na mesma pasta confiável e gravável do WatchBits. Use uma cópia do seu INI ou deixe o WatchBits criá-lo. Abra o WatchBits. Confira o estado do HWiNFO e as leituras, inclusive se o compartilhamento está ativo. O Windows ou o HWiNFO podem exigir interação.
5. Repita com o HWiNFO já compartilhando sensores. O WatchBits deve aproveitar essa sessão, preservar o INI e manter o monitor aberto ao sair. Se o compartilhamento terminar durante o teste, confira se as fontes locais continuam atualizando e as leituras vencidas desaparecem.
6. Abra **Hardware → Discos**. Se houver suporte, use **Consultar smartctl** sem uma cópia externa. Confira se o leitor local encerra junto com o WatchBits. Esses testes dispensam mudanças nas proteções e nos planos de energia.
