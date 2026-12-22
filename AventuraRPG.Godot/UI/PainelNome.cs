using System;
using Godot;
using Motor;

/* Mudar o nome do personagem da partida: serve às aventuras de antes de haver
   nomes e a quem se arrependeu. Aberto pela ficha (C). */
public partial class PainelNome : PainelJanela
{
    public event Action<string> Escolhido;
    public event Action Cancelado;

    private CampoNome _campo;

    public override void _Ready()
    {
        var conteudo = CriaJanela("Mudar o nome", () => "Enter guardar     Esc cancelar", 520);
        _campo = new CampoNome();
        _campo.Confirmado += nome => Escolhido?.Invoke(nome);
        conteudo.AddChild(_campo);
        conteudo.AddChild(Estilo.ItemMenu("Guardar", () => _campo.Confirma()));
        conteudo.AddChild(Estilo.ItemMenu("Cancelar", () => Cancelado?.Invoke()));
    }

    public override void Atualizar(Partida partida)
    {
        _campo.Comeca(partida.Jogador.Nome);
        _campo.Linha.GrabFocus();
        _campo.Linha.SelectAll();
    }
}
