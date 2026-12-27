using System;
using System.Linq;
using Godot;
using Motor;

/* Junto a uma cama: dormir, fazer do lugar o refúgio e salvar. Três coisas
   separadas, cada uma com o seu efeito escrito (e, sem sono, por que não dá para
   dormir). Só apresenta e pede. */
public partial class PainelAbrigo : PainelJanela
{
    public event Action Dormir, Refugio, Salvar, Sair;

    private Button _dormir, _refugio, _salvar;
    private Label _efeitoDormir, _efeitoRefugio;

    public override void _Ready()
    {
        var conteudo = CriaJanela("", () => $"Setas e Enter, ou mouse     {Controles.Texto("interagir")} ou Esc sair", 620, 470);
        conteudo.AddThemeConstantOverride("separation", 0);
        (Button, Label) Item(string texto, string efeito, int linhas, Action acao)
        {
            var item = Estilo.ItemMenu(texto, acao);
            conteudo.AddChild(item);
            var rotulo = Estilo.Rotulo(efeito, Estilo.TextoSuave);
            rotulo.HorizontalAlignment = HorizontalAlignment.Center;
            rotulo.AutowrapMode = TextServer.AutowrapMode.Word;
            rotulo.CustomMinimumSize = new Vector2(580, linhas * 20); // o que vem embaixo não anda com o texto
            conteudo.AddChild(rotulo);
            conteudo.AddChild(new Control { CustomMinimumSize = new Vector2(0, 12) });
            return (item, rotulo);
        }
        (_dormir, _efeitoDormir) = Item("Dormir", "", 3, () => Dormir?.Invoke());
        (_refugio, _efeitoRefugio) = Item("", "", 2, () => Refugio?.Invoke());
        (_salvar, _) = Item("Salvar jogo", "Guarda a aventura. Não cura nem muda mais nada.", 1, () => Salvar?.Invoke());
        conteudo.AddChild(Estilo.ItemMenu("Sair", () => Sair?.Invoke()));
    }

    // Apagado, um item não recebe foco
    public void Reinicia() => new[] { _dormir, _refugio, _salvar }.First(b => !b.Disabled).GrabFocus();

    public override void Atualizar(Partida partida)
    {
        var jogador = partida.Jogador;
        Cabeca.Text = jogador.LocalAtual.Nome;
        string impede = partida.ImpedeDormir;
        Estilo.Habilita(_dormir, impede == null);
        _efeitoDormir.Text = impede ?? $"Vida cheia e, a cada inimigo derrotado, +{Jogador.BonusDoDescanso}% de experiência, até render {jogador.DescansoCheio} a mais. Depois, o sono só volta em {Partida.EntreSonos / 60:0} min de aventura."
            + (partida.Voltariam ? "\nOs inimigos derrotados além da mata voltam." : "");

        bool aqui = ReferenceEquals(partida.Refugio, jogador.LocalAtual);
        bool tinhaFoco = _refugio.HasFocus();
        _refugio.Text = aqui ? "Este é o seu refúgio" : "Fazer daqui o meu refúgio";
        Estilo.Habilita(_refugio, !aqui);
        _efeitoRefugio.Text = "Se cair em combate, você acorda aqui." + (aqui ? "" : $" Hoje, seria em: {partida.Refugio.Nome}.");
        if (aqui && tinhaFoco)
            Reinicia();
    }
}
