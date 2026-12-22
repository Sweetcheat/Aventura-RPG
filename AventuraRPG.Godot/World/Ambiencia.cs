using System.Collections.Generic;
using Godot;

/* Som ambiente contínuo (água, vento, grilos, fogo...): um tocador por laço
   de Som.Lacos, criado quando é ouvido pela primeira vez. A área diz o volume
   que quer para cada laço (AreaLocal.SonsAmbiente) e o volume caminha até lá:
   na troca de área os sons se cruzam em vez de cortar. */
public partial class Ambiencia : Node
{
    private const float Transicao = 0.8f; // volume (0..1) por segundo

    private readonly Dictionary<string, AudioStreamPlayer> _tocadores = new();
    private readonly Dictionary<string, float> _volumes = new();

    // Volume atual de um laço (0 = calado)
    public float Volume(string laco) => _volumes.GetValueOrDefault(laco);

    public void Atualiza(IReadOnlyDictionary<string, float> alvos, double delta)
    {
        foreach (var laco in Som.Lacos.Keys)
        {
            float alvo = alvos.GetValueOrDefault(laco);
            float volume = Mathf.MoveToward(Volume(laco), alvo, Transicao * (float)delta);
            if (volume == Volume(laco))
                continue;

            if (!_tocadores.TryGetValue(laco, out var tocador))
            {
                _tocadores[laco] = tocador = new AudioStreamPlayer { Stream = Som.Obtem(laco), Bus = "Ambiente" };
                AddChild(tocador);
            }
            _volumes[laco] = volume;
            tocador.VolumeDb = Mathf.LinearToDb(Mathf.Max(volume, 0.0001f));
            if (volume <= 0f)
                tocador.Stop();
            else if (!tocador.Playing)
                tocador.Play();
        }
    }
}
