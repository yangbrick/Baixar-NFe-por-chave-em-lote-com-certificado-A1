namespace BaixadorXmlNFe.Core.Modelos;

public enum OrganizacaoSubpastas
{
    /// <summary>Todos os XML direto na pasta de destino.</summary>
    Nenhuma,
    /// <summary>Pasta\CNPJ do destinatário consultado.</summary>
    PorCnpjDestinatario,
    /// <summary>Pasta\CNPJ\AAAA-MM (mês de emissão da chave).</summary>
    PorCnpjEAnoMes,
}

public enum OrigemCertificado
{
    ArquivoPfx,
    RepositorioWindows,
}

public enum AmbienteSefaz
{
    Producao = 1,
    Homologacao = 2,
}

/// <summary>Configurações persistidas em %AppData%\BaixadorXmlNFe\config.json.</summary>
public sealed class Configuracoes
{
    public const string UrlPortalPadrao =
        "https://www.nfe.fazenda.gov.br/portal/consultaRecaptcha.aspx?tipoConsulta=resumo&tipoConteudo=7PhJ+gAVw2g=";

    public string PastaDestino { get; set; } =
        Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.MyDocuments), "XML NF-e");

    public OrganizacaoSubpastas Subpastas { get; set; } = OrganizacaoSubpastas.Nenhuma;

    public OrigemCertificado OrigemCertificado { get; set; } = OrigemCertificado.ArquivoPfx;

    public string CaminhoPfx { get; set; } = "";

    /// <summary>Se verdadeiro, a senha do .pfx é guardada em <see cref="SenhaPfxProtegida"/> (DPAPI, CurrentUser).</summary>
    public bool LembrarSenha { get; set; }

    /// <summary>Senha do .pfx criptografada com DPAPI (Base64). Nunca a senha em texto puro.</summary>
    public string? SenhaPfxProtegida { get; set; }

    /// <summary>Thumbprint do certificado instalado no Windows.</summary>
    public string Thumbprint { get; set; } = "";

    /// <summary>CNPJ usado em &lt;CNPJ&gt; do distDFeInt quando a linha não traz CNPJ.</summary>
    public string CnpjInteressado { get; set; } = "";

    /// <summary>CNPJs de filiais (mesma raiz) usados quando a linha não traz CNPJ.</summary>
    public List<string> CnpjsFiliais { get; set; } = new();

    /// <summary>Se a linha não tiver CNPJ, tentar o interessado e cada filial até encontrar.</summary>
    public bool TentarCadaCnpj { get; set; }

    /// <summary>Código IBGE da UF do autor (cUFAutor). Padrão 42 (SC).</summary>
    public int CodigoUfAutor { get; set; } = 42;

    public AmbienteSefaz Ambiente { get; set; } = AmbienteSefaz.Producao;

    /// <summary>Intervalo entre consultas, em segundos (mínimo 1).</summary>
    public int IntervaloSegundos { get; set; } = 3;

    public string UrlConsultaPortal { get; set; } = UrlPortalPadrao;

    /// <summary>Corrige valores fora do permitido (arquivo editado à mão, versões antigas etc.).</summary>
    public void Normalizar()
    {
        if (IntervaloSegundos < 1) IntervaloSegundos = 1;
        if (!UnidadeFederativa.CodigoValido(CodigoUfAutor)) CodigoUfAutor = 42;
        if (!Enum.IsDefined(Ambiente)) Ambiente = AmbienteSefaz.Producao;
        if (!Enum.IsDefined(Subpastas)) Subpastas = OrganizacaoSubpastas.Nenhuma;
        if (!Enum.IsDefined(OrigemCertificado)) OrigemCertificado = OrigemCertificado.ArquivoPfx;
        if (string.IsNullOrWhiteSpace(UrlConsultaPortal)) UrlConsultaPortal = UrlPortalPadrao;
        if (string.IsNullOrWhiteSpace(PastaDestino))
            PastaDestino = new Configuracoes().PastaDestino;
        CnpjsFiliais ??= new();
        CaminhoPfx ??= "";
        Thumbprint ??= "";
        CnpjInteressado ??= "";
        if (!LembrarSenha) SenhaPfxProtegida = null;
    }
}
