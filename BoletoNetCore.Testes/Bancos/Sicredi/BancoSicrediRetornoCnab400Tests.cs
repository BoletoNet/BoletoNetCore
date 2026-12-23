using System;
using System.IO;
using System.Linq;
using System.Text;
using NUnit.Framework;

namespace BoletoNetCore.Testes
{
    /// <summary>
    /// Leitura do retorno CNAB400 do Sicredi (registro detalhe), com registros montados
    /// nas posições do layout e dados fictícios.
    /// </summary>
    [TestFixture]
    [Category("Sicredi Retorno CNAB400")]
    public class BancoSicrediRetornoCnab400Tests
    {
        private const string TarifaEmBranco = "             "; // 13 posições

        // Monta uma linha CNAB400 (400 posições preenchidas com espaço) e aplica os campos por posição.
        private static string MontarRegistro(Action<char[]> preencher)
        {
            var registro = new string(' ', 400).ToCharArray();
            preencher(registro);
            return new string(registro);
        }

        private static void Set(char[] registro, int posicao, string valor)
        {
            for (int i = 0; i < valor.Length; i++)
                registro[posicao + i] = valor[i];
        }

        private static string MontarDetalhe(string tarifa, string valorPago, string juros)
        {
            return MontarRegistro(r =>
            {
                Set(r, 0, "1");               // tipo de registro (detalhe)
                Set(r, 47, "262000012");      // nosso número (8) + DV
                Set(r, 108, "06");            // ocorrência (liquidação normal)
                Set(r, 110, "101226");        // data da ocorrência (DDMMAA)
                Set(r, 116, "DOC-1");         // número do documento (10)
                Set(r, 146, "101226");        // vencimento (DDMMAA)
                Set(r, 152, "0000000010000"); // valor do título (13) => 100,00
                Set(r, 174, "A");             // espécie do documento
                Set(r, 175, tarifa);          // tarifa (13) - posições 176-188
                Set(r, 227, "0000000000000"); // abatimento (13)
                Set(r, 240, "0000000000000"); // desconto (13)
                Set(r, 253, valorPago);       // valor pago (13) - posições 254-266
                Set(r, 266, juros);           // juros de mora (13) - posições 267-279
                Set(r, 279, "0000000000000"); // multa (13)
                Set(r, 318, "0000000000");    // motivos da ocorrência (10)
                Set(r, 328, "20261211");      // data do crédito (AAAAMMDD)
            });
        }

        private static Boletos LerArquivo(params string[] registros)
        {
            var conteudo = string.Join(Environment.NewLine, registros);
            var arquivo = new ArquivoRetorno(Banco.Instancia(748), TipoArquivo.CNAB400, variasCarteiras: true);
            using (var stream = new MemoryStream(Encoding.UTF8.GetBytes(conteudo)))
                return arquivo.LerArquivoRetorno(stream);
        }

        [Test]
        public void Nao_deve_somar_os_juros_de_novo_no_valor_pago()
        {
            var boleto = LerArquivo(MontarDetalhe("0000000000250", "0000000010500", "0000000000500")).Single();

            Assert.AreEqual(100M, boleto.ValorTitulo, "Valor do título");
            Assert.AreEqual(5M, boleto.ValorJurosDia, "Juros");
            Assert.AreEqual(105M, boleto.ValorPago, "Valor pago (já inclui os juros)");
            Assert.AreEqual(2.50M, boleto.ValorTarifas, "Tarifa");
        }

        [Test]
        public void Deve_considerar_zero_quando_a_tarifa_vem_em_branco()
        {
            var boleto = LerArquivo(MontarDetalhe(TarifaEmBranco, "0000000010000", "0000000000000")).Single();

            Assert.AreEqual(0M, boleto.ValorTarifas, "Tarifa em branco");
            Assert.AreEqual(100M, boleto.ValorPago, "Valor pago");
        }
    }
}
