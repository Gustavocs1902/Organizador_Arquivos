using Microsoft.AspNetCore.Components;

namespace Organizador_Arquivos.Components.Layout
{
    public partial class Menu
    {
        [Inject]
        private NavigationManager NavigationManager { get; set; }
        private void AbrirLocal()
        {
            // Aqui você chama a tela de organização local
            NavigationManager.NavigateTo("/organizador-local");
        }

        private void AbrirNuvem()
        {
            // Aqui você chama a tela de organização em nuvem
            NavigationManager.NavigateTo("/organizador-nuvem");
        }

        private void AbrirAjustes()
        {
            // Aqui você chama uma tela/modal de ajustes
            NavigationManager.NavigateTo("/ajustes");
        }

        private void AbrirUnificarArquivos()
        {
            NavigationManager.NavigateTo("/unificar-arquivos");
        }
    }
}
