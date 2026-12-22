# Classics Room 03 LAB — host Windows isolado

Compilar no Windows x64 com .NET SDK 10 e runtime Edge WebView2 já instalado:
```powershell
dotnet publish room-host/ClassicsRoom.csproj -c Release -r win-x64 --self-contained false -o build/ClassicsRoom
```
Para execução direta, abra `build/ClassicsRoom/ClassicsRoom.exe`. O pacote contém `nova-sala/index.html` e todos os recursos locais. A aplicação usa origem virtual HTTPS reservada, sem servidor e sem ponte de comandos para o scanner. Links HTTPS de terceiros, acionados pelo usuário, são encaminhados ao navegador padrão. Downloads, permissões e objetos nativos são bloqueados na WebView. Nenhum jogo binário, ROM, emulador ou instalação automática. Fechar a janela descarta o player e o processo. O host depende de runtime WebView2 e .NET Desktop Runtime quando framework-dependent; publicar self-contained para distribuir .NET, após teste de tamanho/licenças. O HTML funciona também em navegador local, mas o YouTube pode recusar incorporação sem origem/referrer: usa-se o botão de origem externo.

O robô é uma arte original com animação CSS (não um modelo esquelético), narra com voz local portuguesa quando disponível; texto e fontes permanecem disponíveis offline. Os consoles são ilustrações 3D geométricas com botões da sala, não emulações físicas e não reproduções CAD. Curadoria original: `catalog.json` intacto, 100 registros; `catalog-data.js` é espelho local para `file://`. 71 vídeos e 29 referências Steam. Os links e permissões de reprodução não foram revalidados individualmente. Nenhuma publicação comercial autorizada.
