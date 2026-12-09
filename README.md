# Baixador de XML NF-e

Aplicativo desktop para Windows (C# / .NET 8 / Windows Forms) que baixa em lote os XML de NF-e a partir de uma lista de chaves de acesso, usando o web service **NFeDistribuicaoDFe** do Ambiente Nacional e um **certificado digital A1**.

Também tem um modo **sem certificado**, que só valida e decompõe as chaves e ajuda na consulta manual pelo portal da NF-e.

> O programa não envia telemetria e só se comunica com os servidores da SEFAZ.
> Ele não resolve, contorna nem automatiza captcha.

---

## Como usar

### 1. Configurar (botão **⚙ Configurações**)

| Opção | Descrição |
|---|---|
| Pasta de destino | Onde os XML são gravados. Subpastas: nenhuma, por CNPJ do destinatário ou `CNPJ\AAAA-MM`. |
| Certificado | **Arquivo .pfx/.p12** (com senha; botão *Testar certificado* mostra titular, CNPJ e validade) ou **Instalado no Windows** (lista de `CurrentUser\My` e `LocalMachine\My` com chave privada; os vencidos aparecem em vermelho e não podem ser escolhidos; só o thumbprint é guardado). |
| Lembrar senha | Guarda a senha do .pfx criptografada com DPAPI (só o mesmo usuário do Windows consegue ler). Sem essa opção a senha fica só na memória e é pedida a cada execução do programa. |
| CNPJ do interessado | Preenchido com o CNPJ do certificado. Pode ser trocado pelo de uma filial **com a mesma raiz** (8 primeiros dígitos) para consultar as notas da filial usando o certificado da matriz. O programa avisa se a raiz for diferente. |
| CNPJs de filiais | Um por linha (mesma raiz). Usados quando a linha colada não traz CNPJ. |
| Tentar cada CNPJ | Desligado por padrão. Se a linha não tiver CNPJ, tenta o interessado e cada filial até encontrar. **Gasta mais consultas.** |
| UF do autor | `cUFAutor` (código IBGE). Padrão 42 - SC. |
| Ambiente | Produção (padrão) ou Homologação. |
| Intervalo | Segundos entre consultas (padrão 3, mínimo 1). |
| URL da consulta pública | Usada no modo sem certificado. |

As configurações ficam em `%AppData%\BaixadorXmlNFe\config.json` e os logs em `%AppData%\BaixadorXmlNFe\logs\` (a senha nunca é registrada).

### 2. Colar as chaves

- No Excel, copie a coluna das chaves e pressione **Ctrl+V** na janela (ou clique em **Colar**). Também dá para **Importar .txt/.csv**.
- Opcionalmente copie **duas colunas**: `Chave | CNPJ do destinatário`. Com o CNPJ na linha, a consulta é feita em nome dele.
- O programa remove tudo que não for dígito, descarta linhas vazias e cabeçalhos, remove duplicadas e valida cada chave (44 dígitos, UF, mês e dígito verificador). O contador mostra total, válidas, inválidas e duplicadas removidas.
- Dica: formate a coluna como **Texto** no Excel. Se a chave aparecer como `4,22E+43`, o Excel já perdeu os dígitos.

### 3. Escolher o modo e clicar em **Iniciar**

**Com certificado (baixar XML)**
- As chaves são consultadas uma por vez, respeitando o intervalo, sem travar a tela. **Cancelar** interrompe e mantém as restantes como *Pendente*.
- Cores na grade: **verde** = XML completo (ou já baixado), **amarelo** = só resumo/eventos, **vermelho** = erro, não localizada ou chave inválida.
- Arquivos gravados (UTF-8):
  - `{chave}-procNFe.xml`: XML completo
  - `{chave}-resumo.xml`: só resumo. Falta a **manifestação do destinatário** (Ciência da Operação) para a SEFAZ liberar o XML completo.
  - `{chave}-evento-{n}.xml`: eventos (cancelamento, CC-e etc.)
- Se o `{chave}-procNFe.xml` já existir em qualquer subpasta do destino, a chave é marcada como **Já baixado** e não é consultada de novo.
- **cStat 656 (consumo indevido)**: o lote para na hora. Aguarde cerca de **1 hora** e clique em **Retomar pendentes**.
- Erros de rede, timeout ou certificado ficam registrados na linha e o lote continua na próxima chave.

**Sem certificado (validar e consultar no portal)**
- A SEFAZ não fornece o XML sem certificado. Este modo só valida e decompõe as chaves.
- Ao clicar em **Iniciar**, o programa valida as chaves e abre o **portal da NF-e numa janela do próprio programa** (navegador Edge WebView2 embutido), uma chave por vez, com o campo da chave já preenchido. Você resolve o captcha (ou faz o login, se o portal pedir), consulta e clica em **Próxima chave**. O programa nunca interage com o captcha.
- Essa janela é **somente para visualização**: downloads ficam bloqueados.
- Se o WebView2 Runtime não estiver instalado, o portal abre no navegador padrão, com a chave copiada.
- Chaves cujo XML já está na pasta de destino ficam marcadas e não entram na fila.
- Fora da consulta guiada: **Consultar no portal**, o menu do botão direito ou dois cliques numa chave sem XML também abrem o portal com a chave copiada.

### 4. Visualizar em PDF (dois cliques)

Dê **dois cliques** em uma linha da grade de resultados (ou clique em **Visualizar PDF**), em qualquer modo:

- Se o XML completo daquela chave estiver na pasta de destino (baixado agora ou antes), o programa gera o **DANFE** em PDF a partir do XML e grava `{chave}-danfe.pdf` ao lado do XML. O layout é simplificado e inclui o código de barras da chave.
- Se só houver o resumo, gera um PDF com os dados do resumo (emitente, valor, situação e protocolo) e um aviso de que falta a manifestação.
- Se não houver XML (modo sem certificado, chave não localizada etc.), gera uma ficha com os dados da chave e o resultado da consulta.

Os PDFs que não são DANFE ficam em `%TEMP%\BaixadorXmlNFe\pdf` e levam a marca "SEM VALOR FISCAL". Eles abrem no leitor de PDF padrão do Windows. Nada é enviado para fora: o PDF é gerado no próprio computador.

### 5. Exportar

**Exportar relatório (.csv)** gera um arquivo com separador `;` e UTF-8 com BOM, que abre direto no Excel. A chave e os CNPJs saem como texto (`="..."`) para o Excel não convertê-los em notação científica.

---

## Compilar

Pré-requisito: [SDK do .NET 8](https://dotnet.microsoft.com/download/dotnet/8.0) no Windows (ou Visual Studio 2022 17.8+ com a carga ".NET desktop").

```powershell
git clone https://github.com/yangbrick/Baixar-NFe-por-chave-em-lote-com-certificado-A1.git
cd Baixar-NFe-por-chave-em-lote-com-certificado-A1
dotnet build
dotnet test
dotnet run --project src\BaixadorXmlNFe
```

## Publicar o executável único (self-contained, win-x64)

```powershell
dotnet publish src\BaixadorXmlNFe -p:PublishProfile=win-x64
```

Ou, sem o perfil:

```powershell
dotnet publish src\BaixadorXmlNFe -c Release -r win-x64 --self-contained true -p:PublishSingleFile=true -p:IncludeNativeLibrariesForSelfExtract=true -p:EnableCompressionInSingleFile=true
```

O arquivo `publish\win-x64\BaixadorXmlNFe.exe` (cerca de 65 MB) roda em qualquer Windows 10/11 x64 sem instalar o .NET. Como o executável não é assinado, o Windows SmartScreen pode pedir confirmação na primeira execução.

---

## Estrutura do código

```
src/
  BaixadorXmlNFe.Core/            biblioteca (net8.0), sem dependência de interface
    Modelos/                      ChaveNFe, ItemConsulta, Configuracoes, RespostaDistribuicao, CertificadoInfo...
    Servicos/
      ChaveNFeValidator.cs        validação, DV módulo 11 e decomposição da chave
      EntradaChavesParser.cs      interpretação do texto colado/importado
      SefazDistribuicaoService.cs SOAP 1.2 nfeDistDFeInteresse (consChNFe) e leitura do retDistDFeInt
      SefazHttpClientFactory.cs   HttpClient com TLS mútuo (certificado do cliente), TLS 1.2+
      DocZipDecoder.cs            Base64 + GZip do docZip
      CertificadoService.cs       .pfx, repositório do Windows, CNPJ do certificado ICP-Brasil
      ConfigService.cs            config.json e senha com DPAPI
      ProcessadorLote.cs          fila sequencial, intervalo, 656, cancelamento, "Já baixado"
      ArmazenamentoXmlService.cs  nomes de arquivo e subpastas
      RelatorioCsvService.cs      CSV para o Excel
      LogService.cs               log diário
      Danfe/                      leitura do XML, DANFE em PDF (PDFsharp) e código de barras Code 128
      Manifestacao/               interface preparada para a manifestação do destinatário
  BaixadorXmlNFe/                 Windows Forms (net8.0-windows): MainForm, ConfiguracoesForm
tests/
  BaixadorXmlNFe.Tests/           xUnit: chave/DV, docZip, SOAP, lote, CSV, certificado, CNPJ
```

A versão que depende do .NET instalado (bem menor) pode ser gerada com:

```powershell
dotnet publish src\BaixadorXmlNFe -c Release -r win-x64 --self-contained false -p:PublishSingleFile=true -p:EnableCompressionInSingleFile=false
```

Ela roda com o .NET Desktop Runtime 8 ou superior (por exemplo, o 9).

### Próximo passo previsto: manifestação do destinatário

A interface `IManifestacaoDestinatarioService` e os endereços de `NFeRecepcaoEvento4` em `SefazEndpoints` já estão prontos para implementar o evento **210210 (Ciência da Operação)**, com assinatura XML do `infEvento` usando o mesmo certificado e o mesmo `SefazHttpClientFactory`. Depois da manifestação, basta consultar a chave de novo para receber o `procNFe` no lugar do resumo.

---

## Observações

- A conexão com a SEFAZ usa a validação padrão do Windows para o certificado do servidor. Se aparecer erro de "conexão segura", confira se a cadeia de certificados ICP-Brasil está instalada no Windows.
- A Distribuição DF-e não atende NFC-e (modelo 65); essas chaves são sinalizadas e não são consultadas.
- O ano da emissão vem da chave com 2 dígitos e é exibido como `20AA-MM`.
