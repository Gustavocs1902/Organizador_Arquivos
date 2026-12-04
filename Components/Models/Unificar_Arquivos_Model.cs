namespace Organizador_Arquivos.Components.Models
{
    public class Unificar_Arquivos_Model
    {
        public string Caminho_Pasta_Origem { get; set; } = string.Empty;

        public string Nome_Arquivo_Final { get; set; } = "PDF_Unificado.pdf";

        public string Caminho_Arquivo_Final { get; set; } = string.Empty;

        public int Arquivos_Encontrados { get; set; }

        public int Arquivos_Unificados { get; set; }

        public bool Excluir_Arquivos_Originais { get; set; }

        public string Tipo_Nome_Arquivo { get; set; } = "Nome";

        public bool Nome_Com_Dia { get; set; }

        public bool Nome_Com_Mes { get; set; } = true;

        public bool Nome_Com_Ano { get; set; } = true;
        public bool E_Teste { get; set; }

        public string Pastas_Ignoradas { get; set; } = string.Empty;

        public string Pasta_Central_Unificados { get; set; } = string.Empty;
        public List<string> Lista_Pastas_Ignoradas { get; set; } = new();
    }
}