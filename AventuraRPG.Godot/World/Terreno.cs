using System;
using System.Collections.Generic;
using System.Linq;
using Godot;

/* O chão das áreas grandes: estradas que fazem curvas, manchas de terra e água
   com margem, pintados por um shader com os tiles 32x32 do projeto. A área
   descreve as formas (Faixa, Mancha, Seca); elas viram uma máscara pequena, de
   onde saem o desenho, o som dos passos e a colisão da água: uma fonte só. */
public class Terreno
{
    public enum Canal { Estrada, Terra, Agua, Outro }

    private const int Escala = 4;       // unidades do mundo por ponto da máscara
    private const float Suave = 24f;    // largura da transição

    public Rect2 Regiao { get; }
    private readonly int _largura, _altura;
    private readonly float[][] _valores;

    public Terreno(Rect2 regiao)
    {
        Regiao = regiao;
        _largura = Mathf.CeilToInt(regiao.Size.X / Escala);
        _altura = Mathf.CeilToInt(regiao.Size.Y / Escala);
        _valores = Enumerable.Range(0, 4).Select(_ => new float[_largura * _altura]).ToArray();
    }

    // Uma faixa ao longo dos pontos (estrada, trilha), com o raio dado
    public void Faixa(Canal canal, float raio, params Vector2[] pontos) => Traca(canal, raio, pontos, false);

    // Terra firme através da água
    public void Seca(float raio, params Vector2[] pontos) => Traca(Canal.Agua, raio, pontos, true);

    // Uma elipse
    public void Mancha(Canal canal, Vector2 centro, Vector2 raios)
    {
        float menor = Mathf.Min(raios.X, raios.Y);
        Pinta(canal, new Rect2(centro - raios, raios * 2), p => (1f - ((p - centro) / raios).Length()) * menor, false, Mathf.Max(raios.X, raios.Y) / menor);
    }

    private void Traca(Canal canal, float raio, Vector2[] pontos, bool tira)
    {
        var curva = Curva(pontos);
        for (int i = 0; i + 1 < curva.Count; i++)
        {
            var (a, b) = (curva[i], curva[i + 1]);
            var caixa = new Rect2(a, Vector2.Zero).Expand(b).Grow(raio);
            Pinta(canal, caixa, p => raio - p.DistanceTo(Geometry2D.GetClosestPointToSegment(p, a, b)), tira);
        }
    }

    // Uma curva suave que passa pelos pontos (Catmull-Rom)
    public static List<Vector2> Curva(params Vector2[] pontos)
    {
        var saida = new List<Vector2> { pontos[0] };
        for (int i = 0; i + 1 < pontos.Length; i++)
        {
            var antes = pontos[Math.Max(0, i - 1)];
            var depois = pontos[Math.Min(pontos.Length - 1, i + 2)];
            for (int k = 1; k <= 6; k++)
                saida.Add(pontos[i].CubicInterpolate(pontos[i + 1], antes, depois, k / 6f));
        }
        return saida;
    }

    // dentro: a distância até a borda da forma, positiva do lado de dentro
    private void Pinta(Canal canal, Rect2 caixa, Func<Vector2, float> dentro, bool tira, float folga = 1f)
    {
        var valores = _valores[(int)canal];
        caixa = caixa.Grow(Suave * folga);
        int x0 = Math.Max(0, (int)((caixa.Position.X - Regiao.Position.X) / Escala)), x1 = Math.Min(_largura - 1, (int)((caixa.End.X - Regiao.Position.X) / Escala));
        int y0 = Math.Max(0, (int)((caixa.Position.Y - Regiao.Position.Y) / Escala)), y1 = Math.Min(_altura - 1, (int)((caixa.End.Y - Regiao.Position.Y) / Escala));
        for (int y = y0; y <= y1; y++)
            for (int x = x0; x <= x1; x++)
            {
                float valor = Mathf.Clamp(0.5f + dentro(Regiao.Position + new Vector2(x + 0.5f, y + 0.5f) * Escala) / (2f * Suave), 0f, 1f);
                ref float atual = ref valores[y * _largura + x];
                atual = tira ? Math.Min(atual, 1f - valor) : Math.Max(atual, valor);
            }
    }

    // 0 a 1; a partir de 0,5 o ponto está dentro
    public float Valor(Canal canal, Vector2 ponto)
    {
        var p = (ponto - Regiao.Position) / Escala;
        int x = Math.Clamp((int)p.X, 0, _largura - 1), y = Math.Clamp((int)p.Y, 0, _altura - 1);
        return _valores[(int)canal][y * _largura + x];
    }

    // Põe o chão na área. Tiles: folhas de assets/arte com 4 variações lado a lado
    public void Monta(Node2D area, string chao, string outro, string estrada, string terra, Color aguaRasa, Color aguaFunda)
    {
        var dados = new byte[_largura * _altura * 4];
        for (int i = 0; i < _largura * _altura; i++)
            for (int canal = 0; canal < 4; canal++)
                dados[i * 4 + canal] = (byte)(_valores[canal][i] * 255f);
        var material = new ShaderMaterial { Shader = _shader ??= new Shader { Code = Codigo } };
        material.SetShaderParameter("mascara", ImageTexture.CreateFromImage(Image.CreateFromData(_largura, _altura, false, Image.Format.Rgba8, dados)));
        foreach (var (nome, folha) in new[] { ("chao", chao), ("outro", outro), ("estrada", estrada), ("terra", terra) })
            material.SetShaderParameter(nome, Recursos.Carrega<Texture2D>($"res://assets/arte/{folha}.png"));
        material.SetShaderParameter("origem", Regiao.Position);
        material.SetShaderParameter("tamanho", new Vector2(_largura, _altura) * Escala);
        material.SetShaderParameter("rasa", aguaRasa);
        material.SetShaderParameter("funda", aguaFunda);
        var (a, b) = (Regiao.Position, Regiao.End);
        area.AddChild(new Polygon2D { Name = "Chao", Polygon = new[] { a, new Vector2(b.X, a.Y), b, new Vector2(a.X, b.Y) }, Material = material, ZIndex = -5 });
        BarraAgua(area);
    }

    // A colisão da água sai da própria máscara
    private void BarraAgua(Node2D area)
    {
        var agua = _valores[(int)Canal.Agua];
        if (agua.All(v => v < 0.5f))
            return;
        var dados = new byte[_largura * _altura * 4];
        for (int i = 0; i < agua.Length; i++)
            dados[i * 4 + 3] = agua[i] >= 0.5f ? (byte)255 : (byte)0;
        var mapa = new Bitmap();
        mapa.CreateFromImageAlpha(Image.CreateFromData(_largura, _altura, false, Image.Format.Rgba8, dados));
        var corpo = new StaticBody2D { Name = "Agua", CollisionLayer = Camadas.Agua, CollisionMask = 0, Position = Regiao.Position };
        foreach (var contorno in mapa.OpaqueToPolygons(new Rect2I(0, 0, _largura, _altura), 1.2f))
            corpo.AddChild(new CollisionPolygon2D { Polygon = contorno.Select(p => p * Escala).ToArray() });
        area.AddChild(corpo);
    }

    private static Shader _shader;
    private const string Codigo = @"
shader_type canvas_item;
uniform sampler2D mascara : filter_linear, repeat_disable;
uniform sampler2D chao : filter_nearest;
uniform sampler2D outro : filter_nearest;
uniform sampler2D estrada : filter_nearest;
uniform sampler2D terra : filter_nearest;
uniform vec2 origem;
uniform vec2 tamanho;
uniform vec4 rasa : source_color;
uniform vec4 funda : source_color;
varying vec2 lugar;

void vertex() { lugar = VERTEX; }

float sorte(vec2 c) { return fract(sin(dot(c, vec2(12.9898, 78.233))) * 43758.5453); }
float ruido(vec2 q) {
    vec2 i = floor(q), f = fract(q);
    f = f * f * (3.0 - 2.0 * f);
    return mix(mix(sorte(i), sorte(i + vec2(1.0, 0.0)), f.x), mix(sorte(i + vec2(0.0, 1.0)), sorte(i + vec2(1.0, 1.0)), f.x), f.y);
}
vec2 tile(vec2 q) { return (vec2(floor(sorte(floor(q / 32.0)) * 4.0) * 32.0, 0.0) + mod(q, 32.0) + 0.5) / vec2(128.0, 32.0); }

void fragment() {
    vec2 q = floor(lugar);
    vec4 m = texture(mascara, (q - origem) / tamanho);
    float n = (ruido(q / 11.0) - 0.5) * 0.34 + (ruido(q / 4.0) - 0.5) * 0.16;
    vec2 uv = tile(q);
    vec3 cor = textureLod(chao, uv, 0.0).rgb;
    if (m.a + (ruido(q / 40.0) - 0.5) * 0.7 + (sorte(q) - 0.5) * 0.16 > 0.5) cor = textureLod(outro, uv, 0.0).rgb;
    if (m.g + n > 0.5) cor = textureLod(terra, uv, 0.0).rgb;
    else if (m.g + n > 0.45) cor *= 0.88;
    float gasta = max(0.0, ruido(q / 26.0 + 7.0) - 0.62) * 1.6; // onde o mato voltou
    if (m.r + n * 0.8 - gasta > 0.5) cor = textureLod(estrada, uv, 0.0).rgb;
    else if (m.r + n * 0.8 - gasta > 0.45) cor *= 0.85;
    float a = m.b + n * 0.3;
    if (a > 0.5) {
        float fundo = floor(smoothstep(0.5, 0.98, a) * 4.0 + sorte(q) * 0.35) / 4.0;
        cor = mix(rasa.rgb, funda.rgb, clamp(fundo, 0.0, 1.0));
        float onda = ruido(q / vec2(17.0, 5.0) + vec2(TIME * 0.22, TIME * 0.12)) + ruido(q / vec2(9.0, 3.0) - vec2(TIME * 0.16, 0.0)) * 0.5;
        if (onda > 1.08) cor *= 1.2;
        if (a < 0.53 + 0.015 * sin(TIME * 1.3 + q.x * 0.05)) cor = mix(cor, vec3(0.78, 0.84, 0.80), 0.55);
    } else if (a > 0.43) cor = mix(cor, vec3(0.25, 0.21, 0.17), 0.62);
    COLOR = vec4(cor, 1.0);
}";
}
