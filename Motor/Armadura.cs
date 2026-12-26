namespace Motor
{
    /*  Proteção física. Cada golpe fere Protecao a menos, mas um terço dele
        sempre passa: vale muito contra várias mordidas leves e pouco contra uma
        pancada pesada. As mais pesadas atrasam o golpe de quem as veste.
        De corpo, se nada se diz; um elmo, um escudo ou um anel é uma Armadura com outro
        Slot, e tudo o que está em uso se soma. */
    public class Armadura : Equipamento
    {
        public int Protecao { get; set; }
        // Somados ao ritmo e à chance de crítico (em %; negativo = atrapalha)
        public int Ritmo { get; set; }
        public int Critico { get; set; }
        // O que as joias dão: pontos de atributo, vida e o quanto as poções curam a mais (%)
        public int Forca { get; set; }
        public int Agilidade { get; set; }
        public int Vigor { get; set; }
        public int Inteligencia { get; set; }
        public int Vida { get; set; }
        // O que as vestimentas arcanas dão (Fase 22-B.1-B): mana máxima; dano dos feitiços, somado ao do
        // cajado (%); quanto a mais os dardos devolvem de mana ao acertar (%); e proteção que só vale
        // contra som e luz (Natureza.Magico), mesmo os que atravessam a armadura
        public int Mana { get; set; }
        public int Feitico { get; set; }
        public int Retorno { get; set; }
        public int Resguardo { get; set; }
        public int Cura { get; set; }

        public Armadura(int id, string nome, string nomePlural, int protecao, int ritmo = 0, int critico = 0, int preco = 0)
            : base(id, nome, nomePlural, Slot.Torso, preco)
        {
            Protecao = protecao;
            Ritmo = ritmo;
            Critico = critico;
        }
    }
}
