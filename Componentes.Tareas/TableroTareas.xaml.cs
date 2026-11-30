using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.Json;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Shapes;

namespace Componentes.Tareas
{
    public partial class TableroTareas : UserControl
    {
        private record ColumnaExtra(Border Borde, StackPanel Panel, TextBlock Contador, TextBlock Vacio, string Nombre);

        private readonly List<ColumnaExtra> _columnasExtra = new();
        private Point _puntoInicioArrastre;
        private readonly string _rutaJson = System.IO.Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "tareas.json");

        public event Action<int, int>? EstadisticasActualizadas;

        public TableroTareas()
        {
            InitializeComponent();
        }

        public void CrearColumnaPersonalizada(string nombreColumna)
        {
            string nombreLimpio = nombreColumna.Trim();
            if (string.IsNullOrWhiteSpace(nombreLimpio)) return;

            if (_columnasExtra.Any(c => c.Nombre.Equals(nombreLimpio, StringComparison.OrdinalIgnoreCase)))
            {
                MessageBox.Show("Ya existe una columna personalizada con ese nombre.", "Columna duplicada",
                    MessageBoxButton.OK, MessageBoxImage.Information);
                return;
            }

            string tagColumna = $"Custom:{nombreLimpio}";

            var borde = new Border
            {
                Width = 320,
                Background = BrushFromHex("#F8FAFC"),
                BorderBrush = BrushFromHex("#E2E8F0"),
                BorderThickness = new Thickness(1.5),
                CornerRadius = new CornerRadius(12),
                Padding = new Thickness(14),
                Margin = new Thickness(0, 0, 16, 0)
            };

            var dock = new DockPanel();

            var cabecera = new DockPanel { Margin = new Thickness(2, 0, 2, 14) };
            DockPanel.SetDock(cabecera, Dock.Top);

            var derechaCabecera = new StackPanel
            {
                Orientation = Orientation.Horizontal,
                VerticalAlignment = VerticalAlignment.Center
            };
            DockPanel.SetDock(derechaCabecera, Dock.Right);

            var contadorTxt = new TextBlock
            {
                Text = "0",
                FontSize = 11.5,
                FontWeight = FontWeights.Bold,
                Foreground = BrushFromHex("#6D28D9")
            };
            var contadorBadge = new Border
            {
                Background = BrushFromHex("#EDE9FE"),
                CornerRadius = new CornerRadius(10),
                Padding = new Thickness(9, 3, 9, 3),
                Margin = new Thickness(0, 0, 6, 0),
                VerticalAlignment = VerticalAlignment.Center,
                Child = contadorTxt
            };

            var btnEliminarCol = new Button
            {
                Content = "✕",
                Tag = nombreLimpio,
                FontSize = 11,
                FontWeight = FontWeights.Bold,
                Foreground = BrushFromHex("#DC2626"),
                Background = BrushFromHex("#FEF2F2"),
                BorderBrush = BrushFromHex("#FECACA"),
                BorderThickness = new Thickness(1),
                Padding = new Thickness(6, 2, 6, 2),
                Cursor = Cursors.Hand,
                ToolTip = $"Eliminar columna '{nombreLimpio}'"
            };
            btnEliminarCol.Click += BtnEliminarColumna_Click;

            derechaCabecera.Children.Add(contadorBadge);
            derechaCabecera.Children.Add(btnEliminarCol);

            var izquierda = new StackPanel { Orientation = Orientation.Horizontal, VerticalAlignment = VerticalAlignment.Center };
            var badgeDot = new Border
            {
                Background = BrushFromHex("#EDE9FE"),
                CornerRadius = new CornerRadius(6),
                Padding = new Thickness(6, 4, 6, 4),
                Margin = new Thickness(0, 0, 8, 0)
            };
            badgeDot.Child = new Ellipse { Width = 8, Height = 8, Fill = BrushFromHex("#8B5CF6") };

            var tituloTxt = new TextBlock
            {
                Text = nombreLimpio.ToUpperInvariant(),
                FontWeight = FontWeights.Bold,
                FontSize = 13,
                Foreground = BrushFromHex("#1E293B"),
                VerticalAlignment = VerticalAlignment.Center
            };

            izquierda.Children.Add(badgeDot);
            izquierda.Children.Add(tituloTxt);

            cabecera.Children.Add(derechaCabecera);
            cabecera.Children.Add(izquierda);

            var gridCuerpo = new Grid();
            var vacioTxt = new TextBlock
            {
                Text = "Arrastra tareas aquí",
                Foreground = BrushFromHex("#94A3B8"),
                FontSize = 12,
                FontStyle = FontStyles.Italic,
                HorizontalAlignment = HorizontalAlignment.Center,
                VerticalAlignment = VerticalAlignment.Center,
                IsHitTestVisible = false
            };

            var panelTareas = new StackPanel
            {
                Background = Brushes.Transparent,
                MinHeight = 280
            };

            var scroll = new ScrollViewer
            {
                VerticalScrollBarVisibility = ScrollBarVisibility.Auto,
                AllowDrop = true,
                Tag = tagColumna,
                Content = panelTareas
            };
            scroll.DragEnter += Columna_DragEnter;
            scroll.DragLeave += Columna_DragLeave;
            scroll.DragOver += Columna_DragOver;
            scroll.Drop += Columna_Drop;

            gridCuerpo.Children.Add(vacioTxt);
            gridCuerpo.Children.Add(scroll);

            dock.Children.Add(cabecera);
            dock.Children.Add(gridCuerpo);
            borde.Child = dock;

            PanelColumnas.Children.Add(borde);

            var extra = new ColumnaExtra(borde, panelTareas, contadorTxt, vacioTxt, nombreLimpio);
            _columnasExtra.Add(extra);

            ActualizarEstadoVisual();
            GuardarEnJson();
        }

        public void EliminarColumnaPersonalizada(string nombreColumna)
        {
            var extra = _columnasExtra.FirstOrDefault(
                c => c.Nombre.Equals(nombreColumna.Trim(), StringComparison.OrdinalIgnoreCase));
            if (extra == null) return;

            var tarjetasEnColumna = extra.Panel.Children.OfType<TarjetaTarea>().ToList();
            if (tarjetasEnColumna.Count > 0)
            {
                var respuesta = MessageBox.Show(
                    $"La columna '{extra.Nombre}' tiene {tarjetasEnColumna.Count} tarea(s). Si la eliminas, se moverán a 'Pendiente'. ¿Continuar?",
                    "Eliminar columna",
                    MessageBoxButton.YesNo,
                    MessageBoxImage.Question);

                if (respuesta != MessageBoxResult.Yes) return;

                foreach (var tarjeta in tarjetasEnColumna)
                {
                    extra.Panel.Children.Remove(tarjeta);
                    tarjeta.Tag = null;
                    tarjeta.Estado = EstadoTarea.Pendiente;
                    PanelPendiente.Children.Add(tarjeta);
                }
            }

            PanelColumnas.Children.Remove(extra.Borde);
            _columnasExtra.Remove(extra);

            ActualizarEstadoVisual();
            GuardarEnJson();
        }

        private void BtnEliminarColumna_Click(object sender, RoutedEventArgs e)
        {
            if (sender is Button btn && btn.Tag is string nombreColumna)
            {
                EliminarColumnaPersonalizada(nombreColumna);
            }
        }

        private void BtnAgregarColumna_Click(object sender, RoutedEventArgs e)
        {
            if (string.IsNullOrWhiteSpace(TxtNuevaColumna.Text))
            {
                MessageBox.Show("Escribe un nombre para la nueva columna.", "Nombre requerido",
                    MessageBoxButton.OK, MessageBoxImage.Information);
                TxtNuevaColumna.Focus();
                return;
            }

            CrearColumnaPersonalizada(TxtNuevaColumna.Text);
            TxtNuevaColumna.Clear();
            TxtNuevaColumna.Focus();
        }

        private static SolidColorBrush BrushFromHex(string hex) =>
            new((Color)ColorConverter.ConvertFromString(hex));

        // Método público requerido en la Fase 3
        public void AgregarTarea(string titulo, string descripcion)
        {
            AgregarTarea(titulo, descripcion, "Media");
        }

        public void AgregarTarea(string titulo, string descripcion, string prioridad)
        {
            string fecha = DateTime.Now.ToString("dd/MM/yyyy HH:mm");
            CrearYColocarTarjeta(titulo, descripcion, prioridad, fecha, EstadoTarea.Pendiente, null);
            ActualizarEstadoVisual();
            GuardarEnJson();
        }

        public void LimpiarCompletadas()
        {
            PanelHecho.Children.Clear();
            ActualizarEstadoVisual();
            GuardarEnJson();
        }

        public void FiltrarTareas(string texto)
        {
            string filtro = texto.Trim().ToLowerInvariant();
            FiltrarPanel(PanelPendiente, filtro);
            FiltrarPanel(PanelEnProceso, filtro);
            FiltrarPanel(PanelHecho, filtro);
            foreach (var col in _columnasExtra)
            {
                FiltrarPanel(col.Panel, filtro);
            }
        }

        private void FiltrarPanel(StackPanel panel, string filtro)
        {
            foreach (var child in panel.Children)
            {
                if (child is TarjetaTarea t)
                {
                    bool coincide = string.IsNullOrEmpty(filtro)
                        || t.Titulo.ToLowerInvariant().Contains(filtro)
                        || t.Descripcion.ToLowerInvariant().Contains(filtro)
                        || t.Prioridad.ToLowerInvariant().Contains(filtro);
                    t.Visibility = coincide ? Visibility.Visible : Visibility.Collapsed;
                }
            }
        }

        private void CrearYColocarTarjeta(string titulo, string descripcion, string prioridad,
            string fechaCreacion, EstadoTarea estado, string? columnaExtra)
        {
            var tarjeta = new TarjetaTarea
            {
                Titulo = titulo,
                Descripcion = descripcion,
                Prioridad = string.IsNullOrWhiteSpace(prioridad) ? "Media" : prioridad,
                FechaCreacion = string.IsNullOrWhiteSpace(fechaCreacion) ? DateTime.Now.ToString("dd/MM/yyyy HH:mm") : fechaCreacion,
                Estado = estado,
                Tag = columnaExtra
            };

            tarjeta.AvanzarSolicitado += Tarjeta_AvanzarSolicitado;
            tarjeta.EliminarSolicitado += Tarjeta_EliminarSolicitado;

            tarjeta.PreviewMouseLeftButtonDown += Tarjeta_PreviewMouseLeftButtonDown;
            tarjeta.MouseMove += Tarjeta_MouseMove;

            ObtenerPanelDestino(estado, columnaExtra).Children.Add(tarjeta);
        }

        private StackPanel ObtenerPanelDestino(EstadoTarea estado, string? columnaExtra)
        {
            if (!string.IsNullOrWhiteSpace(columnaExtra))
            {
                var extra = _columnasExtra.FirstOrDefault(c => c.Nombre.Equals(columnaExtra, StringComparison.OrdinalIgnoreCase));
                if (extra != null) return extra.Panel;
            }

            return estado switch
            {
                EstadoTarea.Pendiente => PanelPendiente,
                EstadoTarea.EnProceso => PanelEnProceso,
                EstadoTarea.Hecho => PanelHecho,
                _ => PanelPendiente
            };
        }

        private void ActualizarEstadoVisual()
        {
            int p = PanelPendiente.Children.Count;
            int ep = PanelEnProceso.Children.Count;
            int h = PanelHecho.Children.Count;

            TxtContPendiente.Text = p.ToString();
            TxtContEnProceso.Text = ep.ToString();
            TxtContHecho.Text = h.ToString();

            VacioPendiente.Visibility = p == 0 ? Visibility.Visible : Visibility.Collapsed;
            VacioEnProceso.Visibility = ep == 0 ? Visibility.Visible : Visibility.Collapsed;
            VacioHecho.Visibility = h == 0 ? Visibility.Visible : Visibility.Collapsed;

            int totalExtra = 0;
            foreach (var col in _columnasExtra)
            {
                int cant = col.Panel.Children.Count;
                totalExtra += cant;
                col.Contador.Text = cant.ToString();
                col.Vacio.Visibility = cant == 0 ? Visibility.Visible : Visibility.Collapsed;
            }

            EstadisticasActualizadas?.Invoke(p + ep + h + totalExtra, h);
        }

        private void MoverTarjetaAEstado(TarjetaTarea tarjeta, EstadoTarea nuevoEstado)
        {
            if (tarjeta.Parent is Panel panelActual)
            {
                panelActual.Children.Remove(tarjeta);
            }
            tarjeta.Tag = null;
            tarjeta.Estado = nuevoEstado;
            ObtenerPanelDestino(nuevoEstado, null).Children.Add(tarjeta);
            ActualizarEstadoVisual();
            GuardarEnJson();
        }

        private void MoverTarjetaAColumnaExtra(TarjetaTarea tarjeta, ColumnaExtra columna)
        {
            if (tarjeta.Parent is Panel panelActual)
            {
                panelActual.Children.Remove(tarjeta);
            }
            tarjeta.Tag = columna.Nombre;
            columna.Panel.Children.Add(tarjeta);
            ActualizarEstadoVisual();
            GuardarEnJson();
        }

        private void Tarjeta_AvanzarSolicitado(object sender, RoutedEventArgs e)
        {
            if (sender is TarjetaTarea tarjeta)
            {
                if (tarjeta.Estado == EstadoTarea.Pendiente)
                    MoverTarjetaAEstado(tarjeta, EstadoTarea.EnProceso);
                else if (tarjeta.Estado == EstadoTarea.EnProceso)
                    MoverTarjetaAEstado(tarjeta, EstadoTarea.Hecho);
            }
        }

        private void Tarjeta_EliminarSolicitado(object sender, RoutedEventArgs e)
        {
            if (sender is TarjetaTarea tarjeta && tarjeta.Parent is Panel panelActual)
            {
                panelActual.Children.Remove(tarjeta);
                ActualizarEstadoVisual();
                GuardarEnJson();
            }
        }

        #region Drag & Drop

        private void Tarjeta_PreviewMouseLeftButtonDown(object sender, MouseButtonEventArgs e)
        {
            _puntoInicioArrastre = e.GetPosition(null);
        }

        private void Tarjeta_MouseMove(object sender, MouseEventArgs e)
        {
            if (e.LeftButton == MouseButtonState.Pressed && sender is TarjetaTarea tarjeta)
            {
                Point posicionActual = e.GetPosition(null);
                Vector diferencia = _puntoInicioArrastre - posicionActual;

                if (Math.Abs(diferencia.X) > SystemParameters.MinimumHorizontalDragDistance ||
                    Math.Abs(diferencia.Y) > SystemParameters.MinimumVerticalDragDistance)
                {
                    DragDrop.DoDragDrop(tarjeta, tarjeta, DragDropEffects.Move);
                }
            }
        }

        private Border? ObtenerBordePorTag(string? tag)
        {
            if (string.IsNullOrEmpty(tag)) return null;
            if (tag == "Pendiente") return BordePendiente;
            if (tag == "EnProceso") return BordeEnProceso;
            if (tag == "Hecho") return BordeHecho;

            if (tag.StartsWith("Custom:"))
            {
                string nombre = tag["Custom:".Length..];
                return _columnasExtra.FirstOrDefault(c => c.Nombre.Equals(nombre, StringComparison.OrdinalIgnoreCase))?.Borde;
            }
            return null;
        }

        private void Columna_DragEnter(object sender, DragEventArgs e)
        {
            if (sender is FrameworkElement fe && ObtenerBordePorTag(fe.Tag?.ToString()) is Border borde)
            {
                borde.BorderBrush = BrushFromHex("#6366F1");
                borde.Background = BrushFromHex("#EEF2FF");
            }
        }

        private void Columna_DragLeave(object sender, DragEventArgs e)
        {
            if (sender is FrameworkElement fe && ObtenerBordePorTag(fe.Tag?.ToString()) is Border borde)
            {
                borde.BorderBrush = BrushFromHex("#E2E8F0");
                borde.Background = BrushFromHex("#F8FAFC");
            }
        }

        private void Columna_DragOver(object sender, DragEventArgs e)
        {
            e.Effects = e.Data.GetDataPresent(typeof(TarjetaTarea))
                ? DragDropEffects.Move
                : DragDropEffects.None;
            e.Handled = true;
        }

        private void Columna_Drop(object sender, DragEventArgs e)
        {
            if (sender is FrameworkElement contenedor)
            {
                Columna_DragLeave(sender, e);

                if (e.Data.GetDataPresent(typeof(TarjetaTarea)) &&
                    e.Data.GetData(typeof(TarjetaTarea)) is TarjetaTarea tarjeta)
                {
                    string? tag = contenedor.Tag?.ToString();
                    if (string.IsNullOrEmpty(tag)) return;

                    if (tag.StartsWith("Custom:"))
                    {
                        string nombre = tag["Custom:".Length..];
                        var extra = _columnasExtra.FirstOrDefault(c => c.Nombre.Equals(nombre, StringComparison.OrdinalIgnoreCase));
                        if (extra != null && tarjeta.Parent != extra.Panel)
                        {
                            MoverTarjetaAColumnaExtra(tarjeta, extra);
                        }
                    }
                    else if (Enum.TryParse(tag, out EstadoTarea destino))
                    {
                        if (tarjeta.Estado != destino || tarjeta.Tag != null)
                        {
                            MoverTarjetaAEstado(tarjeta, destino);
                        }
                    }
                }
            }
        }

        #endregion

        #region Persistencia JSON

        private record TareaDto(string Titulo, string Descripcion, string Prioridad, string FechaCreacion, EstadoTarea Estado, string? ColumnaExtra);
        private record EstadoTableroDto(List<string> ColumnasExtra, List<TareaDto> Tareas);

        public void GuardarEnJson()
        {
            var tareas = new List<TareaDto>();
            ExtraerTareasDePanel(PanelPendiente, tareas, null);
            ExtraerTareasDePanel(PanelEnProceso, tareas, null);
            ExtraerTareasDePanel(PanelHecho, tareas, null);

            foreach (var col in _columnasExtra)
            {
                ExtraerTareasDePanel(col.Panel, tareas, col.Nombre);
            }

            var estadoDto = new EstadoTableroDto(
                _columnasExtra.Select(c => c.Nombre).ToList(),
                tareas
            );

            string json = JsonSerializer.Serialize(estadoDto, new JsonSerializerOptions { WriteIndented = true });
            File.WriteAllText(_rutaJson, json);
        }

        private void ExtraerTareasDePanel(StackPanel panel, List<TareaDto> lista, string? columnaExtra)
        {
            foreach (var child in panel.Children)
            {
                if (child is TarjetaTarea t)
                    lista.Add(new TareaDto(t.Titulo, t.Descripcion, t.Prioridad, t.FechaCreacion, t.Estado, columnaExtra));
            }
        }

        public void CargarDesdeJson()
        {
            if (!File.Exists(_rutaJson))
            {
                ActualizarEstadoVisual();
                return;
            }

            try
            {
                PanelPendiente.Children.Clear();
                PanelEnProceso.Children.Clear();
                PanelHecho.Children.Clear();

                foreach (var col in _columnasExtra)
                {
                    PanelColumnas.Children.Remove(col.Borde);
                }
                _columnasExtra.Clear();

                string json = File.ReadAllText(_rutaJson);
                var estadoDto = JsonSerializer.Deserialize<EstadoTableroDto>(json);
                if (estadoDto != null)
                {
                    if (estadoDto.ColumnasExtra != null)
                    {
                        foreach (var nombreCol in estadoDto.ColumnasExtra)
                        {
                            CrearColumnaPersonalizada(nombreCol);
                        }
                    }

                    if (estadoDto.Tareas != null)
                    {
                        foreach (var item in estadoDto.Tareas)
                        {
                            CrearYColocarTarjeta(item.Titulo, item.Descripcion, item.Prioridad, item.FechaCreacion, item.Estado, item.ColumnaExtra);
                        }
                    }
                }
            }
            catch
            {
                PanelPendiente.Children.Clear();
                PanelEnProceso.Children.Clear();
                PanelHecho.Children.Clear();
                foreach (var col in _columnasExtra)
                {
                    PanelColumnas.Children.Remove(col.Borde);
                }
                _columnasExtra.Clear();
            }

            ActualizarEstadoVisual();
        }

        #endregion
    }
}