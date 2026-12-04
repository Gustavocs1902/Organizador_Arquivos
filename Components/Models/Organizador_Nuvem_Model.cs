namespace Organizador_Arquivos.Components.Models
{
    public class Organizador_Nuvem_Model
    {
        public string Pasta_Google_Drive { get; set; } = string.Empty;

        public string Arquivo_Exemplo { get; set; } = string.Empty;

        public string Tipo_Organizacao { get; set; } = "Data";

        public bool Organizar_Por_Dia { get; set; } = false;

        public bool Organizar_Por_Mes { get; set; } = true;

        public bool Organizar_Por_Ano { get; set; } = true;

        public int Arquivos_Encontrados { get; set; }

        public int Arquivos_Lidos { get; set; }

        public int Arquivos_Movidos { get; set; }

        public bool Google_Drive_Conectado { get; set; } = false;
    }
}
