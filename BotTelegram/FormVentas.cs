using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Linq;
using System.Windows.Forms;
using Entidades;
using Logica;

namespace BotTelegram
{
    /// <summary>Reporte de ventas con filtros, indicadores y gráficos. Los pedidos se conservan individualmente y se presentan agrupados por compra.</summary>
    public class FormVentas : Form
    {
        private readonly RestauranteControlador controlador;
        private DateTimePicker desde, hasta;
        private Label lblIngresos, lblCompras, lblPlatos, lblTop, lblPromedio;
        private DataGridView tabla;
        private Panel graficoBarras, graficoCircular, graficoDiario;
        private List<KeyValuePair<string, decimal>> datosPlatos = new List<KeyValuePair<string, decimal>>();
        private List<KeyValuePair<string, decimal>> datosDiarios = new List<KeyValuePair<string, decimal>>();
        private List<KeyValuePair<string, decimal>> datosCircular = new List<KeyValuePair<string, decimal>>();
        private static readonly Color Azul = Color.FromArgb(45, 111, 164);
        private static readonly Color AzulOscuro = Color.FromArgb(35, 65, 99);
        private static readonly Color Verde = Color.FromArgb(46, 145, 105);
        private static readonly Color[] Colores = { Color.FromArgb(55,117,169), Color.FromArgb(67,153,126), Color.FromArgb(235,165,70), Color.FromArgb(153,119,190), Color.FromArgb(214,111,111) };

        public FormVentas(RestauranteControlador controlador)
        {
            this.controlador = controlador;
            Text = "EATBOT - Reporte de ventas";
            Icon = Principal.ObtenerIcono();
            Width = 1240; Height = 850; MinimumSize = new Size(1050, 700);
            StartPosition = FormStartPosition.CenterParent;
            BackColor = Color.FromArgb(245, 247, 250);
            Font = new Font("Segoe UI", 9F);
            ConstruirInterfaz();
            Cargar();
        }

        private void ConstruirInterfaz()
        {
            var titulo = new Label { Text = "REPORTE DE VENTAS", Font = new Font("Segoe UI", 19F, FontStyle.Bold), ForeColor = AzulOscuro, Dock = DockStyle.Top, Height = 62, Padding = new Padding(22, 13, 0, 0), BackColor = Color.White };
            var filtros = new FlowLayoutPanel { Dock = DockStyle.Top, Height = 58, Padding = new Padding(22, 11, 10, 4), BackColor = Color.White, WrapContents = false };
            filtros.Controls.Add(new Label { Text = "Desde:", AutoSize = true, Padding = new Padding(0, 8, 4, 0) });
            desde = new DateTimePicker { Format = DateTimePickerFormat.Short, Value = DateTime.Today.AddDays(-30), Width = 125 };
            filtros.Controls.Add(desde);
            filtros.Controls.Add(new Label { Text = "Hasta:", AutoSize = true, Padding = new Padding(12, 8, 4, 0) });
            hasta = new DateTimePicker { Format = DateTimePickerFormat.Short, Value = DateTime.Today, Width = 125 };
            filtros.Controls.Add(hasta);
            var actualizar = new Button { Text = "Consultar", Width = 110, Height = 29, BackColor = Azul, ForeColor = Color.White, FlatStyle = FlatStyle.Flat, Margin = new Padding(8, 1, 0, 0) };
            actualizar.Click += (s, e) => Cargar(); filtros.Controls.Add(actualizar);

            var resumen = new FlowLayoutPanel { Dock = DockStyle.Top, Height = 94, Padding = new Padding(18, 9, 8, 5), BackColor = Color.FromArgb(245, 247, 250), WrapContents = false };
            lblIngresos = Tarjeta("INGRESOS", resumen, 205);
            lblCompras = Tarjeta("COMPRAS", resumen, 155);
            lblPlatos = Tarjeta("PLATOS VENDIDOS", resumen, 175);
            lblTop = Tarjeta("MÁS VENDIDO", resumen, 220);
            lblPromedio = Tarjeta("PROMEDIO POR COMPRA", resumen, 220);

            var zonaGraficos = new TableLayoutPanel { Dock = DockStyle.Top, Height = 250, ColumnCount = 3, RowCount = 1, Padding = new Padding(12, 8, 12, 8), BackColor = Color.White };
            zonaGraficos.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 36F));
            zonaGraficos.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 30F));
            zonaGraficos.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 34F));
            graficoBarras = CrearPanelGrafico(PintarBarras);
            graficoCircular = CrearPanelGrafico(PintarCircular);
            graficoDiario = CrearPanelGrafico(PintarDiario);
            zonaGraficos.Controls.Add(graficoBarras, 0, 0);
            zonaGraficos.Controls.Add(graficoCircular, 1, 0);
            zonaGraficos.Controls.Add(graficoDiario, 2, 0);

            tabla = new DataGridView
            {
                Dock = DockStyle.Fill, ReadOnly = true, AllowUserToAddRows = false, AllowUserToDeleteRows = false,
                AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill, BackgroundColor = Color.White,
                RowHeadersVisible = false, SelectionMode = DataGridViewSelectionMode.FullRowSelect,
                MultiSelect = false, BorderStyle = BorderStyle.FixedSingle, EnableHeadersVisualStyles = false,
                ColumnHeadersDefaultCellStyle = new DataGridViewCellStyle { BackColor = Color.FromArgb(229, 237, 246), ForeColor = AzulOscuro, Font = new Font("Segoe UI", 9F, FontStyle.Bold) },
                RowTemplate = { Height = 27 }
            };
            tabla.Columns.Add("id", "Pedido");
            tabla.Columns.Add("fecha", "Fecha y hora");
            tabla.Columns.Add("cliente", "Cliente");
            tabla.Columns.Add("plato", "Plato");
            tabla.Columns.Add("precio", "Precio");
            tabla.Columns.Add("estado", "Estado");

            Controls.Add(tabla);
            Controls.Add(zonaGraficos);
            Controls.Add(resumen);
            Controls.Add(filtros);
            Controls.Add(titulo);
        }

        private static Panel CrearPanelGrafico(PaintEventHandler pintar)
        {
            var p = new Panel { Dock = DockStyle.Fill, BackColor = Color.White, Margin = new Padding(5), Padding = new Padding(4) };
            p.Paint += pintar;
            return p;
        }

        private static Label Tarjeta(string encabezado, Control contenedor, int ancho)
        {
            var panel = new Panel { Width = ancho, Height = 72, BackColor = Color.White, Margin = new Padding(5) };
            var titulo = new Label { Text = encabezado, Dock = DockStyle.Top, Height = 22, ForeColor = Color.Gray, Padding = new Padding(9, 4, 0, 0) };
            var valor = new Label { Text = "—", Dock = DockStyle.Fill, Font = new Font("Segoe UI", 15F, FontStyle.Bold), ForeColor = Azul, Padding = new Padding(9, 0, 0, 0), AutoEllipsis = true };
            panel.Controls.Add(valor); panel.Controls.Add(titulo); contenedor.Controls.Add(panel); return valor;
        }

        private void InitializeComponent()
        {
            this.SuspendLayout();
            // 
            // FormVentas
            // 
            this.ClientSize = new System.Drawing.Size(284, 261);
            this.Name = "FormVentas";
            this.Load += new System.EventHandler(this.FormVentas_Load);
            this.ResumeLayout(false);

        }

        private void FormVentas_Load(object sender, EventArgs e)
        {

        }

        private void Cargar()
        {
            if (desde.Value.Date > hasta.Value.Date)
            {
                MessageBox.Show("La fecha inicial no puede ser mayor que la final.", "EATBOT", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            List<Pedido> lista = controlador.ObtenerTodosPedidos()
                .Where(p => p.HoraPedido.Date >= desde.Value.Date && p.HoraPedido.Date <= hasta.Value.Date)
                .OrderByDescending(p => p.HoraPedido).ToList();
            List<Pedido> vendidos = lista.Where(p => !p.Cancelado).ToList();
            decimal ingresos = vendidos.Sum(p => p.PrecioUnitario);
            var gruposVendidos = vendidos.GroupBy(ClaveGrupo).ToList();
            lblIngresos.Text = ingresos.ToString("C0");
            lblCompras.Text = gruposVendidos.Count.ToString();
            lblPlatos.Text = vendidos.Count.ToString();
            lblPromedio.Text = (gruposVendidos.Count == 0 ? 0m : ingresos / gruposVendidos.Count).ToString("C0");

            var top = vendidos.GroupBy(p => p.NombrePlato).OrderByDescending(g => g.Count()).FirstOrDefault();
            lblTop.Text = top == null ? "—" : top.Key + " (" + top.Count() + ")";
            datosPlatos = vendidos.GroupBy(p => p.NombrePlato)
                .Select(g => new KeyValuePair<string, decimal>(g.Key, g.Sum(x => x.PrecioUnitario)))
                .OrderByDescending(g => g.Value).ToList();
            datosCircular = datosPlatos;
            datosDiarios = vendidos.GroupBy(p => p.HoraPedido.Date)
                .OrderBy(g => g.Key)
                .Select(g => new KeyValuePair<string, decimal>(g.Key.ToString("dd/MM"), g.Sum(x => x.PrecioUnitario))).ToList();

            graficoBarras.Invalidate(); graficoCircular.Invalidate(); graficoDiario.Invalidate();
            CargarTablaAgrupada(lista);
        }

        private static string ClaveGrupo(Pedido p)
        {
            return String.IsNullOrWhiteSpace(p.GrupoId) ? "PEDIDO-" + p.Id : p.GrupoId;
        }

        private void CargarTablaAgrupada(List<Pedido> lista)
        {
            tabla.Rows.Clear();
            var grupos = lista.GroupBy(ClaveGrupo).OrderByDescending(g => g.Max(p => p.HoraPedido));
            foreach (var grupo in grupos)
            {
                List<Pedido> pedidos = grupo.OrderBy(p => p.Id).ToList();
                List<Pedido> activos = pedidos.Where(p => !p.Cancelado).ToList();
                decimal total = activos.Sum(p => p.PrecioUnitario);
                string idGrupo = grupo.Key;
                string etiqueta = idGrupo.Length > 12 ? idGrupo.Substring(0, 12) : idGrupo;
                int filaGrupo = tabla.Rows.Add("", "", pedidos[0].NombreCliente, "COMPRA " + etiqueta,
                    total.ToString("C0") + "  |  " + activos.Count + " activos", pedidos.Any(p => p.Cancelado) ? "Incluye cancelados" : "Completa");
                DataGridViewRow encabezado = tabla.Rows[filaGrupo];
                encabezado.DefaultCellStyle.BackColor = Color.FromArgb(235, 241, 248);
                encabezado.DefaultCellStyle.ForeColor = AzulOscuro;
                encabezado.DefaultCellStyle.Font = new Font("Segoe UI", 9F, FontStyle.Bold);
                encabezado.Height = 30;
                foreach (Pedido p in pedidos)
                {
                    string estado = p.Cancelado ? "Cancelado" : p.Notificado ? "Listo" : "En preparación";
                    int fila = tabla.Rows.Add(p.Id, p.HoraPedido.ToString("dd/MM/yyyy HH:mm"), p.NombreCliente,
                        "    " + p.NombrePlato, p.PrecioUnitario.ToString("C0"), estado);
                    if (p.Cancelado)
                    {
                        tabla.Rows[fila].DefaultCellStyle.ForeColor = Color.FromArgb(170, 75, 75);
                        tabla.Rows[fila].DefaultCellStyle.Font = new Font("Segoe UI", 9F, FontStyle.Strikeout);
                    }
                }
            }
        }

        private void PintarBarras(object sender, PaintEventArgs e)
        {
            Graphics g = e.Graphics; g.SmoothingMode = SmoothingMode.AntiAlias;
            using (Font f = new Font("Segoe UI", 9F, FontStyle.Bold)) g.DrawString("INGRESOS POR PLATO", f, new SolidBrush(AzulOscuro), 8, 7);
            if (datosPlatos.Count == 0) { g.DrawString("Sin ventas en este período", Font, Brushes.Gray, 10, 45); return; }
            decimal max = Math.Max(1m, datosPlatos.Max(x => x.Value));
            int y = 37; int altoUtil = Math.Max(80, graficoBarras.ClientSize.Height - 48);
            int paso = Math.Max(25, Math.Min(39, altoUtil / Math.Min(5, datosPlatos.Count)));
            int inicioBarra = 112;
            using (Font fuentePrecio = new Font("Segoe UI", 8F))
            {
                // Los precios ocupan una columna fija a la derecha y nunca quedan encima de las barras.
                var visibles = datosPlatos.Take(5).ToList();
                float anchoPrecio = visibles.Max(d => g.MeasureString(d.Value.ToString("C0"), fuentePrecio).Width);
                int margenDerecho = 12;
                int xPrecio = Math.Max(inicioBarra + 45,
                    graficoBarras.ClientSize.Width - (int)Math.Ceiling(anchoPrecio) - margenDerecho);
                int anchoMax = Math.Max(12, xPrecio - inicioBarra - 10);
                foreach (var d in visibles)
                {
                    g.DrawString(Ajustar(d.Key, 14), Font, Brushes.DimGray, 8, y);
                    int ancho = Math.Max(2, (int)(anchoMax * (double)(d.Value / max)));
                    using (Brush b = new SolidBrush(Azul))
                        g.FillRectangle(b, inicioBarra, y + 2, ancho, 14);
                    g.DrawString(d.Value.ToString("C0"), fuentePrecio, Brushes.DimGray, xPrecio, y);
                    y += paso;
                }
            }
        }

        private void PintarCircular(object sender, PaintEventArgs e)
        {
            Graphics g = e.Graphics; g.SmoothingMode = SmoothingMode.AntiAlias;
            using (Font f = new Font("Segoe UI", 9F, FontStyle.Bold)) g.DrawString("PARTICIPACIÓN DE INGRESOS", f, new SolidBrush(AzulOscuro), 8, 7);
            decimal total = datosCircular.Sum(x => x.Value);
            if (total <= 0) { g.DrawString("Sin ventas en este período", Font, Brushes.Gray, 10, 45); return; }
            int diam = Math.Min(142, Math.Max(95, graficoCircular.ClientSize.Height - 58));
            Rectangle rect = new Rectangle(12, 38, diam, diam);
            float inicio = -90f;
            for (int i = 0; i < datosCircular.Count; i++)
            {
                float barrido = (float)(datosCircular[i].Value / total * 360m);
                using (Brush b = new SolidBrush(Colores[i % Colores.Length])) g.FillPie(b, rect, inicio, barrido);
                inicio += barrido;
            }
            int centro = diam / 3;
            using (Brush b = new SolidBrush(Color.White)) g.FillEllipse(b, rect.X + centro, rect.Y + centro, diam - centro * 2, diam - centro * 2);
            using (Font f = new Font("Segoe UI", 8F, FontStyle.Bold))
                g.DrawString("100%", f, new SolidBrush(AzulOscuro), rect.X + diam / 2 - 18, rect.Y + diam / 2 - 7);
            int lx = rect.Right + 12, ly = 43;
            float anchoLeyenda = Math.Max(70, graficoCircular.ClientSize.Width - lx - 22);
            using (Font fuenteLeyenda = new Font("Segoe UI", 8F))
            {
                for (int i = 0; i < datosCircular.Count && i < 5; i++)
                {
                    using (Brush b = new SolidBrush(Colores[i % Colores.Length])) g.FillRectangle(b, lx, ly + 4, 10, 10);
                    // Se muestra el nombre completo; el texto puede ocupar dos líneas si hace falta.
                    string nombre = datosCircular[i].Key + " " + (datosCircular[i].Value / total * 100m).ToString("0") + "%";
                    g.DrawString(nombre, fuenteLeyenda, Brushes.DimGray,
                        new RectangleF(lx + 15, ly, anchoLeyenda, 30));
                    ly += 30;
                }
            }
        }

        private void PintarDiario(object sender, PaintEventArgs e)
        {
            Graphics g = e.Graphics; g.SmoothingMode = SmoothingMode.AntiAlias;
            using (Font f = new Font("Segoe UI", 9F, FontStyle.Bold)) g.DrawString("VENTAS POR DÍA", f, new SolidBrush(AzulOscuro), 8, 7);
            if (datosDiarios.Count == 0) { g.DrawString("Sin ventas en este período", Font, Brushes.Gray, 10, 45); return; }
            int izq = 30, arriba = 42, abajo = graficoDiario.ClientSize.Height - 30, derecha = graficoDiario.ClientSize.Width - 15;
            decimal max = Math.Max(1m, datosDiarios.Max(x => x.Value));
            using (Pen eje = new Pen(Color.LightGray)) { g.DrawLine(eje, izq, arriba, izq, abajo); g.DrawLine(eje, izq, abajo, derecha, abajo); }
            PointF[] puntos = new PointF[datosDiarios.Count];
            for (int i = 0; i < datosDiarios.Count; i++)
            {
                float x = datosDiarios.Count == 1 ? (izq + derecha) / 2f : izq + (derecha - izq) * i / (float)(datosDiarios.Count - 1);
                float y = abajo - (float)(datosDiarios[i].Value / max) * (abajo - arriba - 8);
                puntos[i] = new PointF(x, y);
            }
            if (puntos.Length > 1) using (Pen linea = new Pen(Verde, 2.5F)) g.DrawLines(linea, puntos);
            foreach (PointF punto in puntos) using (Brush b = new SolidBrush(Verde)) g.FillEllipse(b, punto.X - 4, punto.Y - 4, 8, 8);
            using (Font fuenteFecha = new Font("Segoe UI", 7F))
            using (Font fuenteValor = new Font("Segoe UI", 8F, FontStyle.Bold))
            using (Brush colorValor = new SolidBrush(Verde))
            {
                if (datosDiarios.Count == 1)
                {
                    // Un solo día filtrado produce correctamente un punto; se etiqueta con fecha e importe.
                    string importe = datosDiarios[0].Value.ToString("C0");
                    SizeF medida = g.MeasureString(importe, fuenteValor);
                    float xValor = Math.Max(izq, Math.Min(derecha - medida.Width, puntos[0].X - medida.Width / 2));
                    float yValor = Math.Max(arriba, puntos[0].Y - 23);
                    g.DrawString(importe, fuenteValor, colorValor, xValor, yValor);
                    string fecha = datosDiarios[0].Key;
                    SizeF medidaFecha = g.MeasureString(fecha, fuenteFecha);
                    g.DrawString(fecha, fuenteFecha, Brushes.Gray, Math.Max(izq, puntos[0].X - medidaFecha.Width / 2), abajo + 5);
                }
                else
                {
                    g.DrawString(datosDiarios.First().Key, fuenteFecha, Brushes.Gray, izq, abajo + 5);
                    g.DrawString(datosDiarios.Last().Key, fuenteFecha, Brushes.Gray, Math.Max(izq, derecha - 35), abajo + 5);
                }
            }
        }

        private static string Ajustar(string texto, int max)
        {
            if (String.IsNullOrEmpty(texto)) return "";
            return texto.Length <= max ? texto : texto.Substring(0, max - 1) + "…";
        }
    }
}
