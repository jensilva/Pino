<div align="center">

<img src="assets/logo/pino-icon-512.png" width="112" alt="Logo do Pino" />

# Pino

**Seus ícones da área de trabalho sempre no lugar.**

[![Baixar para Windows](https://img.shields.io/badge/Baixar_para_Windows_11-Pino--win--Setup.exe-16181D?style=for-the-badge&logo=windows11&logoColor=white)](https://github.com/jensilva/Pino/releases/latest/download/Pino-win-Setup.exe)

<sub>Windows 11 x64 · instala sem pedir administrador · <a href="https://github.com/jensilva/Pino/releases/latest">todas as versões</a></sub>

</div>

---

Alguns monitores (como o Samsung Odyssey G7) aparecem atrasados ou numa resolução provisória quando o PC liga, e o Windows aproveita para espalhar os ícones da área de trabalho. O **Pino** guarda a organização que você escolheu e devolve cada ícone ao lugar, sozinho e em segundos. Sem janelas, sem ícone na bandeja: só um botãozinho discreto, de contorno branco e cinza, no canto superior direito.

## Como usar

1. **Instale** com o `Pino-win-Setup.exe`. Na primeira vez o Windows pode mostrar o SmartScreen: clique em **Mais informações → Executar assim mesmo**.
2. O botão com o logo do Pino aparece no canto superior direito dizendo **Travar**.
3. Arrume os ícones do jeito que você quer.
4. Clique no botão e escolha **Travar**. Ele mostra **Gravado** por um instante.

Pronto. A partir daí, se o Windows, o monitor ou um arrasto sem querer tirar um ícone do lugar, o Pino coloca de volta e mostra **Restaurado**. Ele inicia junto com o Windows.

Quer reorganizar? Clique em **Destravar**, mude o que quiser e **Travar** de novo.

### O menu

| Opção | O que faz |
| --- | --- |
| **Travar / Destravar** | Travar salva a organização atual e passa a protegê-la. Destravado, o Pino não mexe em nada. |
| **Restaurar agora** | Devolve tudo ao lugar imediatamente. |
| **Layout anterior** | Lista as últimas 10 organizações salvas, com data e hora. Escolher uma trava e aplica ela na hora. |
| **Sair** | Fecha o Pino até o próximo login. |

### O que o botão diz

| Botão | Significado |
| --- | --- |
| 🔒 **Travado** | Protegendo seus ícones. |
| 🔓 **Destravado** | Você está livre para reorganizar. |
| **Resolução diferente** | A tela está numa resolução diferente da salva (monitor ainda acordando ou um jogo em tela cheia). O Pino espera e restaura quando a resolução normal voltar. |
| **Não consegui restaurar** | O Windows desfez a restauração várias vezes seguidas. O Pino tenta de novo depois de 1 minuto, ou use **Restaurar agora**. |
| **Não consegui ler os ícones** | O Windows não deixou o Pino ver a área de trabalho naquele momento. Tente de novo em alguns segundos; se continuar, mande o log (abaixo). |

Passe o mouse sobre o botão para ver quando a organização foi salva. Em repouso ele fica bem apagado, e nunca aparece por cima das suas janelas.

## Bom saber

- **Ícones novos ficam livres.** Um arquivo que acabou de chegar na área de trabalho fica onde o Windows o colocou. Quando você o arrumar e travar de novo, ele passa a ser protegido.
- **Ícone apagado ou renomeado** simplesmente deixa de ser protegido; os outros não se mexem.
- **Organizar ícones automaticamente** e **Alinhar ícones à grade** são desligados ao travar e antes de cada restauração. Com a grade ligada, o Windows puxa os ícones de volta para a grade dele (que muda de tamanho quando a escala da tela muda) e fica brigando com o Pino.
- **Dois monitores** são suportados: ícones que o Windows jogar no monitor secundário voltam para o principal.
- **Jogos que trocam a resolução** não atrapalham: o Pino espera e arruma ao sair do jogo.
- **Wallpaper Engine** funciona normalmente.
- **Sumiu o botão?** Abra o atalho do Pino de novo: o app que já está rodando traz o botão de volta para o canto e mostra "Estou aqui".

## Algo deu errado?

O Pino anota o que acontece (eventos de tela, ícones que mudaram, erros) num log leve, sempre ligado e limitado a 5 MB. Para pegar:

1. Aperte **Win + R**, cole `%APPDATA%\Pino` e dê Enter.
2. Envie os arquivos `diagnostico.log` e, se existir, `erros.log`.

## Onde ficam os dados

Tudo em `%APPDATA%\Pino\`: `layout.json` (organização atual), `history\` (últimas 10), `state.json` (travado ou não) e os logs. Para desinstalar, use **Configurações → Aplicativos**; a inicialização automática é removida junto.

## Para desenvolvedores

Projeto em C# / .NET 8 + WPF.

```bash
dotnet test                 # testes da lógica (rodam em qualquer sistema)
dotnet build -c Release     # compila tudo (no Linux usa EnableWindowsTargeting)
tools/make-icon.sh          # regenera o .ico a partir do logo
tools/pack.sh 1.0.0         # gera Releases/Pino-win-Setup.exe com Velopack (dotnet tool install -g vpk)
```

| Pasta | Conteúdo |
| --- | --- |
| `src/Pino.Core` | Modelos, persistência, cálculo de movimentos e a máquina de estados (`Guardian`, `PinoEngine`). Sem dependência de Windows. |
| `src/Pino.App` | Acesso aos ícones pelo COM do Explorer (`IFolderView2`), eventos do Windows e o botão outline. |
| `tests/` | Testes xUnit do Core. |
| `docs/superpowers/` | Design e plano de implementação. |

## Créditos

Pino foi idealizado e testado por [@jensilva](https://github.com/jensilva), com código escrito com a ajuda do Claude.
