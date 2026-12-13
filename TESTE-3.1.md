# WatchBits 3.1 · Field test / Teste em outro PC

## English

The checks below require no changes to system settings. Use a trusted copy and keep client reports private.

1. Launch WatchBits with a split-token administrator account. Cancel the elevation prompt and verify the dashboard opens. Try again with consent and verify the administrator indicator. Try `WatchBits.exe --normal` and a standard account. Check the account tooltip and confirm Startup lists the intended user.
2. Switch between Protection, Startup, Windows Tweaks and Gamer, change language and theme, then press F5. Verify that the four pages use the same window and the Gamer summary is visible without starting PowerShell.
3. Select Windows drive and check the model against the drive containing the Windows volume. Compare temperature, hours and reported wear with the manufacturer's tool. Verify that an HDD or a drive without a wear counter has no estimated remaining percentage. Check a machine with multiple drives if possible.
4. If available, select a trusted smartctl.exe and cancel at the path confirmation. Confirm only if authorized. Save TXT and JSON reports before pressing F5 to return to native readings. A controller may provide only some fields.
5. Check temperatures and fan targets. For a compatible WMI monitor, start it and press F5. Check RPM and percent separately. Do not treat missing data as zero. Verify `Equipamento.Saude` and `Equipamento.Sensores` in JSON.
6. Check that Power & CPU still opens and Balanced is the default AC base where available. Cancel the preview. On Gamer, use Review CPU and return. If available, compare two groups of PresentMon CSV files. No configuration change is required.

## Português (Brasil)

As verificações abaixo dispensam alterações no Windows. Use uma cópia confiável e mantenha os relatórios dos clientes em local privado.

1. Abra o WatchBits numa conta administrativa com elevação disponível. Cancele o pedido e confira se o painel abre. Repita aceitando a elevação e confira o indicador de administrador. Teste `WatchBits.exe --normal` e uma conta padrão. Confira a conta no botão do rodapé e as entradas de Inicialização.
2. Alterne entre Proteções, Inicialização, Windows Tweaks e Gamer. Troque o idioma e o tema e use F5. As quatro páginas devem ocupar a mesma janela. O resumo do Gamer deve aparecer sem iniciar o PowerShell.
3. Clique em Unidade do Windows e confira o modelo da unidade que contém o volume do sistema. Compare temperatura, horas e desgaste com a ferramenta do fabricante. Confira se HDs e unidades sem indicador de desgaste ficam sem percentual de vida estimado. Se possível, teste com vários discos.
4. Se disponível, selecione um smartctl.exe confiável e cancele na confirmação do caminho. Confirme apenas se tiver autorização. Salve os relatórios TXT e JSON antes do F5, que volta às leituras nativas. O controlador pode oferecer apenas parte dos campos.
5. Confira as temperaturas e os alvos das ventoinhas. Se tiver um monitor compatível com WMI, abra-o e pressione F5. Diferencie RPM e percentual. Leitura ausente não significa zero. Confira `Equipamento.Saude` e `Equipamento.Sensores` no JSON.
6. Abra Energia e CPU e confira a base Equilibrado para tomada, quando disponível. Cancele a prévia. Em Gamer, use Revisar CPU e volte. Se houver capturas, compare dois grupos de CSVs do PresentMon. Não é preciso aplicar ajustes.
