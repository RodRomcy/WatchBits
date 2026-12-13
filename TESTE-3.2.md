# WatchBits 3.2 · Field test / Teste em outro PC

## English

1. Copy just WatchBits.exe to a clean folder or USB drive. Launch it without network access. Try `--normal` to keep current privileges. Confirm that no driver installation is requested.
2. Select **Windows drive → Sensors**. Check CPU, motherboard, GPU temperatures and fans against a known monitor. Note whether PawnIO was already present. Unavailable sensors must stay unknown. ACPI zones are separate from CPU readings.
3. Click **Run smartctl** on a supported drive. Compare the model, temperature and available endurance with the manufacturer's tool. If access is denied, the first reading should remain available. Do not change execution policies.
4. Save the TXT and JSON reports, press F5 and confirm that the native readings and sensors refresh. Switch language and theme. Confirm that **Licenses** saves an archive with the notices and source files.
5. Check the other three tabs. Close the program. Check the USB drive for unexpected files and the temporary folder for any WatchBits-smart-* folder left by this session. Keep client reports private.

## Português (Brasil)

1. Copie apenas WatchBits.exe para uma pasta vazia ou pendrive. Abra sem internet. Use `--normal` para manter as permissões atuais. Confira se o programa abre sem pedir instalação de driver.
2. Clique em **Unidade do Windows → Sensores**. Compare temperaturas e ventoinhas da CPU, placa-mãe e GPU com um monitor de referência. Anote se o PawnIO já estava presente. Sensores indisponíveis devem continuar desconhecidos. Zonas ACPI aparecem separadas da CPU.
3. Use **Consultar smartctl** em um disco compatível. Compare modelo, temperatura e desgaste com a ferramenta do fabricante. Se o acesso for negado, confira se a leitura inicial foi preservada. Mantenha as políticas de execução do cliente.
4. Salve TXT e JSON e use F5 para renovar os dados nativos e sensores. Troque idioma e tema. Confira se **Licenças** salva um ZIP contendo avisos e arquivos de código-fonte.
5. Confira as outras três páginas. Feche o aplicativo e verifique se o pendrive ficou sem arquivos extras e se a pasta temporária WatchBits-smart-* criada pela consulta foi removida. Preserve a privacidade dos relatórios.
