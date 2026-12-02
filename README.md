# Mira com Mouse para Ryujinx-Nextendo

Jogue Splatoon 3 com teclado e mouse no Windows x64. O deslocamento do mouse alimenta o sensor de movimento do Pro Controller emulado. A câmera, os limites de inclinação e parte da resposta da mira continuam sob controle do jogo. Projeto comunitário independente.

## Instalar

1. Baixe e abra **Instalar-Mira.exe** na [última release](https://github.com/yurimg31/ryujinx-mouse-aim/releases/latest).
2. Escolha **Baixar Nextendo e instalar a mira** e clique em **Instalar**. Se já tiver o emulador, escolha **Usar um Nextendo que já está instalado**. O instalador procura a instalação anterior, a pasta ao lado do instalador, um Ryujinx em execução, Downloads e pastas Games. **Procurar** aceita a pasta com Ryujinx.exe ou a pasta acima de publish.
3. Abra **Nextendo com Mira** na área de trabalho. Na primeira instalação, faça a configuração inicial do Nextendo com os arquivos do seu console, sua cópia do jogo e, para serviços que a exigirem, sua própria conta.

A instalação automática consulta as releases do [Nextendo](https://git.nextendo.network/NextendoNetwork/Ryujinx-Nextendo/releases) e da mira. Se o Nextendo avançar antes de haver uma mira compatível, o instalador mostra as duas versões e oferece a combinação validada. A v4 é para Nextendo **1.10.7 Windows x64**. A identidade do executável e do pacote oficial é conferida por SHA-256. Para uma instalação existente, o executável com a mira é criado ao lado do original. Se o GitHub estiver indisponível, o instalador pode usar a mira embutida. Uma instalação nova precisa de acesso ao servidor de downloads oficial.

## Jogar

Nas configurações de controles do Nextendo, selecione **Jogador 1 → Teclado → Pro Controller** e abra **Mirar com Mouse – Splatoon 3**. Defina a sensibilidade horizontal e vertical, os botões do mouse e a tecla de captura. Salve a mira e aplique as configurações de controle. Ative os controles por movimento dentro do Splatoon 3. Com a janela do jogo em foco, **F7** captura ou solta o mouse por padrão.

**Antecipar mira vertical** é opcional. Experimente no treino mantendo a mesma sensibilidade para comparar. O controle virtual adianta ligeiramente a inclinação durante o movimento e volta ao ângulo medido após a parada. A integração de rede e o funcionamento de partidas entre PCs não foram validados por este projeto.

## Atualizar ou remover

Execute o instalador novamente para atualizar. O modo automático guarda o emulador em `%LOCALAPPDATA%\NextendoMouseAim\versions`. Para voltar ao emulador original, execute **Ryujinx.exe**. Para retirar a integração, feche o emulador e remova **Ryujinx.MouseAim.exe**, **MouseAim.Start.exe** e o atalho **Nextendo com Mira**. Preserve as pastas de dados e saves.

## Desenvolvimento e créditos

Este projeto foi **vibe codado com auxílio do OpenAI Codex**. O autor orientou o comportamento e testou a mira no jogo. O código do instalador é C# com Windows Forms e .NET Framework. O pacote da mira contém os blocos necessários para reproduzir o executável validado e um manifesto de integridade.

- **Ryujinx Team and Contributors** e **NextendoNetwork** desenvolveram o emulador, o sistema de entrada, a interface e a distribuição que este projeto usa. [Ryujinx-Nextendo](https://git.nextendo.network/NextendoNetwork/Ryujinx-Nextendo)
- A matemática do sensor virtual foi adaptada do **Kalamar**. Os avisos de licença incluem **The Kalamar contributors**, **Valiantsin Dzerakh** e **daniel-madrid-07**, creditado no trabalho anterior de mouse para giroscópio. [Kalamar](https://github.com/CyriacFR/Kalamar) · [Avisos de licença](source/licenses)
- O espelho público de **KKiiya** serviu de referência para compilar e comparar a camada de entrada. **Savage Wind**, **Longshot** e **Epic KM** foram consultados para comparar abordagens de mira. [Espelho do Nextendo](https://github.com/KKiiya/Ryujinx-Nextendo) · [Savage Wind](https://github.com/Revivedx/SavageWindRecomp) · [Longshot](https://github.com/Recomper/Longshot) · [Epic KM](https://github.com/Alios5/epic-km)

Para compilar o instalador no Windows, execute `.\build.ps1`. O resultado fica em `dist\Instalar-Mira.exe`. Para testar download, reconstrução do executável, reinstalação e atalho em uma pasta isolada, execute `.\tools\test.ps1`. O código da integração está no [patch da mira](source/mouse-gyro.patch), com as [instruções para mantenedores](source/README.md) e a [correção de perfis](source/keyboard-profile.patch). Para gerar novamente o pacote de distribuição a partir dos executáveis exatos da v4, use `python tools/make_payload.py Ryujinx.exe Ryujinx.MouseGyro4.exe`.
