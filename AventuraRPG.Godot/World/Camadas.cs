using Godot;

/* Camadas de colisão. As paredes e os móveis ficam na 1, o padrão do Godot. */
public static class Camadas
{
    public const uint Cenario = 1;
    public const uint Jogador = 2;
    public const uint Inimigo = 4;
    // Um corpo que bloqueia a passagem (a Aranha); os demais o jogador empurra
    public const uint InimigoGrande = 8;
    // Água: ninguém entra nem rola por cima, mas se vê e se atira através dela
    public const uint Agua = 16;

    public const uint Barreiras = Cenario | Agua;

    // O que um raio encontra primeiro, e onde (coordenadas globais). A pergunta é uma só, reaproveitada, e a resposta se
    // solta na hora: são vários por passo, e cada objeto do Godot largado pesa na próxima coleta de lixo.
    // dentro: conta também o corpo em que o raio começa
    private static PhysicsRayQueryParameters2D _pergunta;
    public static bool Raio(Node2D quem, Vector2 de, Vector2 ate, uint camadas, bool dentro, out Vector2 onde)
    {
        _pergunta ??= new PhysicsRayQueryParameters2D();
        (_pergunta.From, _pergunta.To, _pergunta.CollisionMask, _pergunta.HitFromInside) = (de, ate, camadas, dentro);
        using var achado = quem.GetWorld2D().DirectSpaceState.IntersectRay(_pergunta);
        bool bateu = achado.Count > 0;
        onde = bateu ? (Vector2)achado["position"] : ate;
        return bateu;
    }
    public static void Esquece() => _pergunta = null;
}
