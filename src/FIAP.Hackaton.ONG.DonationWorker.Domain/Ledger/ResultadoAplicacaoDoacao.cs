namespace FIAP.Hackaton.ONG.DonationWorker.Domain.Ledger;

public enum TipoResultadoAplicacao
{
    Aplicada = 1,
    JaAplicada = 2,
    CampanhaInativa = 3,
    CampanhaInexistente = 4
}

public sealed record SituacaoCampanha(
    Guid Id,
    string Titulo,
    string Status,
    decimal MetaFinanceira,
    decimal ValorArrecadado,
    int TotalDoacoes);

public sealed record ResultadoAplicacaoDoacao(TipoResultadoAplicacao Tipo, SituacaoCampanha? Campanha)
{
    public bool ValorContabilizado => Tipo is TipoResultadoAplicacao.Aplicada or TipoResultadoAplicacao.JaAplicada;

    public static ResultadoAplicacaoDoacao Aplicada(SituacaoCampanha campanha) => new(TipoResultadoAplicacao.Aplicada, campanha);

    public static ResultadoAplicacaoDoacao JaAplicada(SituacaoCampanha campanha) => new(TipoResultadoAplicacao.JaAplicada, campanha);

    public static ResultadoAplicacaoDoacao Inativa(SituacaoCampanha campanha) => new(TipoResultadoAplicacao.CampanhaInativa, campanha);

    public static ResultadoAplicacaoDoacao Inexistente() => new(TipoResultadoAplicacao.CampanhaInexistente, null);

    public string MotivoRejeicao() => Tipo switch
    {
        TipoResultadoAplicacao.CampanhaInexistente => "A campanha não existe mais.",
        TipoResultadoAplicacao.CampanhaInativa when Campanha?.Status == "Cancelada" =>
            "A campanha foi cancelada antes do processamento da doação.",
        TipoResultadoAplicacao.CampanhaInativa =>
            "A campanha foi encerrada antes do processamento da doação.",
        _ => string.Empty
    };
}
