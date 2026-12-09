using System.ComponentModel;
using System.Diagnostics;
using System.Security.Cryptography;
using System.Security.Cryptography.X509Certificates;
using System.Text;
using BaixadorXmlNFe.Core.Modelos;
using BaixadorXmlNFe.Core.Servicos;
using BaixadorXmlNFe.Core.Servicos.Danfe;

namespace BaixadorXmlNFe.UI;

/// <summary>Tela principal.</summary>
internal sealed class MainForm : Form
{
    private static readonly Color CorVerde = Color.FromArgb(198, 239, 206);
    private static readonly Color CorAmarela = Color.FromArgb(255, 235, 156);
    private static readonly Color CorVermelha = Color.FromArgb(255, 199, 206);

    private readonly ConfigService _configService = new();
    private Configuracoes _cfg;
    private string? _senhaSessao;

    private List<EntradaChave> _entradas = new();
    private readonly BindingList<ItemConsulta> _itens = new();
    private CancellationTokenSource? _cts;
    private bool _executando;

    // Entrada
    private readonly DataGridView _gridEntrada = new();
    private readonly Label _lblContador = new() { AutoSize = true, Padding = new Padding(8, 6, 0, 0) };
    private readonly Button _btnColar = new() { Text = "Colar", AutoSize = true };
    private readonly Button _btnLimpar = new() { Text = "Limpar", AutoSize = true };
    private readonly Button _btnImportar = new() { Text = "Importar .txt/.csv", AutoSize = true };

    // Modo e ações
    private readonly RadioButton _rbComCertificado = new() { Text = "Com certificado (baixar XML)", AutoSize = true, Checked = true };
    private readonly RadioButton _rbSemCertificado = new() { Text = "Sem certificado (validar e consultar no portal)", AutoSize = true };
    private readonly Button _btnIniciar = new() { Text = "▶ Iniciar", AutoSize = true };
    private readonly Button _btnCancelar = new() { Text = "■ Cancelar", AutoSize = true, Enabled = false };
    private readonly Button _btnRetomar = new() { Text = "Retomar pendentes", AutoSize = true, Enabled = false };
    private readonly Button _btnAbrirPasta = new() { Text = "Abrir pasta dos XML", AutoSize = true };
    private readonly Button _btnPortal = new() { Text = "Consultar no portal", AutoSize = true };
    private readonly Button _btnPdf = new() { Text = "Visualizar PDF", AutoSize = true };
    private readonly Button _btnExportar = new() { Text = "Exportar relatório (.csv)", AutoSize = true };
    private readonly Button _btnConfig = new() { Text = "⚙ Configurações", AutoSize = true };

    // Resultados
    private readonly DataGridView _gridResultados = new();
    private readonly Label _painelAviso = new();
    private readonly ProgressBar _progresso = new() { Dock = DockStyle.Fill, Height = 18 };
    private readonly ToolStripStatusLabel _lblStatus = new() { Spring = true, TextAlign = ContentAlignment.MiddleLeft };
    private readonly ToolStripStatusLabel _lblAmbiente = new();

    public MainForm()
    {
        _cfg = _configService.Carregar();

        Text = "Baixador de XML NF-e";

        Icon = IconeApp.Obter() ?? Icon;
        Font = new Font("Segoe UI", 9F);
        StartPosition = FormStartPosition.CenterScreen;
        Size = new Size(1280, 820);
        MinimumSize = new Size(900, 600);
        KeyPreview = true;

        MontarLayout();
        ConfigurarGrades();
        LigarEventos();
        AtualizarContador(null);
        AtualizarModo();
        AtualizarRodape();
        DefinirStatus("Cole as chaves (Ctrl+V) na área de entrada ou importe um arquivo .txt/.csv.");
    }

    // ------------------------------------------------------------------ layout

    private void MontarLayout()
    {
        // Aviso do modo sem certificado
        _painelAviso.AutoSize = true;
        _painelAviso.BackColor = Color.FromArgb(255, 244, 206);
        _painelAviso.BorderStyle = BorderStyle.FixedSingle;
        _painelAviso.Padding = new Padding(10, 8, 10, 8);
        _painelAviso.Margin = new Padding(0, 0, 0, 4);
        _painelAviso.Anchor = AnchorStyles.Left | AnchorStyles.Top;
        _painelAviso.Text =
            "⚠ Modo sem certificado: a SEFAZ não fornece o XML da NF-e sem certificado digital. " +
            "Clique em \"Iniciar\": o programa valida as chaves e abre o portal numa janela própria, uma chave por vez, " +
            "já com a chave preenchida. Você resolve o captcha, consulta e clica em \"Próxima chave\". Somente visualização.";

        // Barra de ações
        var grupoModo = new GroupBox { Text = "Modo", AutoSize = true, AutoSizeMode = AutoSizeMode.GrowAndShrink, Padding = new Padding(8, 4, 8, 4) };
        var fluxoModo = new FlowLayoutPanel { AutoSize = true, Dock = DockStyle.Fill, WrapContents = false };
        fluxoModo.Controls.AddRange(new Control[] { _rbComCertificado, _rbSemCertificado });
        grupoModo.Controls.Add(fluxoModo);

        var barra = new FlowLayoutPanel { Dock = DockStyle.Fill, AutoSize = true, WrapContents = true, Margin = new Padding(0, 0, 0, 4) };
        foreach (var b in new[] { _btnIniciar, _btnCancelar, _btnRetomar, _btnAbrirPasta, _btnPdf, _btnPortal, _btnExportar, _btnConfig })
        {
            b.Margin = new Padding(4, 14, 4, 4);
            b.Padding = new Padding(6, 2, 6, 2);
        }
        barra.Controls.Add(grupoModo);
        barra.Controls.AddRange(new Control[] { _btnIniciar, _btnCancelar, _btnRetomar, _btnAbrirPasta, _btnPdf, _btnPortal, _btnExportar, _btnConfig });

        // Entrada
        var barraEntrada = new FlowLayoutPanel { Dock = DockStyle.Top, AutoSize = true, WrapContents = false };
        barraEntrada.Controls.AddRange(new Control[] { _btnColar, _btnLimpar, _btnImportar, _lblContador });
        var grupoEntrada = new GroupBox { Text = "Chaves de acesso (Ctrl+V de uma coluna do Excel; 2ª coluna opcional: CNPJ do destinatário)", Dock = DockStyle.Fill, Padding = new Padding(6) };
        _gridEntrada.Dock = DockStyle.Fill;
        grupoEntrada.Controls.Add(_gridEntrada);
        grupoEntrada.Controls.Add(barraEntrada);

        // Resultados
        var grupoResultados = new GroupBox { Text = "Resultados", Dock = DockStyle.Fill, Padding = new Padding(6) };
        _gridResultados.Dock = DockStyle.Fill;
        grupoResultados.Controls.Add(_gridResultados);

        var divisao = new SplitContainer
        {
            Dock = DockStyle.Fill,
            Orientation = Orientation.Horizontal,
            SplitterWidth = 6,
        };
        divisao.Panel1.Controls.Add(grupoEntrada);
        divisao.Panel2.Controls.Add(grupoResultados);
        Load += (_, _) =>
        {
            try { divisao.SplitterDistance = Math.Max(150, divisao.Height / 3); } catch (InvalidOperationException) { }
        };

        var raiz = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 1, RowCount = 4, Padding = new Padding(8) };
        raiz.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        raiz.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        raiz.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
        raiz.RowStyles.Add(new RowStyle(SizeType.Absolute, 24));
        raiz.Controls.Add(_painelAviso, 0, 0);
        raiz.Controls.Add(barra, 0, 1);
        raiz.Controls.Add(divisao, 0, 2);
        raiz.Controls.Add(_progresso, 0, 3);

        raiz.SizeChanged += (_, _) => _painelAviso.MaximumSize = new Size(Math.Max(300, raiz.ClientSize.Width - 20), 0);

        var status = new StatusStrip();
        status.Items.Add(_lblStatus);
        status.Items.Add(_lblAmbiente);

        Controls.Add(raiz);
        Controls.Add(status);
    }

    private void ConfigurarGrades()
    {
        PrepararGrade(_gridEntrada);
        _gridEntrada.Columns.Add(Coluna(nameof(EntradaChave.Chave), "Chave", 330));
        _gridEntrada.Columns.Add(Coluna(nameof(EntradaChave.CnpjDestinatario), "CNPJ do destinatário", 140));
        var situacao = Coluna(nameof(EntradaChave.Situacao), "Situação", 300);
        situacao.AutoSizeMode = DataGridViewAutoSizeColumnMode.Fill;
        _gridEntrada.Columns.Add(situacao);

        PrepararGrade(_gridResultados);
        _gridResultados.Columns.AddRange(
            Coluna(nameof(ItemConsulta.Chave), "Chave", 320),
            Coluna(nameof(ItemConsulta.Uf), "UF", 40),
            Coluna(nameof(ItemConsulta.CnpjEmitente), "CNPJ emitente", 120),
            Coluna(nameof(ItemConsulta.Modelo), "Modelo", 55),
            Coluna(nameof(ItemConsulta.Serie), "Série", 50),
            Coluna(nameof(ItemConsulta.Numero), "Número", 80),
            Coluna(nameof(ItemConsulta.Emissao), "Emissão (AAAA-MM)", 90),
            Coluna(nameof(ItemConsulta.CnpjConsultado), "CNPJ consultado", 120),
            Coluna(nameof(ItemConsulta.CStat), "cStat", 50),
            Coluna(nameof(ItemConsulta.Motivo), "Motivo", 200),
            Coluna(nameof(ItemConsulta.Resultado), "Resultado", 260),
            Coluna(nameof(ItemConsulta.Arquivo), "Arquivo", 300));
        _gridResultados.DataSource = _itens;
    }

    private static void PrepararGrade(DataGridView g)
    {
        g.AutoGenerateColumns = false;
        g.ReadOnly = true;
        g.AllowUserToAddRows = false;
        g.AllowUserToDeleteRows = false;
        g.AllowUserToResizeRows = false;
        g.RowHeadersVisible = false;
        g.SelectionMode = DataGridViewSelectionMode.FullRowSelect;
        g.MultiSelect = true;
        g.BackgroundColor = SystemColors.Window;
        g.BorderStyle = BorderStyle.FixedSingle;
        g.ClipboardCopyMode = DataGridViewClipboardCopyMode.EnableWithoutHeaderText;
        g.DefaultCellStyle.SelectionBackColor = Color.FromArgb(0, 120, 215);
        g.ColumnHeadersHeightSizeMode = DataGridViewColumnHeadersHeightSizeMode.AutoSize;
        typeof(DataGridView).GetProperty("DoubleBuffered", System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic)
            ?.SetValue(g, true);
    }

    private static DataGridViewTextBoxColumn Coluna(string propriedade, string titulo, int largura) => new()
    {
        DataPropertyName = propriedade,
        HeaderText = titulo,
        Width = largura,
        SortMode = DataGridViewColumnSortMode.NotSortable,
    };

    private void LigarEventos()
    {
        _btnColar.Click += (_, _) => ColarDaAreaDeTransferencia();
        _btnLimpar.Click += (_, _) => Limpar();
        _btnImportar.Click += (_, _) => Importar();
        _btnIniciar.Click += async (_, _) => await IniciarAsync();
        _btnRetomar.Click += async (_, _) => await ExecutarLoteAsync();
        _btnCancelar.Click += (_, _) => Cancelar();
        _btnAbrirPasta.Click += (_, _) => AbrirPasta();
        _btnPortal.Click += (_, _) => ConsultarNoPortal();
        _btnPdf.Click += (_, _) => VisualizarPdf();
        _btnExportar.Click += (_, _) => Exportar();
        _btnConfig.Click += (_, _) => AbrirConfiguracoes();
        _rbComCertificado.CheckedChanged += (_, _) => AtualizarModo();
        _rbSemCertificado.CheckedChanged += (_, _) => AtualizarModo();

        _gridEntrada.CellFormatting += (_, e) =>
        {
            if (e.RowIndex >= 0 && e.RowIndex < _entradas.Count && !_entradas[e.RowIndex].Valida && e.CellStyle is not null)
            {
                e.CellStyle.BackColor = CorVermelha;
            }
        };
        _gridResultados.CellFormatting += FormatarLinhaResultado;
        _gridResultados.CellDoubleClick += (_, e) =>
        {
            if (e.RowIndex < 0) return;
            if (_rbSemCertificado.Checked && _gridResultados.Rows[e.RowIndex].DataBoundItem is ItemConsulta item &&
                item.Entrada.Valida && !new VisualizacaoPdfService(_cfg.PastaDestino).TemXml(item))
                ConsultarNoPortal();
            else
                VisualizarPdf();
        };
        _gridResultados.CellMouseDown += (_, e) =>
        {
            if (e.Button == MouseButtons.Right && e.RowIndex >= 0)
            {
                _gridResultados.ClearSelection();
                _gridResultados.CurrentCell = _gridResultados.Rows[e.RowIndex].Cells[Math.Max(0, e.ColumnIndex)];
                _gridResultados.Rows[e.RowIndex].Selected = true;
            }
        };
        var menu = new ContextMenuStrip();
        menu.Items.Add("Visualizar PDF", null, (_, _) => VisualizarPdf());
        menu.Items.Add("Consultar no portal", null, (_, _) => ConsultarNoPortal());
        menu.Items.Add("Copiar chave", null, (_, _) =>
        {
            if (_gridResultados.CurrentRow?.DataBoundItem is ItemConsulta i)
            {
                try { Clipboard.SetText(i.Chave); DefinirStatus($"Chave {i.Chave} copiada."); }
                catch (Exception ex) { LogService.Registrar("Falha ao copiar a chave", ex); }
            }
        });
        _gridResultados.ContextMenuStrip = menu;
        FormClosing += AoFechar;
    }

    protected override bool ProcessCmdKey(ref Message msg, Keys keyData)
    {
        var colar = keyData == (Keys.Control | Keys.V) || keyData == (Keys.Shift | Keys.Insert);
        if (colar && ActiveControl is not TextBoxBase && !_executando)
        {
            ColarDaAreaDeTransferencia();
            return true;
        }
        return base.ProcessCmdKey(ref msg, keyData);
    }

    // ------------------------------------------------------------------ entrada

    private void ColarDaAreaDeTransferencia()
    {
        if (_executando) return;
        string texto;
        try
        {
            texto = Clipboard.ContainsText() ? Clipboard.GetText() : "";
        }
        catch (Exception ex)
        {
            LogService.Registrar("Falha ao ler a área de transferência", ex);
            texto = "";
        }

        if (string.IsNullOrWhiteSpace(texto))
        {
            DefinirStatus("A área de transferência não contém texto.");
            return;
        }
        AdicionarTexto(texto, "colado");
    }

    private void Importar()
    {
        if (_executando) return;
        using var dlg = new OpenFileDialog
        {
            Title = "Importar chaves",
            Filter = "Texto ou CSV (*.txt;*.csv)|*.txt;*.csv|Todos os arquivos (*.*)|*.*",
        };
        if (dlg.ShowDialog(this) != DialogResult.OK) return;
        try
        {
            AdicionarTexto(File.ReadAllText(dlg.FileName, Encoding.UTF8), Path.GetFileName(dlg.FileName));
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            Erro("Não foi possível ler o arquivo:\n" + ex.Message);
        }
    }

    private void AdicionarTexto(string texto, string origem)
    {
        var r = EntradaChavesParser.Interpretar(texto, _entradas);
        var novas = r.Total - _entradas.Count;
        _entradas = r.Itens;
        RecarregarGrades();
        AtualizarContador(r);
        DefinirStatus($"{novas} chave(s) nova(s) adicionada(s) ({origem}); {r.DuplicadasRemovidas} duplicada(s) removida(s).");
    }

    private void Limpar()
    {
        if (_executando) return;
        _entradas = new List<EntradaChave>();
        RecarregarGrades();
        AtualizarContador(null);
        _progresso.Value = 0;
        DefinirStatus("Lista limpa.");
    }

    private void RecarregarGrades()
    {
        _gridEntrada.DataSource = null;
        _gridEntrada.DataSource = _entradas;

        _itens.RaiseListChangedEvents = false;
        _itens.Clear();
        foreach (var e in _entradas) _itens.Add(new ItemConsulta(e));
        _itens.RaiseListChangedEvents = true;
        _itens.ResetBindings();
        AtualizarBotoes();
    }

    private int _duplicadasAcumuladas;
    private Font? _fonteNegrito;

    private void AtualizarContador(ResultadoEntrada? ultimo)
    {
        if (ultimo is null) _duplicadasAcumuladas = 0;
        else _duplicadasAcumuladas += ultimo.DuplicadasRemovidas;

        var validas = _entradas.Count(e => e.Valida);
        _lblContador.Text = $"Total: {_entradas.Count}   Válidas: {validas}   Inválidas: {_entradas.Count - validas}   Duplicadas removidas: {_duplicadasAcumuladas}";
    }

    // ------------------------------------------------------------------ execução

    private async Task IniciarAsync()
    {
        if (_executando) return;
        if (_itens.Count == 0)
        {
            Aviso("Cole ou importe as chaves de acesso antes de iniciar.");
            return;
        }

        foreach (var item in _itens) item.Reiniciar();

        if (_rbSemCertificado.Checked)
        {
            var pdf = new VisualizacaoPdfService(_cfg.PastaDestino);
            foreach (var item in _itens.Where(i => i.Entrada.Valida))
            {
                item.Status = StatusConsulta.Validada;
                if (pdf.TemXml(item))
                {
                    item.Status = StatusConsulta.JaBaixado;
                    item.Resultado = "XML já está na pasta: dê dois cliques para ver o PDF";
                }
                else
                {
                    item.Resultado = item.Entrada.Validacao.Aviso is { } aviso
                        ? "Chave válida; " + aviso
                        : "Chave válida: aguardando consulta no portal";
                }
            }
            _itens.ResetBindings();
            var validas = _itens.Count(i => i.Entrada.Valida);
            _progresso.Value = 0;
            DefinirStatus($"Validação concluída: {validas} válida(s), {_itens.Count - validas} inválida(s).");
            AtualizarBotoes();
            IniciarConsultaGuiada();
            return;
        }

        _itens.ResetBindings();
        await ExecutarLoteAsync();
    }

    private async Task ExecutarLoteAsync()
    {
        if (_executando) return;
        var total = _itens.Count(i => i.Status == StatusConsulta.Pendente);
        if (total == 0)
        {
            Aviso("Não há chaves pendentes para consultar.");
            return;
        }

        if (string.IsNullOrWhiteSpace(_cfg.PastaDestino))
        {
            Aviso("Defina a pasta de destino dos XML nas Configurações.");
            return;
        }

        X509Certificate2? certificado = ObterCertificado();
        if (certificado is null) return;

        SefazDistribuicaoService? sefaz = null;
        try
        {
            var info = CertificadoService.ObterInfo(certificado);
            if (info.Vencido || info.AindaNaoValido)
            {
                Erro($"O certificado \"{info.Titular}\" não está dentro da validade ({info.ValidoDe:dd/MM/yyyy} a {info.ValidoAte:dd/MM/yyyy}).");
                return;
            }

            var interessado = CnpjUtil.Normalizar(_cfg.CnpjInteressado);
            if (interessado.Length != 14) interessado = info.Cnpj ?? "";
            var precisaInteressado = _itens.Any(i => i.Status == StatusConsulta.Pendente && i.Entrada.CnpjDestinatario is null);
            if (precisaInteressado && interessado.Length != 14 && _cfg.CnpjsFiliais.Count == 0)
            {
                Aviso("Não foi possível determinar o CNPJ do interessado. Informe-o nas Configurações.");
                return;
            }

            Directory.CreateDirectory(_cfg.PastaDestino);
            sefaz = new SefazDistribuicaoService(SefazHttpClientFactory.Criar(certificado), _cfg.Ambiente, _cfg.CodigoUfAutor);
            var processador = new ProcessadorLote(
                sefaz,
                new ArmazenamentoXmlService(_cfg.PastaDestino, _cfg.Subpastas),
                new OpcoesLote
                {
                    CnpjInteressado = interessado,
                    CnpjsFiliais = _cfg.CnpjsFiliais.Select(CnpjUtil.Normalizar).ToList(),
                    TentarCadaCnpj = _cfg.TentarCadaCnpj,
                    Intervalo = TimeSpan.FromSeconds(Math.Max(1, _cfg.IntervaloSegundos)),
                });

            LogService.Registrar($"Certificado: {info.Titular} (CNPJ {info.Cnpj}, thumbprint {info.Thumbprint}); " +
                                 $"ambiente {_cfg.Ambiente}; cUFAutor {_cfg.CodigoUfAutor}; interessado {interessado}.");

            _cts = new CancellationTokenSource();
            DefinirExecutando(true);
            _progresso.Maximum = total;
            _progresso.Value = 0;

            var progresso = new Progress<ProgressoLote>(p =>
            {
                _progresso.Maximum = Math.Max(1, p.Total);
                _progresso.Value = Math.Min(p.Processados, _progresso.Maximum);
                DefinirStatus(p.Mensagem);
                if (p.Indice >= 0 && p.Indice < _itens.Count)
                {
                    _itens.ResetItem(p.Indice);
                    if (p.Indice < _gridResultados.RowCount && _gridResultados.Rows[p.Indice].Displayed is false)
                    {
                        try { _gridResultados.FirstDisplayedScrollingRowIndex = p.Indice; } catch (InvalidOperationException) { }
                    }
                }
            });

            var resultado = await processador.ProcessarAsync(_itens, progresso, _cts.Token);
            _itens.ResetBindings();
            DefinirStatus(resultado.Mensagem);

            if (resultado.Fim == FimLote.ConsumoIndevido)
            {
                MessageBox.Show(this,
                    "A SEFAZ retornou cStat 656 (consumo indevido) e o lote foi interrompido.\n\n" +
                    "Aguarde cerca de 1 hora antes de continuar. As chaves que faltam ficaram como \"Pendente\"; " +
                    "depois use o botão \"Retomar pendentes\".",
                    Text, MessageBoxButtons.OK, MessageBoxIcon.Warning);
            }
        }
        catch (Exception ex)
        {
            LogService.Registrar("Falha ao executar o lote", ex);
            Erro("Falha ao executar o lote:\n" + ProcessadorLote.DescreverErro(ex));
        }
        finally
        {
            sefaz?.Dispose();
            certificado.Dispose();
            _cts?.Dispose();
            _cts = null;
            DefinirExecutando(false);
        }
    }

    private X509Certificate2? ObterCertificado()
    {
        try
        {
            if (_cfg.OrigemCertificado == OrigemCertificado.RepositorioWindows)
                return CertificadoService.ObterPorThumbprint(_cfg.Thumbprint);

            if (string.IsNullOrWhiteSpace(_cfg.CaminhoPfx))
            {
                Aviso("Selecione o certificado (.pfx/.p12 ou instalado no Windows) nas Configurações.");
                return null;
            }

            var senha = _senhaSessao ?? ConfigService.RecuperarSenha(_cfg.SenhaPfxProtegida);
            if (senha is null)
            {
                using var dlg = new SenhaDialog(_cfg.CaminhoPfx);
                if (dlg.ShowDialog(this) != DialogResult.OK) return null;
                senha = dlg.Senha;
            }

            var cert = CertificadoService.CarregarPfx(_cfg.CaminhoPfx, senha);
            _senhaSessao = senha;
            return cert;
        }
        catch (CryptographicException ex)
        {
            _senhaSessao = null;
            LogService.Registrar("Falha ao abrir o certificado", ex);
            Erro("Não foi possível abrir o certificado. Verifique a senha e o arquivo.\n\n" + ex.Message);
            return null;
        }
        catch (Exception ex) when (ex is IOException or InvalidOperationException or UnauthorizedAccessException)
        {
            LogService.Registrar("Falha ao obter o certificado", ex);
            Erro(ex.Message);
            return null;
        }
    }

    private void Cancelar()
    {
        if (_cts is null) return;
        _cts.Cancel();
        _btnCancelar.Enabled = false;
        DefinirStatus("Cancelando...");
    }

    private void DefinirExecutando(bool executando)
    {
        _executando = executando;
        UseWaitCursor = false;
        AtualizarBotoes();
    }

    private void AtualizarBotoes()
    {
        var livre = !_executando;
        _btnIniciar.Enabled = livre;
        _btnCancelar.Enabled = _executando;
        _btnRetomar.Enabled = livre && _rbComCertificado.Checked && _itens.Any(i => i.Status == StatusConsulta.Pendente) &&
                              _itens.Any(i => i.Status is not StatusConsulta.Pendente and not StatusConsulta.Invalida);
        _btnColar.Enabled = _btnLimpar.Enabled = _btnImportar.Enabled = livre;
        _btnConfig.Enabled = livre;
        _rbComCertificado.Enabled = _rbSemCertificado.Enabled = livre;
        _btnPortal.Enabled = _rbSemCertificado.Checked;
    }

    private void AtualizarModo()
    {
        _painelAviso.Visible = _rbSemCertificado.Checked;
        AtualizarBotoes();
        AtualizarRodape();
    }

    // ------------------------------------------------------------------ ações

    private void ConsultarNoPortal()
    {
        var item = _gridResultados.CurrentRow?.DataBoundItem as ItemConsulta;
        if (item is null)
        {
            Aviso("Selecione uma linha na grade de resultados.");
            return;
        }
        if (!item.Entrada.Valida)
        {
            Aviso("A chave selecionada é inválida.");
            return;
        }
        if (PortalNavegadorForm.RuntimeDisponivel())
            AbrirNavegadorInterno(new List<ItemConsulta> { item });
        else
            AbrirPortal(item);
    }

    /// <summary>Abre o portal no navegador do próprio programa (somente visualização).</summary>
    private void AbrirNavegadorInterno(List<ItemConsulta> fila)
    {
        if (!Uri.TryCreate(_cfg.UrlConsultaPortal, UriKind.Absolute, out var url) ||
            (url.Scheme != Uri.UriSchemeHttps && url.Scheme != Uri.UriSchemeHttp))
        {
            Erro("A URL da consulta pública nas Configurações é inválida.");
            return;
        }

        var consultadas = 0;
        using var janela = new PortalNavegadorForm(_cfg.UrlConsultaPortal.Trim(), fila, item =>
        {
            consultadas++;
            item.Resultado = "Consultada no portal";
            var i = _itens.IndexOf(item);
            if (i >= 0) _itens.ResetItem(i);
        });
        janela.ShowDialog(this);
        DefinirStatus(fila.Count > 1
            ? $"Consulta no portal encerrada: {consultadas} de {fila.Count} chave(s)."
            : "Consulta no portal encerrada.");
    }

    /// <summary>Copia a chave e abre a consulta pública no navegador padrão. O captcha é resolvido pelo usuário.</summary>
    private bool AbrirPortal(ItemConsulta item)
    {
        if (!Uri.TryCreate(_cfg.UrlConsultaPortal, UriKind.Absolute, out var url) ||
            (url.Scheme != Uri.UriSchemeHttps && url.Scheme != Uri.UriSchemeHttp))
        {
            Erro("A URL da consulta pública nas Configurações é inválida.");
            return false;
        }

        try
        {
            Clipboard.SetText(item.Chave);
        }
        catch (Exception ex)
        {
            LogService.Registrar("Falha ao copiar a chave", ex);
        }

        try
        {
            Process.Start(new ProcessStartInfo(_cfg.UrlConsultaPortal.Trim()) { UseShellExecute = true });
            LogService.Registrar($"{item.Chave}: portal aberto ({_cfg.UrlConsultaPortal}).");
            DefinirStatus($"Chave {item.Chave} copiada. Cole no portal (Ctrl+V) e resolva o captcha.");
            return true;
        }
        catch (Exception ex)
        {
            LogService.Registrar("Falha ao abrir o portal", ex);
            Erro("Não foi possível abrir o navegador com o portal:\n" + ex.Message +
                 "\n\nEndereço: " + _cfg.UrlConsultaPortal + "\nA chave foi copiada; abra o endereço manualmente no navegador.");
            return false;
        }
    }

    // ------------------------------------------------------------------ consulta guiada no portal

    private ConsultaPortalForm? _janelaPortal;
    private List<ItemConsulta> _filaPortal = new();
    private int _posicaoPortal;

    private void IniciarConsultaGuiada()
    {
        _janelaPortal?.Close();
        _filaPortal = _itens.Where(i => i.Status == StatusConsulta.Validada && i.Entrada.Validacao.Chave is { EhNFe: true }).ToList();
        if (_filaPortal.Count == 0)
        {
            Aviso("Nenhuma chave de NF-e para consultar no portal (as válidas já têm XML na pasta ou não são modelo 55).");
            return;
        }

        if (PortalNavegadorForm.RuntimeDisponivel())
        {
            AbrirNavegadorInterno(_filaPortal);
            return;
        }

        var r = MessageBox.Show(this,
            $"Vou abrir o portal da NF-e para {_filaPortal.Count} chave(s), uma de cada vez.\n\n" +
            "Para cada chave: a chave é copiada, o portal abre no navegador, você cola (Ctrl+V), resolve o captcha e consulta. " +
            "Depois clique em \"Próxima chave\" na janelinha do programa.\n\nO portal não fornece o XML sem certificado; ele só mostra os dados da nota.",
            Text, MessageBoxButtons.OKCancel, MessageBoxIcon.Information);
        if (r != DialogResult.OK) return;

        _posicaoPortal = 0;
        _janelaPortal = new ConsultaPortalForm();
        _janelaPortal.ProximaSolicitada += (_, _) => AvancarPortal();
        _janelaPortal.ReabrirSolicitado += (_, _) =>
        {
            if (_posicaoPortal < _filaPortal.Count) AbrirPortal(_filaPortal[_posicaoPortal]);
        };
        _janelaPortal.FormClosed += (_, _) =>
        {
            DefinirStatus($"Consulta no portal encerrada: {Math.Min(_posicaoPortal, _filaPortal.Count)} de {_filaPortal.Count} chave(s).");
            _janelaPortal = null;
        };
        _janelaPortal.Show(this);
        AbrirPortalAtual();
    }

    private void AbrirPortalAtual()
    {
        if (_janelaPortal is null || _posicaoPortal >= _filaPortal.Count) return;
        var item = _filaPortal[_posicaoPortal];
        _janelaPortal.Mostrar(_posicaoPortal + 1, _filaPortal.Count, item.Chave);
        SelecionarLinha(item);
        item.Resultado = "Aberta no portal: aguardando você consultar";
        _itens.ResetItem(_itens.IndexOf(item));
        _progresso.Maximum = _filaPortal.Count;
        _progresso.Value = _posicaoPortal;
        AbrirPortal(item);
    }

    private void AvancarPortal()
    {
        if (_posicaoPortal < _filaPortal.Count)
        {
            var atual = _filaPortal[_posicaoPortal];
            atual.Resultado = "Consultada no portal";
            _itens.ResetItem(_itens.IndexOf(atual));
        }
        _posicaoPortal++;
        if (_posicaoPortal >= _filaPortal.Count)
        {
            _progresso.Value = _progresso.Maximum;
            _janelaPortal?.Close();
            return;
        }
        AbrirPortalAtual();
    }

    private void SelecionarLinha(ItemConsulta item)
    {
        var i = _itens.IndexOf(item);
        if (i < 0 || i >= _gridResultados.RowCount) return;
        _gridResultados.ClearSelection();
        _gridResultados.CurrentCell = _gridResultados.Rows[i].Cells[0];
        _gridResultados.Rows[i].Selected = true;
    }

    /// <summary>
    /// Dois cliques (ou "Visualizar PDF"): DANFE se houver XML completo, espelho do resumo, ou ficha da chave.
    /// Funciona em qualquer modo, inclusive para notas baixadas em execuções anteriores.
    /// </summary>
    private void VisualizarPdf()
    {
        if (_gridResultados.CurrentRow?.DataBoundItem is not ItemConsulta item)
        {
            Aviso("Selecione uma linha na grade de resultados.");
            return;
        }
        if (!item.Entrada.Valida)
        {
            Aviso("A chave selecionada é inválida; não há PDF para mostrar.");
            return;
        }

        try
        {
            Cursor = Cursors.WaitCursor;
            var pdf = new VisualizacaoPdfService(_cfg.PastaDestino).Gerar(item);
            Process.Start(new ProcessStartInfo(pdf) { UseShellExecute = true });
            DefinirStatus("PDF aberto: " + pdf);
        }
        catch (Exception ex)
        {
            LogService.Registrar($"{item.Chave}: falha ao gerar o PDF", ex);
            Erro("Não foi possível gerar ou abrir o PDF:\n" + ex.Message);
        }
        finally
        {
            Cursor = Cursors.Default;
        }
    }

    private void AbrirPasta()
    {
        try
        {
            Directory.CreateDirectory(_cfg.PastaDestino);
            Process.Start(new ProcessStartInfo("explorer.exe") { ArgumentList = { _cfg.PastaDestino }, UseShellExecute = false });
        }
        catch (Exception ex)
        {
            Erro("Não foi possível abrir a pasta:\n" + ex.Message);
        }
    }

    private void Exportar()
    {
        if (_itens.Count == 0)
        {
            Aviso("Não há resultados para exportar.");
            return;
        }
        using var dlg = new SaveFileDialog
        {
            Title = "Exportar relatório",
            Filter = "CSV (separado por ponto e vírgula) (*.csv)|*.csv",
            FileName = $"relatorio-nfe-{DateTime.Now:yyyyMMdd-HHmm}.csv",
        };
        if (dlg.ShowDialog(this) != DialogResult.OK) return;
        try
        {
            RelatorioCsvService.Exportar(dlg.FileName, _itens);
            DefinirStatus("Relatório exportado: " + dlg.FileName);
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            Erro("Não foi possível gravar o relatório:\n" + ex.Message);
        }
    }

    private void AbrirConfiguracoes()
    {
        using var dlg = new ConfiguracoesForm(_cfg, _senhaSessao);
        if (dlg.ShowDialog(this) != DialogResult.OK) return;
        _cfg = dlg.Configuracoes;
        _senhaSessao = dlg.SenhaSessao;
        try
        {
            _configService.Salvar(_cfg);
            DefinirStatus("Configurações salvas.");
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            Erro("Não foi possível salvar as configurações:\n" + ex.Message);
        }
        AtualizarRodape();
    }

    private void AoFechar(object? sender, FormClosingEventArgs e)
    {
        if (!_executando) return;
        var r = MessageBox.Show(this, "Há um lote em andamento. Deseja cancelar e sair?", Text,
            MessageBoxButtons.YesNo, MessageBoxIcon.Question);
        if (r == DialogResult.Yes) _cts?.Cancel();
        else e.Cancel = true;
    }

    // ------------------------------------------------------------------ aparência

    private void FormatarLinhaResultado(object? sender, DataGridViewCellFormattingEventArgs e)
    {
        if (e.RowIndex < 0 || e.RowIndex >= _itens.Count || e.CellStyle is null) return;
        var item = _itens[e.RowIndex];
        var cor = item.Status switch
        {
            StatusConsulta.XmlCompleto or StatusConsulta.JaBaixado => CorVerde,
            StatusConsulta.SoResumo or StatusConsulta.SoEventos => CorAmarela,
            StatusConsulta.Erro or StatusConsulta.Invalida or StatusConsulta.NaoLocalizado => CorVermelha,
            _ when item.Entrada.Validacao.Aviso is not null => CorAmarela,
            _ => Color.Empty,
        };
        if (!cor.IsEmpty) e.CellStyle.BackColor = cor;
        if (item.Status == StatusConsulta.Consultando) e.CellStyle.Font = _fonteNegrito ??= new Font(Font, FontStyle.Bold);
    }

    private void AtualizarRodape()
    {
        var ambiente = _cfg.Ambiente == AmbienteSefaz.Producao ? "Produção" : "Homologação";
        var uf = UnidadeFederativa.Todas.FirstOrDefault(u => u.Codigo == _cfg.CodigoUfAutor)?.Sigla ?? _cfg.CodigoUfAutor.ToString();
        var cert = _cfg.OrigemCertificado == OrigemCertificado.RepositorioWindows
            ? (string.IsNullOrEmpty(_cfg.Thumbprint) ? "nenhum" : "Windows")
            : (string.IsNullOrEmpty(_cfg.CaminhoPfx) ? "nenhum" : Path.GetFileName(_cfg.CaminhoPfx));
        _lblAmbiente.Text = _rbSemCertificado.Checked
            ? "Modo sem certificado"
            : $"Ambiente: {ambiente} | UF autor: {uf} | Certificado: {cert} | Intervalo: {_cfg.IntervaloSegundos}s";
    }

    private void DefinirStatus(string texto) => _lblStatus.Text = texto;

    private void Aviso(string texto) => MessageBox.Show(this, texto, Text, MessageBoxButtons.OK, MessageBoxIcon.Information);

    private void Erro(string texto) => MessageBox.Show(this, texto, Text, MessageBoxButtons.OK, MessageBoxIcon.Error);
}
