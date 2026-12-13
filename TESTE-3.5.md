# WatchBits 3.5.1 · Field test / Teste em outro PC

## English

1. Click the Windows version in the header. Confirm that Settings opens to **Windows Update**.
2. In **Protection → Control Flow Guard**, compare the global status and existing program rules with Windows Security. Check names and paths. A failed query should display **Unavailable**. There is no need to change a security setting for this test.
3. Open **Power & CPU → Plan settings**. Compare the AC and battery values for `PERFCHECK` (ms), `IDLEDEMOTE` (%) and `IDLEPROMOTE` (%) with `powercfg /qh SCHEME_CURRENT SUB_PROCESSOR`. The command prints hexadecimal indices.
4. In **Profiles & tweaks**, choose the active plan as the base and the custom profile. Change a draft value for each setting. Check that an empty interval blocks **Review** and a valid value restores it. Review the differences and cancel without applying.
5. Switch language and theme. Refresh with F5 and check the TXT and JSON reports. Review any paths before sharing them.
6. On the affected PC, select **CPU mitigations → Manage CPU profiles**. If the script is blocked, check the native readings and select **Copy diagnostics**. Confirm the text omits account names and temporary paths. Leave PowerShell policies unchanged.
7. If the global CFG button is available, review its label and cancel the prompt. Refresh and confirm the policy and per-app rules are unchanged.

## PT-BR

1. Clique na versão do Windows no cabeçalho. Confira se as Configurações abrem em **Windows Update**.
2. Em **Proteções → Control Flow Guard**, compare o estado global e as regras existentes com a Segurança do Windows. Confira os nomes e caminhos. Uma falha de leitura deve aparecer como **Consulta indisponível**. O teste dispensa mudanças nas proteções.
3. Abra **Energia e CPU → Ajustes do plano**. Compare os valores de tomada e bateria de `PERFCHECK` (ms), `IDLEDEMOTE` (%) e `IDLEPROMOTE` (%) com `powercfg /qh SCHEME_CURRENT SUB_PROCESSOR`. O comando exibe os índices em hexadecimal.
4. Em **Perfis e ajustes**, escolha o plano ativo como base e o perfil **Personalizado**. Altere os três ajustes no rascunho. Confira se apagar o intervalo bloqueia **Revisar** e se informar um valor válido libera o botão. Revise as diferenças e cancele sem aplicar.
5. Troque o idioma e o tema. Atualize com F5 e confira os relatórios TXT e JSON. Revise os caminhos antes de compartilhar os arquivos.
6. No PC afetado, clique em **Mitigações de CPU → Gerenciar perfis de CPU**. Se houver bloqueio, confira as leituras nativas e clique em **Copiar diagnóstico**. Verifique se o texto omite nomes de conta e caminhos temporários. Mantenha as políticas do PowerShell.
7. Se o botão de CFG global estiver disponível, confira o rótulo e cancele a confirmação. Atualize e verifique se a política e as regras por aplicativo continuam iguais.
