namespace Motor
{
    /*  O que resulta do personagem com um certo equipamento: os números de verdade, já
        com os atributos, e não os da peça. Servem para mostrar e comparar. */
    public record Estatisticas(int DanoMinimo, int DanoMaximo, double GolpesPorSegundo, int Critico, int Alvos, double Alcance, int Protecao,
        int Vida, int Cura, Escudo Escudo = null, ArmaADistancia ADistancia = null, double Puxada = 0, int Mana = 0,
        int Feitico = 0, int Retorno = 0, int Resguardo = 0)
    {
        // Dano médio por segundo, contando o crítico (dano x2)
        public double DanoPorSegundo => (DanoMinimo + DanoMaximo) / 2.0 * (1 + Critico / 100.0) * GolpesPorSegundo;
        // Com tantos inimigos ao alcance quantos a arma atinge
        public double DanoPorSegundoEmGrupo => DanoPorSegundo * Alvos;
    }
}
