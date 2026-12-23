using BoletoNetCore.Exceptions;
using NUnit.Framework;

namespace BoletoNetCore.Testes
{
    [TestFixture]
    [Category("Sicoob")]
    public class BancoSicoobTests
    {
        [TestCase("")]
        [TestCase(null)]
        [TestCase(" ")]
        public void Deve_informar_que_falta_a_variacao_da_carteira(string variacao)
        {
            var banco = CriarBanco("1", variacao);

            var ex = Assert.Throws<BoletoNetCoreException>(() => banco.FormataBeneficiario());

            Assert.That(ex.Message, Is.EqualTo("A variação da carteira 1 não foi informada (VariacaoCarteiraPadrao). Variações implementadas: 01, 02."));
        }

        [TestCase("9", "", "9")]
        [TestCase("1", "99", "1/99")]
        public void Deve_informar_que_a_carteira_nao_foi_implementada(string carteira, string variacao, string identificacao)
        {
            var banco = CriarBanco(carteira, variacao);

            var ex = Assert.Throws<BoletoNetCoreException>(() => banco.FormataBeneficiario());

            Assert.That(ex.Message, Is.EqualTo($"Carteira não implementada: {identificacao}"));
        }

        private static IBanco CriarBanco(string carteira, string variacao)
        {
            var contaBancaria = new ContaBancaria
            {
                Agencia = "4277",
                DigitoAgencia = "3",
                Conta = "6498",
                DigitoConta = "0",
                CarteiraPadrao = carteira,
                VariacaoCarteiraPadrao = variacao
            };
            var banco = Banco.Instancia(Bancos.Sicoob);
            banco.Beneficiario = TestUtils.GerarBeneficiario("17227", "8", "", contaBancaria);
            return banco;
        }
    }
}
