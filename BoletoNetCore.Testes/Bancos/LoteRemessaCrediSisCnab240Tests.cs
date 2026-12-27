using System;
using System.IO;
using System.Linq;
using System.Text;
using NUnit.Framework;

namespace BoletoNetCore.Testes
{
    [TestFixture]
    [Category("Testes Cnab")]
    public class LoteRemessaCrediSisCnab240Tests
    {
        [Test]
        public void CrediSIS_deve_usar_o_mesmo_numero_de_lote_em_todos_os_registros_do_lote()
        {
            var banco = Banco.Instancia((Bancos)97);
            var beneficiarioAnterior = banco.Beneficiario;
            try
            {
                banco.Beneficiario = TestUtils.GerarBeneficiario("123456", "1", "", new ContaBancaria
                {
                    Agencia = "0001",
                    Conta = "123456",
                    DigitoConta = "1",
                    CarteiraPadrao = "18",
                    CodigoConvenio = "123456",
                    TipoCarteiraPadrao = TipoCarteira.CarteiraCobrancaSimples
                });

                var boletos = new Boletos { Banco = banco };
                boletos.Add(new Boleto(banco)
                {
                    Pagador = TestUtils.GerarPagador(),
                    DataVencimento = new DateTime(2027, 3, 10),
                    DataMulta = new DateTime(2027, 3, 11),
                    ValorMulta = 2,
                    ValorTitulo = 100,
                    NossoNumero = "1",
                    MensagemArquivoRemessa = "Mensagem"
                });

                var stream = new MemoryStream();
                new ArquivoRemessa(banco, TipoArquivo.CNAB240, 1).GerarArquivoRemessa(boletos, stream);
                var linhas = Encoding.GetEncoding("ISO-8859-1").GetString(stream.ToArray())
                    .Split(new[] { Environment.NewLine }, StringSplitOptions.RemoveEmptyEntries);

                // Retira o header e o trailer do arquivo: sobram os registros do lote 1
                var lotes = linhas.Skip(1).Take(linhas.Length - 2).Select(linha => linha.Substring(3, 4));

                Assert.That(lotes, Is.All.EqualTo("0001"));
            }
            finally
            {
                banco.Beneficiario = beneficiarioAnterior;
            }
        }
    }
}
