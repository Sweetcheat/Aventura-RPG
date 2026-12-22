using System;
using Godot;
using Motor;

/* Junto a uma cama: dormir, fazer do lugar o refúgio e salvar. Três coisas
   separadas, cada uma com o seu efeito escrito. Só apresenta e pede. */
public partial class PainelAbrigo : PainelJanela
{
    public event Action Dormir, Refugio, Salvar, Sair;

    private Button _dormir, _refugio;
    private Label _efeitoDormir, _efeitoRefugio;

    public override void _Ready()
    {
        var conteudo = CriaJanela("", () => $"Setas e Enter, ou mouse     {Controles.Texto("interagir")} ou Esc sair", 620);
        conteudo.AddThemeConstantOverride("separation", 0);
        (Button, Label) Item(string texto, string efeito, Action acao)
        {
            var item = Estilo.ItemMenu(texto, acao);
            conteudo.AddChild(item);
            var rotulo = Estilo.Rotulo(efeito, Estilo.TextoSuave);
            rotulo.HorizontalAlignment = HorizontalAlignment.Center;
            rotulo.AutowrapMode = TextServer.AutowrapMode.Word;
            rotulo.CustomMinimumSize = new Vector2(580, 0);
            conteudo.AddChild(rotulo);
            conteudo.AddChild(new Control { CustomMinimumSize = new Vector2(0, 12) });
            return (item, rotulo);
        }
        (_dormir, _efeitoDormir) = Item("Dormir", "", () => Dormir?.Invoke());
        (_refugio, _efeitoRefugio) = Item("", "", () => Refugio?.Invoke());
        Item("Salvar jogo", "Guarda a aventura. Não cura nem muda mais nada.", () => Salvar?.Invoke());
        conteudo.AddChild(Estilo.ItemMenu("Sair", () => Sair?.Invoke()));
    }

    public void Reinicia() => _dormir.GrabFocus();

    public override void Atualizar(Partida partida)
    {
        var jogador = partida.Jogador;
        Cabeca.Text = jogador.LocalAtual.Nome;
        _efeitoDormir.Text = $"Vida cheia e, a cada inimigo derrotado, +{Jogador.BonusDoDescanso}% de experiência, até render {jogador.DescansoCheio} a mais."
            + (jogador.Descanso == 0 ? "" : jogador.Descanso >= jogador.DescansoCheio ? "\nVocê já tem esse efeito inteiro." : $"\nAinda restam {jogador.Descanso}: dormir completa, não soma.")
            + (partida.Voltariam ? "\nOs inimigos derrotados além da mata voltam." : "");

        bool aqui = ReferenceEquals(partida.Refugio, jogador.LocalAtual);
        bool tinhaFoco = _refugio.HasFocus();
        _refugio.Text = aqui ? "Este é o seu refúgio" : "Fazer daqui o meu refúgio";
        Estilo.Habilita(_refugio, !aqui);
        _efeitoRefugio.Text = "Se cair em combate, você acorda aqui." + (aqui ? "" : $" Hoje, seria em: {partida.Refugio.Nome}.");
        if (aqui && tinhaFoco)
            _dormir.GrabFocus();
    }
}
