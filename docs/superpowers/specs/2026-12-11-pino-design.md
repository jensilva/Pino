# Pino: design

Data: 2026-12-11 · Status: aprovado pelo Anderson

## Intenção e porquê

O monitor Samsung Odyssey G7 do Anderson faz o Windows 11 embaralhar os ícones da área de trabalho a cada boot (o monitor provavelmente aparece com atraso ou numa resolução provisória, e o Explorer reorganiza os ícones para essa tela errada). Ele quer que os ícones fiquem sempre numa organização específica, escolhida por ele, sem precisar fazer nada e sem um app de interface "grosseira". Ferramentas existentes (DesktopOK, ReIcon) foram descartadas só pela aparência.

Sucesso: ligar o PC, acordar o monitor ou trocar de resolução e, em segundos, os ícones estarem no lugar certo, com o app quase invisível.

**Setup do Anderson:** dois monitores; ícones só no monitor principal (o G7). O embaralhamento acontece só no boot.

## Objetivos

- Guardar a posição de cada ícone da área de trabalho e restaurá-la sempre que algo a mudar, enquanto o app estiver travado.
- Reagir sozinho a: boot/login, monitor acordando, mudança de resolução ou DPI, reinício do Explorer.
- Interface mínima: um botão dropdown "liquid glass" no canto superior direito, que também trava/destrava.
- Iniciar com o Windows, sem pedir permissão de administrador.

## Não-objetivos

- Não aprende sozinho com arrastos (decidido pelo Anderson). Só salva quando ele trava.
- Não organiza ícones novos: arquivos que chegam ficam onde o Windows os puser até ele organizar e travar de novo.
- Sem janela de configurações, sem ícone na bandeja do sistema, sem assistente de instalação com várias telas.
- Não é um organizador tipo Fences (grupos, caixas, papéis de parede).

## Anti-objetivos (falharia mesmo "funcionando")

- Salvar a bagunça do Windows como se fosse o layout dele.
- Interface com cara de ferramenta antiga/utilitário genérico, ou que fique na frente das janelas dele.
- Ficar brigando com o Windows (ícones piscando/pulando em loop).
- Gastar CPU/memória perceptível em segundo plano.

## Comportamento (decidido com o Anderson)

**Dois estados:**

- **Primeira execução (sem layout salvo):** o app começa destravado e o botão diz "Organize e trave", para nunca salvar a bagunça do Windows sem querer. Daí em diante inicia sempre no último estado. *(chamada do Claude)*
- 🔒 **Travado:** qualquer ícone salvo que estiver fora da posição salva volta para ela, seja a mudança causada pelo Windows, pelo monitor ou por um arrasto. Ícones que não estão no layout salvo (novos) não são tocados.
- 🔓 **Destravado:** o app não interfere em nada.
- **Ao travar**, a organização atual de todos os ícones visíveis (inclusive os novos) vira o layout salvo.

**Botão dropdown "liquid glass"** (pedido do Anderson; referência visual: artifact "Botão Liquid Glass", https://claude.ai/artifact/HhWka5CU7ZuX2Usck5KiLS):

```
                                   ╭──────────────╮
                                   │ 🔒 Travado ▾ │   ← pílula de vidro, canto sup. direito
                                   ╰──────────────╯
                                   ╭──────────────────────╮
                                   │ 🔓 Destravar          │
                                   │ ↺  Restaurar agora    │
                                   │ ⟲  Layout anterior ▸  │
                                   │ ✕  Sair               │
                                   ╰──────────────────────╯
```

- Fica no canto superior direito do monitor principal, fora da barra de tarefas e do Alt+Tab.
- **Visual do botão (copiar do artifact):** pílula totalmente arredondada (altura ~52 px no artifact; no app pode ser um pouco menor), fundo branco translúcido em gradiente vertical (≈17% → 5% → 9%), desfoque do que está atrás (~16 px) com saturação ~190% e brilho ~1,12, contorno interno claro no topo (~60%) e mais fraco nas laterais/base, reflexo radial no canto superior esquerdo e outro mais suave no inferior direito, sombra externa suave (0 10 28 px, ~38% preto). Texto branco ~94%, semibold, fonte Segoe UI Variable. Hover: cresce ~4,5% com mola; clique: encolhe para ~97%.
- **Variante de confirmação verde** (a "Gravada" do artifact): mesmo vidro tingido de verde (#4ADE80) com texto #7AF0AB e leve brilho. Aparece por alguns segundos depois de travar ("Gravado") ou de restaurar ("Restaurado"), e volta ao normal.
- **Menu dropdown:** mesmo material de vidro, cantos arredondados, abre logo abaixo do botão com a mesma animação de mola. Itens: Travar/Destravar (alterna), Restaurar agora, Layout anterior (submenu com as últimas versões e a data), Sair. Fecha ao clicar fora ou com Esc.
- **Em repouso** o botão fica mais apagado (opacidade reduzida) e acende com o mouse em cima. Com o mouse em cima, também mostra quando o layout foi salvo.
- Textos em português.

**Ícone salvo que foi apagado:** a posição dele é ignorada; os demais não se mexem. Ao travar de novo, ele sai do layout.

## Abordagens consideradas

1. **C# / .NET, nativo do Windows (escolhida pelo Anderson).** Acesso às posições pela interface COM oficial do Explorer, reação a eventos do sistema, botão bonito fácil de fazer em WPF. Custo: runtime .NET ou exe maior com runtime embutido.
2. **Rust ou C++ puro.** Exe minúsculo, sem dependências, mas bem mais trabalho para o acabamento visual e iterações mais lentas.
3. **Script (AutoHotkey/PowerShell).** Rápido de fazer, mas visual grosseiro e detecção de eventos frágil. Descartado.

## Como (decisões técnicas, chamadas do Claude, não do Anderson)

- **Plataforma:** .NET 8, WPF, Windows 11 x64. Publicado como exe único self-contained (sem exigir instalar .NET).
- **Leitura/escrita de posições:** `IShellWindows::FindWindowSW(SWC_DESKTOP)` → `IShellBrowser` → `QueryActiveShellView` → `IFolderView`/`IFolderView2`. Ler com `Items` + `GetItemPosition`; posicionar com `SelectAndPositionItems` (`SVSI_POSITIONITEM`). Nada de injetar memória no processo do Explorer.
- **Identidade do ícone:** nome de análise (parsing name) do item, que é estável entre boots. Atalhos de sistema (Lixeira, Este Computador) também entram.
- **Layout salvo junto com a configuração de tela** de todos os monitores (posição, resolução e DPI de cada um), porque as coordenadas dos ícones são relativas à área de trabalho inteira e o segundo monitor acordando atrasado também pode bagunçar. Ícones salvos que o Windows jogar no segundo monitor voltam para o principal. Ponto central para o bug do G7: enquanto a tela atual não bate com a salva (monitor ainda em resolução provisória), o app espera e não restaura; quando bate, restaura. Se a tela estiver numa configuração diferente da salva (ex.: jogo em tela cheia trocando resolução), o botão mostra "Resolução diferente" e o app só espera; quando a configuração salva voltar, ele retoma e restaura sozinho. Conta para a comparação: resolução, DPI e arranjo dos monitores; taxa de atualização e HDR não contam. *(chamada do Claude)*
- **A espera é só um portão, não o gatilho:** se o Windows embaralhar com a resolução já correta, o modo travado reverte do mesmo jeito, depois de a tela ficar estável por alguns segundos.
- **Diagnóstico primeiro:** a causa exata do bug do G7 ainda é hipótese. O primeiro entregável é um log leve (eventos de tela, resolução reportada e mudanças nas posições, com horário) para o Anderson rodar em alguns boots; ele confirma a hipótese antes de afinar a lógica de restauração. O log fica disponível depois também, desligado por padrão. *(chamada do Claude)*
- **Detecção** (o boot é o caso principal; os outros eventos ficam por segurança, custam quase nada): `WM_DISPLAYCHANGE`, `WM_DPICHANGED`/`WM_SETTINGCHANGE`, retomada de suspensão (`WM_POWERBROADCAST`), mensagem `TaskbarCreated` (reinício do Explorer), mais uma checagem periódica leve (a cada ~2 s) enquanto travado, para pegar arrastos e mudanças sem evento.
- **Restauração com calma:** espera as mudanças pararem (~1,5 s sem alteração) antes de restaurar, e no máximo algumas tentativas seguidas; se o Windows continuar desfazendo, para e avisa no botão em vez de entrar em loop.
- **"Organizar automaticamente":** ao travar, o app desliga `FWF_AUTOARRANGE` via `IFolderView2::SetCurrentFolderFlags`. "Alinhar à grade" fica como está.
- **Vidro no WPF:** o Anderson usa Wallpaper Engine (fundo animado, hoje quase todo preto), então não dá para recortar o papel de parede. O vidro é desenhado pelo próprio app com transparência por pixel: gradiente translúcido, contornos internos, reflexos e sombra do artifact, que sobre fundo escuro ficam praticamente idênticos ao original. Por baixo, tentar o acrílico do Windows 11 (`DWMWA_SYSTEMBACKDROP_TYPE`) para ter desfoque real do que está atrás; se o recorte em pílula não ficar limpo com o acrílico, fica só o vidro desenhado. *(chamada do Claude)*
- **Botão sem ficar na frente das janelas:** a janela fica presa ao nível da área de trabalho (não "sempre no topo"), visível só quando a área de trabalho está à mostra. Isso evita cobrir o botão de fechar de janelas maximizadas no canto superior direito. `WS_EX_TOOLWINDOW` para sumir da barra de tarefas e do Alt+Tab.
- **Armazenamento:** `%APPDATA%\Pino\layout.json` com o layout atual, mais as últimas 10 versões (usadas por "voltar a um layout anterior").
- **Inicialização:** entrada em `HKCU\Software\Microsoft\Windows\CurrentVersion\Run`, criada na primeira execução. Instância única.
- **Entrega:** instalador .exe com o logo do app (pedido do Anderson). Proposta: Velopack, que gera o `Setup.exe` a partir do Linux, instala por usuário sem pedir administrador, cria atalho e desinstalador, e permite atualizações depois. App compilado no Linux (WPF com `EnableWindowsTargeting`) e entregue no PC do Anderson pela pasta do projeto. *(chamada do Claude)*
- **Nome e logo:** o app se chama **Pino**. Logo = "Logo v6" do artifact do Anderson (três quadrados arredondados em L + alfinete inclinado 45° no lugar do quarto quadrado), versões clara (#F4F5F7) e escura (#14161A) em `assets/logo/`. Usado no instalador, no exe (.ico com 16/24/32/48/64/256 px, versão clara com fundo #16181D arredondado para legibilidade em barras claras: chamada do Claude) e no menu Iniciar. Sem assinatura de código: na primeira vez o SmartScreen pede "Mais informações → Executar assim mesmo". *(chamada do Claude)*
- **Build e teste:** código compilado no ambiente do Claude e testado no PC do Anderson (o comportamento real depende do Explorer e do G7). Lógica pura (comparar layouts, decidir quando restaurar) com testes automatizados; a parte COM/visual validada manualmente na máquina dele.

## Deixado para quem constrói

- Valores finos do vidro (opacidades, tempos de animação), desde que fiquem fiéis ao artifact de referência.
- Intervalos exatos de debounce/checagem e número de tentativas.
- Formato interno do JSON.
- Nome do executável.

## Revisão após o primeiro teste (2026-12-12)

- **Visual trocado a pedido do Anderson:** o vidro "liquid glass" saiu (lembrava Windows Vista). Agora o botão é **outline**: pílula com borda arco-íris (vermelho → laranja → amarelo → verde → ciano → azul → magenta), fundo quase transparente, logo oficial v6 à esquerda e texto curto. O menu usa painel escuro com a mesma borda arco-íris. No hover, a borda ganha um brilho suave.
- **Textos:** sem layout salvo o botão diz só **Travar** (era "Organize e trave").
- **Feedback de erro:** se o Pino não conseguir ler os ícones ou gravar, o botão mostra "Não consegui ler os ícones" / "Não consegui gravar" em vez de não fazer nada.
- **Log sempre ligado** (`%APPDATA%\Pino\diagnostico.log`, máx. 5 MB), com eventos de tela, mudanças de ícones, cliques e erros de COM. O modo `--diagnostico` continua existindo, mas não é mais necessário para investigar.
- **Instalador** mostra o logo na tela de instalação.

## Incidente de 2026-12-13: briga com "Alinhar à grade"

Log: o Pino restaurou os ícones exatamente nas posições salvas e, ~2 s depois, o Windows os moveu de novo (desvios de 10 a 110 px no eixo vertical). As posições salvas seguiam uma grade com linhas a cada 147 px; a grade do Windows naquele momento tinha linhas a cada 157 px (o espaçamento de ícones mudou, provavelmente pela troca de escala no boot). Com "Alinhar à grade" ligado, o Windows encaixa cada ícone restaurado na grade nova, o Pino vê a diferença e restaura de novo.

Decisão: ao travar **e antes de cada restauração**, o Pino desliga "Organizar automaticamente" **e** "Alinhar ícones à grade" (`FWF_SNAPTOGRID`). Isso substitui a decisão anterior de deixar a grade como estava.

## Incidente de 2026-12-26: botão sumiu depois de reiniciar o monitor

- Boot com o G7 em 640x480 a 100% como principal; depois de reiniciado, ele voltou em 3840x2160 a 150%.
- O botão era posicionado por `SystemParameters.WorkArea`, que o WPF converte com o DPI de quando o processo abriu (100%). Com o monitor a 150%, a conta jogava o botão para fora da tela. O atalho não ajudava: a segunda instância só saía.
- Correção (1.0.5): posição calculada em pixels reais (Win32: monitor principal, `rcWork`, `GetDpiForWindow`) a cada evento de tela e a cada 2 s; abrir o atalho com o Pino rodando traz o botão de volta ("Estou aqui").
- `WM_SETTINGCHANGE` chega por SendMessage e chamar o Explorer dentro dele dava `RPC_E_CANTCALLOUT_ININPUTSYNCCALL`; os eventos agora são tratados depois (BeginInvoke), e um Tick não roda dentro de outro.
- O log passa a registrar a linha `tela` sempre que a configuração de monitores muda.
- Visual: contorno em degradê branco e cinza no lugar do arco-íris.
