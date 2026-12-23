using System;
using System.IO;
using System.Linq;
using System.Text;
using NUnit.Framework;

namespace BoletoNetCore.Testes
{
    /// <summary>
    /// Leitura do retorno CNAB240 do Santander (segmentos T e U), com registros montados
    /// nas posições do layout e dados fictícios.
    /// </summary>
    [TestFixture]
    [Category("Santander Retorno CNAB240")]
    public class BancoSantanderRetornoCnab240Tests
    {
        private const string CnpjPagador = "011222333000181"; // 15 posições
        private const string CnpjEmBranco = "               ";

        // Monta uma linha CNAB240 (240 posições preenchidas com espaço) e aplica os campos por posição.
        private static string MontarRegistro(Action<char[]> preencher)
        {
            var registro = new string(' ', 240).ToCharArray();
            preencher(registro);
            return new string(registro);
        }

        private static void Set(char[] registro, int posicao, string valor)
        {
            for (int i = 0; i < valor.Length; i++)
                registro[posicao + i] = valor[i];
        }

        private static string MontarSegmentoT(string ocorrencia, string documentoPagador, string motivo)
        {
            return MontarRegistro(r =>
            {
                Set(r, 0, "033");               // código do banco
                Set(r, 7, "3");                 // tipo de registro (detalhe)
                Set(r, 13, "T");                // segmento
                Set(r, 15, ocorrencia);         // código de movimento
                Set(r, 40, "0000000001236");    // nosso número (12) + DV
                Set(r, 53, "1");                // carteira
                Set(r, 54, "DOC-1");            // número do documento (15)
                Set(r, 69, "10122026");         // vencimento (DDMMAAAA)
                Set(r, 77, "000000000010000");  // valor do título (15) => 100,00
                Set(r, 128, documentoPagador);  // inscrição do pagador (15) - posições 129-143
                Set(r, 143, "PAGADOR TESTE");   // nome do pagador (40)
                Set(r, 193, "000000000000250"); // tarifa (15) => 2,50 - posições 194-208
                Set(r, 208, motivo);            // motivo da ocorrência (10) - posições 209-218
            });
        }

        private static string MontarSegmentoU(string ocorrencia, string valorPago)
        {
            return MontarRegistro(r =>
            {
                Set(r, 0, "033");
                Set(r, 7, "3");
                Set(r, 13, "U");
                Set(r, 15, ocorrencia);
                Set(r, 17, new string('0', 120)); // oito campos de valor (15 cada)
                Set(r, 77, valorPago);            // valor pago (15) - posições 78-92
                Set(r, 137, "10122026");          // data da ocorrência (DDMMAAAA)
                Set(r, 145, "11122026");          // data do crédito (DDMMAAAA)
            });
        }

        private static Boletos LerArquivo(params string[] registros)
        {
            var conteudo = string.Join(Environment.NewLine, registros);
            var arquivo = new ArquivoRetorno(Banco.Instancia(33), TipoArquivo.CNAB240, variasCarteiras: true);
            using (var stream = new MemoryStream(Encoding.UTF8.GetBytes(conteudo)))
                return arquivo.LerArquivoRetorno(stream);
        }

        [Test]
        public void Deve_ler_o_arquivo_inteiro_quando_o_documento_do_pagador_vem_em_branco()
        {
            var boletos = LerArquivo(
                MontarSegmentoT("26", CnpjEmBranco, "4600000000"),
                MontarSegmentoU("26", "000000000000000"),
                MontarSegmentoT("06", CnpjPagador, "0000000000"),
                MontarSegmentoU("06", "000000000010000"));

            Assert.AreEqual(2, boletos.Count, "Quantidade de boletos");

            Assert.AreEqual("26", boletos[0].CodigoMovimentoRetorno, "Ocorrência do rejeitado");
            Assert.AreEqual(string.Empty, boletos[0].Pagador.CPFCNPJ, "Documento em branco");
            Assert.AreEqual("PAGADOR TESTE", boletos[0].Pagador.Nome.Trim(), "Nome do pagador do rejeitado");

            Assert.AreEqual("06", boletos[1].CodigoMovimentoRetorno, "Ocorrência do pago");
            Assert.AreEqual("11222333000181", boletos[1].Pagador.CPFCNPJ, "Documento do pago");
            Assert.AreEqual(100M, boletos[1].ValorPago, "Valor pago");
        }

        [Test]
        public void Deve_ler_o_motivo_da_ocorrencia_nas_posicoes_209_a_218()
        {
            var boleto = LerArquivo(MontarSegmentoT("26", CnpjPagador, "4600000000")).Single();

            Assert.AreEqual("4600000000", boleto.CodigoMotivoOcorrencia, "Código do motivo");
            CollectionAssert.AreEqual(
                new[] { "Tipo / Número de Inscrição do Pagador Inválidos" },
                boleto.ListMotivosOcorrencia,
                "Descrição do motivo");
            Assert.AreEqual(2.50M, boleto.ValorTarifas, "Tarifa (campo anterior ao motivo)");
        }
    }
}
