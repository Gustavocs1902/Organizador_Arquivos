namespace Organizador_Arquivos.Components.Enums
{
    public static class Enum_Meses_Extensions
    {
        public static string Obter_Descricao(this Enum_Meses mes)
        {
            return mes switch
            {
                Enum_Meses.Janeiro => "Janeiro",
                Enum_Meses.Fevereiro => "Fevereiro",
                Enum_Meses.Marco => "Março",
                Enum_Meses.Abril => "Abril",
                Enum_Meses.Maio => "Maio",
                Enum_Meses.Junho => "Junho",
                Enum_Meses.Julho => "Julho",
                Enum_Meses.Agosto => "Agosto",
                Enum_Meses.Setembro => "Setembro",
                Enum_Meses.Outubro => "Outubro",
                Enum_Meses.Novembro => "Novembro",
                Enum_Meses.Dezembro => "Dezembro",
                _ => "Mês Inválido"
            };
        }
    }
}
