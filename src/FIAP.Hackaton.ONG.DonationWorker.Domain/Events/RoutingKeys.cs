namespace FIAP.Hackaton.ONG.DonationWorker.Domain.Events;

public static class RoutingKeys
{
    public const string CampanhaCriada = "campanha.criada";
    public const string CampanhaAtualizada = "campanha.atualizada";
    public const string DoadorCadastrado = "doador.cadastrado";
    public const string DoacaoRecebida = "doacao.recebida";
    public const string DoacaoProcessada = "doacao.processada";
    public const string DoacaoRejeitada = "doacao.rejeitada";
}
