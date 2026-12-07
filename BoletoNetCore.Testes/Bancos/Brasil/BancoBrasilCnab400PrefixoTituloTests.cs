using System;
using System.IO;
using System.Linq;
using System.Text;
using NUnit.Framework;

namespace BoletoNetCore.Testes
{
    /// <summary>
    /// Banco do Brasil, CBR641 (CNAB400): prefixo do título nas posições 089-091 do registro 7.
    /// </summary>
    /// <remarks>
    /// As remessas reais geradas pelo legado (CobreBem), aceitas pelo BB por anos, trazem "AI "
    /// (A, I, branco) no prefixo de todo registro 7 — no registro (comando 01) e na baixa
    /// (comando 02). A biblioteca gravava brancos.
    /// </remarks>
    [TestFixture]
    [Category("Brasil CNAB400 prefixo do título")]
    public class BancoBrasilCnab400PrefixoTituloTests
    {
        private IBanco _banco;

        [SetUp]
        public void Preparar()
        {
            var contaBancaria = new ContaBancaria
            {
                Agencia = "1234",
                DigitoAgencia = "X",
                Conta = "123456",
                DigitoConta = "X",
                CarteiraPadrao = "17",
                VariacaoCarteiraPadrao = "019",
                TipoCarteiraPadrao = TipoCarteira.CarteiraCobrancaSimples,
                TipoFormaCadastramento = TipoFormaCadastramento.ComRegistro,
                TipoImpressaoBoleto = TipoImpressaoBoleto.Empresa
            };
            _banco = Banco.Instancia(Bancos.BancoDoBrasil);
            _banco.Beneficiario = TestUtils.GerarBeneficiario("1234567", "", "", contaBancaria);
            _banco.FormataBeneficiario();
        }

        [TestCase("01")]
        [TestCase("02")]
        public void Registro_7_leva_AI_no_prefixo_do_titulo(string comando)
        {
            // Três boletos: TestUtils põe avalista no terceiro, o que muda a posição 088 vizinha.
            var boletos = TestUtils.GerarBoletos(_banco, 3, "N", 223344);
            foreach (var boleto in boletos)
                boleto.CodigoMovimentoRetorno = comando;

            var registros7 = GerarRemessa(boletos)
                .Split(new[] { "\r\n", "\n" }, StringSplitOptions.RemoveEmptyEntries)
                .Where(linha => linha.StartsWith("7"))
                .ToList();

            Assert.That(registros7, Has.Count.EqualTo(3));
            foreach (var registro in registros7)
            {
                Assert.That(registro.Substring(108, 2), Is.EqualTo(comando));
                Assert.That(registro.Substring(88, 3), Is.EqualTo("AI "));
            }
        }

        private string GerarRemessa(Boletos boletos)
        {
            var arquivo = new ArquivoRemessa(_banco, TipoArquivo.CNAB400, 1);

            using (var stream = new MemoryStream())
            {
                arquivo.GerarArquivoRemessa(boletos, stream);
                return Encoding.GetEncoding("ISO-8859-1").GetString(stream.ToArray());
            }
        }
    }
}
