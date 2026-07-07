namespace GovTech.Agent.Demo.MockData;

/// <summary>
/// Mock financial data for demonstration purposes.
/// All values are fictional and do not represent any real municipality.
/// </summary>
public static class MockFinancialData
{
    public static object GetBalancete(int municipio, int entidade, int ano, int mes) => new
    {
        municipio = municipio,
        entidade = entidade,
        ano = ano,
        mes = mes,
        totalDebito = 12_450_000.00m,
        totalCredito = 12_450_000.00m,
        contas = new[]
        {
            new { codigo = "1.1.1.1.1.00.00", descricao = "Caixa e Equivalentes", saldoFinal =  980_000.00m },
            new { codigo = "1.1.2.1.1.00.00", descricao = "Créditos a Receber CP", saldoFinal = 2_340_000.00m },
            new { codigo = "2.1.1.1.1.00.00", descricao = "Fornecedores e Contas a Pagar", saldoFinal = 1_120_000.00m },
            new { codigo = "3.1.1.0.0.00.00", descricao = "Receitas Correntes", saldoFinal = 5_600_000.00m },
            new { codigo = "4.1.1.0.0.00.00", descricao = "Despesas Correntes", saldoFinal = 4_980_000.00m },
        }
    };

    public static object GetAccountBalance(string conta, int municipio, int entidade, int ano, int mes) => new
    {
        conta = conta,
        municipio = municipio,
        entidade = entidade,
        ano = ano,
        mes = mes,
        saldoFinal = 980_000.00m,
        totalDebito = 1_500_000.00m,
        totalCredito =   520_000.00m
    };

    public static object GetPendingCommitments(int municipio, int entidade, int ano, int mes) => new
    {
        municipio = municipio,
        entidade = entidade,
        ano = ano,
        mes = mes,
        empenhos = new[]
        {
            new { numero = "2024/0042", credor = "Fornecedor Demo A", valor = 85_000.00m,  diasPendente = 12, status = "normal"  },
            new { numero = "2024/0038", credor = "Fornecedor Demo B", valor = 210_000.00m, diasPendente = 47, status = "alerta"  },
            new { numero = "2024/0021", credor = "Fornecedor Demo C", valor = 430_000.00m, diasPendente = 95, status = "critico" },
        }
    };

    public static object GetPersonnelExpense(int municipio, int entidade, int ano, int mes) => new
    {
        municipio = municipio,
        entidade = entidade,
        ano = ano,
        mes = mes,
        rcl = 8_200_000.00m,
        despesaPessoal = 3_936_000.00m,
        percentualRcl = 48.0m,
        limiteLrf = 54.0m,
        alertaLrf = 51.3m,
        situacao = "dentro_do_limite"
    };

    public static object GetFundebEducation(int municipio, int entidade, int ano, int mes) => new
    {
        municipio = municipio,
        entidade = entidade,
        ano = ano,
        mes = mes,
        receitaFundeb = 2_100_000.00m,
        despesaMagisterio = 1_512_000.00m,
        percentualAplicado = 72.0m,
        minimoConstitucional = 70.0m,
        situacao = "conforme_ec108_2020"
    };

    public static object GetMunicipalSummary(int municipio, int entidade, int ano, int mes) => new
    {
        municipio = municipio,
        entidade = entidade,
        ano = ano,
        mes = mes,
        receitaTotal = 5_600_000.00m,
        despesaTotal = 4_980_000.00m,
        saldoDisponivel = 620_000.00m,
        percentualExecucao = 88.9m
    };
}
