using System.Collections.Generic;
using Godot;

/* As folhas, os materiais e a fonte do jogo: carregados uma vez e guardados até o fim. Use sempre isto, e não
   GD.Load, para o que mora em assets/.
   Não é só para não reler o disco. Um recurso que ninguém segura em C# morre na próxima coleta de lixo, e se o jogo
   o pede de novo enquanto o finalizador, noutra linha de execução, ainda o solta, o Godot erra ("Handle is not
   initialized") ou cai. Guardado aqui, nunca morre no meio do jogo. Tudo junto soma uns 37 MB. */
public static class Recursos
{
    private static readonly Dictionary<string, Resource> _guardados = new();

    public static T Carrega<T>(string caminho) where T : Resource
    {
        if (!_guardados.TryGetValue(caminho, out var recurso))
            _guardados[caminho] = recurso = GD.Load<T>(caminho);
        return (T)recurso;
    }

    public static bool Tem(string caminho) => _guardados.ContainsKey(caminho);

    // Ao encerrar: são do Godot, e ele vai primeiro
    public static void Esquece() => _guardados.Clear();
}
