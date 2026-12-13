# WatchBits 3.6 · Field test / Teste em outro PC

## English

1. On the PC that reported `Restricted`, open **Protection → CPU mitigations → Manage CPU profiles**. Confirm the editor opens inside WatchBits without a PowerShell dialog.
2. Check the CPU model and available profiles. Select a profile and compare the current and preview columns. Choose Windows defaults to clear other selections. Change the language and theme and confirm the preview stays visible.
3. Export the CPU TXT report. Use **Mitigations** to return without applying a change. Check that the dashboard reflects the same effective state.
4. If running as administrator and backups exist, open **Restore**, choose a date and review the preview. Cancel before applying.
5. Check the separate VBS, Memory integrity and LSA indicators. An unavailable Wininit event should leave LSA unconfirmed. Do not change the customer's security settings during this test.

## PT-BR

1. No PC que informou `Restricted`, abra **Proteções → Mitigações de CPU → Gerenciar perfis de CPU**. Confira se o editor aparece dentro do WatchBits sem abrir o PowerShell.
2. Confira o modelo da CPU e os perfis disponíveis. Selecione um perfil e compare as colunas atual e prévia. Escolha o padrão do Windows para desmarcar as demais opções. Troque o idioma e o tema e confira se a prévia foi preservada.
3. Exporte o TXT da CPU. Use **Mitigações** para voltar sem aplicar. Confira se as leituras em vigor continuam iguais.
4. Se estiver como administrador e já houver backups, abra **Restaurar**, escolha uma data e confira a prévia. Cancele antes de aplicar.
5. Confira os indicadores de VBS, Integridade da Memória e LSA separadamente. Se o evento Wininit estiver indisponível, a LSA deve aparecer como não confirmada. Preserve as configurações do cliente durante o teste.
