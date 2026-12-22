using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Security.Cryptography;

namespace Motor
{
    /*  As aventuras salvas: um arquivo por espaço, numa pasta só delas
        (aventura1.json, aventura2.json...). O nome do arquivo é a única ligação
        entre um espaço e o seu conteúdo: um arquivo estragado não afeta os outros.
        A pasta é decisão da apresentação. Nada aqui lança exceção: o que não pôde
        ser feito é devolvido, para o jogador saber. */
    public class Aventuras
    {
        public const int Total = 6;

        // O que há num espaço. O Estado só vem preenchido se for Valido
        public record Espaco(int Numero, Salvamento.Situacao Situacao, Salvamento.EstadoJogo Estado, DateTime? SalvoEm)
        {
            public bool Vazio => Situacao == Salvamento.Situacao.Ausente;
            public bool Abre => Situacao == Salvamento.Situacao.Valido;
        }

        public enum Migracao { Nada, Feita, SemEspaco, Falhou }

        private readonly string _pasta;

        public Aventuras(string pasta) => _pasta = pasta;

        public string Caminho(int numero) => Path.Combine(_pasta, $"aventura{numero}.json");
        private string ArquivoUltima => Path.Combine(_pasta, "ultima.txt");
        private string ArquivoMigrada => Path.Combine(_pasta, "migrada.txt");
        private string EmMigracao => Path.Combine(_pasta, "migracao.tmp");

        public Espaco Examinar(int numero)
        {
            string caminho = Caminho(numero);
            var situacao = Salvamento.Examinar(caminho, out var estado);
            // Até a versão 3 o save não dizia quando foi feito: vale a data do arquivo
            DateTime? salvoEm = situacao == Salvamento.Situacao.Ausente ? null
                : estado?.SalvoEm?.ToLocalTime() ?? Tenta(() => File.GetLastWriteTime(caminho), (DateTime?)null);
            return new Espaco(numero, situacao, estado, salvoEm);
        }

        public List<Espaco> Todas() => Enumerable.Range(1, Total).Select(Examinar).ToList();

        // A que Continuar abre: a última usada ou, se ela não abre mais, a salva por
        // último (nulo = nenhuma abre)
        public static Espaco MaisRecente(List<Espaco> todas, int? ultima) =>
            todas.Where(e => e.Abre).OrderByDescending(e => e.Numero == ultima).ThenByDescending(e => e.SalvoEm).FirstOrDefault();

        public int? Ultima => Tenta(() => int.TryParse(File.ReadAllText(ArquivoUltima), out int n) ? n : (int?)null, null);

        // Só uma comodidade: se não der para anotar, vale a data dos saves
        public void MarcaUso(int numero) => Tenta(() => { File.WriteAllText(ArquivoUltima, $"{numero}"); return true; }, false);

        // O conteúdo exato do arquivo, para saber se outro o trocou (nulo = não há;
        // "?" = não se deixa ler)
        public string Conteudo(int numero)
        {
            try
            {
                return File.ReadAllText(Caminho(numero));
            }
            catch (Exception e) when (e is FileNotFoundException || e is DirectoryNotFoundException)
            {
                return null;
            }
            catch (Exception e) when (e is IOException || e is UnauthorizedAccessException)
            {
                return "?";
            }
        }

        // substitui: há ali outra aventura, que fica guardada em .excluida. Falhando
        // qualquer passo, ela continua no lugar
        public bool Salvar(Partida partida, int numero, bool substitui = false)
        {
            string caminho = Caminho(numero);
            if (!Tenta(() =>
                {
                    Directory.CreateDirectory(_pasta);
                    if (substitui && File.Exists(caminho))
                        File.Copy(caminho, caminho + ".excluida", true);
                    return true;
                }, false) || !partida.Salvar(caminho))
                return false;
            MarcaUso(numero);
            return true;
        }

        // Esvazia o espaço. O arquivo não é apagado: vira .excluida, no lugar da
        // exclusão anterior dali. As cópias de versões antigas (.v1...) o acompanham,
        // ou impediriam as da próxima aventura
        public bool Excluir(int numero)
        {
            string caminho = Caminho(numero);
            return Tenta(() =>
            {
                File.Move(caminho, caminho + ".excluida", true);
                for (int versao = 1; versao < Salvamento.VersaoAtual; versao++)
                    if (File.Exists($"{caminho}.v{versao}"))
                        Tenta(() => { File.Move($"{caminho}.v{versao}", $"{caminho}.v{versao}.excluida", true); return true; }, false);
                return true;
            }, false);
        }

        /*  O save único das versões anteriores passa a ocupar um espaço livre. O
            arquivo antigo nunca é tocado: é o original preservado.

            Para não repetir, a impressão digital dele fica anotada ANTES de o espaço
            aparecer. Interrompida em qualquer ponto, a próxima abertura termina a
            cópia ou a recomeça, e nunca faz uma segunda; e uma aventura migrada e
            depois excluída não volta. Se o jogador usar uma versão antiga e o save
            dela mudar, ele entra como outra aventura: nada se perde nem se sobrepõe. */
        public Migracao Migrar(string saveAntigo, out int numero)
        {
            int destino = 0;
            var resultado = Tenta(() =>
            {
                if (saveAntigo == null || !File.Exists(saveAntigo))
                    return Migracao.Nada;
                byte[] original = File.ReadAllBytes(saveAntigo);
                string digital = Convert.ToHexString(SHA256.HashData(original));

                // Anotação: impressão digital e espaço. Com a cópia ainda em
                // migracao.tmp, ela não chegou ao seu lugar: recomeça, mesmo que o
                // espaço de antes já tenha outra aventura
                string anotada = File.Exists(ArquivoMigrada) ? File.ReadAllText(ArquivoMigrada).Split(' ')[0] : "";
                if (anotada == digital && !File.Exists(EmMigracao))
                    return Migracao.Nada;

                // Já está aqui, e a anotação é que se perdeu
                var numeros = Enumerable.Range(1, Total);
                int igual = numeros.FirstOrDefault(n => File.Exists(Caminho(n)) && File.ReadAllBytes(Caminho(n)).SequenceEqual(original));
                if (igual != 0)
                {
                    File.WriteAllText(ArquivoMigrada, $"{digital} {igual}");
                    File.Delete(EmMigracao);
                    return Migracao.Nada;
                }

                destino = numeros.FirstOrDefault(n => !File.Exists(Caminho(n)));
                if (destino == 0)
                    return Migracao.SemEspaco;
                Directory.CreateDirectory(_pasta);
                Copia();
                File.WriteAllText(ArquivoMigrada, $"{digital} {destino}");
                File.Move(EmMigracao, Caminho(destino));
                return Migracao.Feita;

                // Com a data do original, que é a do salvamento
                void Copia()
                {
                    File.WriteAllBytes(EmMigracao, original);
                    File.SetLastWriteTimeUtc(EmMigracao, File.GetLastWriteTimeUtc(saveAntigo));
                }
            }, Migracao.Falhou);
            numero = destino;
            return resultado;
        }

        private static T Tenta<T>(Func<T> acao, T senao)
        {
            try
            {
                return acao();
            }
            catch (Exception e) when (e is IOException || e is UnauthorizedAccessException)
            {
                return senao;
            }
        }
    }
}
