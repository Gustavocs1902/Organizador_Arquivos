using Microsoft.AspNetCore.Components;
using Organizador_Arquivos.Components.Models;

namespace Organizador_Arquivos.Components.Pages
{
    public partial class Organizador_Nuvem
    {
        [Inject]
        private NavigationManager NavigationManager { get; set; } = default!;

        protected Organizador_Nuvem_Model Modelo { get; set; } = new();

        protected bool MostrarCamposData => Modelo.Tipo_Organizacao == "Data";

        protected string StatusGoogleDrive => Modelo.Google_Drive_Conectado ? "Conectado" : "Não conectado";

        protected void ConectarGoogleDrive()
        {
            // Aqui depois você chama a autenticação do Google Drive.
            // Por enquanto é só simulação visual.
            Modelo.Google_Drive_Conectado = true;
        }

        protected void OrganizarArquivos()
        {
            // Aqui depois você chama a regra real para organizar arquivos no Google Drive.

            Modelo.Arquivos_Encontrados = 120;
            Modelo.Arquivos_Lidos = 120;
            Modelo.Arquivos_Movidos = 120;
        }

        protected void Cancelar()
        {
            NavigationManager.NavigateTo("/");
        }
    }
}