using System;
using System.ComponentModel;
using System.Windows;
using System.Windows.Controls;

namespace Componentes.Tareas
{
    public partial class TarjetaTarea : UserControl
    {
        public TarjetaTarea()
        {
            InitializeComponent();
        }

        #region Dependency Properties

        public static readonly DependencyProperty TituloProperty =
            DependencyProperty.Register(nameof(Titulo), typeof(string), typeof(TarjetaTarea),
                new PropertyMetadata("Nueva Tarea"));

        [Category("Datos de Tarea")]
        [Description("Título principal de la tarea.")]
        public string Titulo
        {
            get => (string)GetValue(TituloProperty);
            set => SetValue(TituloProperty, value);
        }

        public static readonly DependencyProperty DescripcionProperty =
            DependencyProperty.Register(nameof(Descripcion), typeof(string), typeof(TarjetaTarea),
                new PropertyMetadata("Sin descripción"));

        [Category("Datos de Tarea")]
        [Description("Detalles o descripción de la tarea.")]
        public string Descripcion
        {
            get => (string)GetValue(DescripcionProperty);
            set => SetValue(DescripcionProperty, value);
        }

        public static readonly DependencyProperty PrioridadProperty =
            DependencyProperty.Register(nameof(Prioridad), typeof(string), typeof(TarjetaTarea),
                new PropertyMetadata("Media"));

        [Category("Datos de Tarea")]
        [Description("Nivel de prioridad de la tarea (Alta, Media, Baja).")]
        public string Prioridad
        {
            get => (string)GetValue(PrioridadProperty);
            set => SetValue(PrioridadProperty, value);
        }

        public static readonly DependencyProperty FechaCreacionProperty =
            DependencyProperty.Register(nameof(FechaCreacion), typeof(string), typeof(TarjetaTarea),
                new PropertyMetadata(DateTime.Now.ToString("dd/MM/yyyy HH:mm")));

        [Category("Datos de Tarea")]
        [Description("Fecha y hora en la que se creó la tarea.")]
        public string FechaCreacion
        {
            get => (string)GetValue(FechaCreacionProperty);
            set => SetValue(FechaCreacionProperty, value);
        }

        public static readonly DependencyProperty EstadoProperty =
            DependencyProperty.Register(nameof(Estado), typeof(EstadoTarea), typeof(TarjetaTarea),
                new PropertyMetadata(EstadoTarea.Pendiente, OnEstadoChanged));

        [Category("Datos de Tarea")]
        [Description("Estado actual de la tarea (Pendiente, EnProceso, Hecho).")]
        public EstadoTarea Estado
        {
            get => (EstadoTarea)GetValue(EstadoProperty);
            set => SetValue(EstadoProperty, value);
        }

        private static void OnEstadoChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
        {
            if (d is TarjetaTarea tarjeta)
            {
                tarjeta.BtnAvanzar.Visibility = (tarjeta.Estado == EstadoTarea.Hecho)
                    ? Visibility.Collapsed
                    : Visibility.Visible;
            }
        }

        #endregion

        #region Routed Events

        public static readonly RoutedEvent AvanzarSolicitadoEvent =
            EventManager.RegisterRoutedEvent(nameof(AvanzarSolicitado), RoutingStrategy.Bubble,
                typeof(RoutedEventHandler), typeof(TarjetaTarea));

        public event RoutedEventHandler AvanzarSolicitado
        {
            add => AddHandler(AvanzarSolicitadoEvent, value);
            remove => RemoveHandler(AvanzarSolicitadoEvent, value);
        }

        protected virtual void OnAvanzarSolicitado()
        {
            RaiseEvent(new RoutedEventArgs(AvanzarSolicitadoEvent, this));
        }

        public static readonly RoutedEvent EliminarSolicitadoEvent =
            EventManager.RegisterRoutedEvent(nameof(EliminarSolicitado), RoutingStrategy.Bubble,
                typeof(RoutedEventHandler), typeof(TarjetaTarea));

        public event RoutedEventHandler EliminarSolicitado
        {
            add => AddHandler(EliminarSolicitadoEvent, value);
            remove => RemoveHandler(EliminarSolicitadoEvent, value);
        }

        protected virtual void OnEliminarSolicitado()
        {
            RaiseEvent(new RoutedEventArgs(EliminarSolicitadoEvent, this));
        }

        #endregion

        private void BtnAvanzar_Click(object sender, RoutedEventArgs e) => OnAvanzarSolicitado();
        private void BtnEliminar_Click(object sender, RoutedEventArgs e) => OnEliminarSolicitado();
    }
}