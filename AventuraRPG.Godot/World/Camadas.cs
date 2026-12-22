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
}
