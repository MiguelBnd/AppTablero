using System.Windows;
using System.Windows.Controls;

namespace AppTablero
{
    public partial class MainWindow : Window
    {
        public MainWindow()
        {
            InitializeComponent();
            MiTablero.EstadisticasActualizadas += MiTablero_EstadisticasActualizadas;
        }

        private void Window_Loaded(object sender, RoutedEventArgs e)
        {
            MiTablero.CargarDesdeJson();
        }

        private void MiTablero_EstadisticasActualizadas(int total, int completadas)
        {
            int porcentaje = total == 0 ? 0 : (int)((completadas * 100.0) / total);
            TxtProgreso.Text = $"{completadas}/{total} ({porcentaje}%)";
            BarraProgreso.Value = porcentaje;
        }

        private void BtnAnadir_Click(object sender, RoutedEventArgs e)
        {
            if (string.IsNullOrWhiteSpace(TxtTitulo.Text))
            {
                MessageBox.Show("Escribe un título para crear la tarea.", "Campo requerido",
                    MessageBoxButton.OK, MessageBoxImage.Information);
                TxtTitulo.Focus();
                return;
            }

            string desc = string.IsNullOrWhiteSpace(TxtDescripcion.Text)
                ? "Sin descripción adicional."
                : TxtDescripcion.Text.Trim();

            string prioridad = (CmbPrioridad.SelectedItem as ComboBoxItem)?.Content?.ToString() ?? "Media";

            MiTablero.AgregarTarea(TxtTitulo.Text.Trim(), desc, prioridad);

            TxtTitulo.Clear();
            TxtDescripcion.Clear();
            CmbPrioridad.SelectedIndex = 1;
            TxtTitulo.Focus();
        }

        private void TxtBuscar_TextChanged(object sender, TextChangedEventArgs e)
        {
            MiTablero.FiltrarTareas(TxtBuscar.Text);
        }

        private void BtnLimpiarHecho_Click(object sender, RoutedEventArgs e)
        {
            MiTablero.LimpiarCompletadas();
        }
    }
}