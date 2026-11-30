using System;
using System.Collections.Generic;
using System.Drawing;
using System.Windows.Forms;

namespace CarWash.Presentacion
{
    public class FormularioConTema : Form
    {
        private static readonly Color FondoFormulario = Color.FromArgb(245, 247, 250);
        private static readonly Color FondoSuperficie = Color.White;
        private static readonly Color FondoEncabezadoTabla = Color.FromArgb(232, 238, 245);
        private static readonly Color ColorTexto = Color.FromArgb(35, 49, 63);
        private readonly HashSet<Control> superficiesAzules = new HashSet<Control>();
        private readonly HashSet<Control> observados = new HashSet<Control>();

        public FormularioConTema()
        {
            BackColor = FondoFormulario;
            ControlAdded += ControlAgregado;
            Load += FormularioCargado;
        }

        private void ControlAgregado(object? sender, ControlEventArgs e)
        {
            if (e.Control == null) return;
            AplicarTema(e.Control, HayAncestroAzul(sender as Control));
        }

        private void FormularioCargado(object? sender, EventArgs e)
        {
            if (IsDisposed || !IsHandleCreated) return;
            BeginInvoke((Action)(() =>
            {
                if (!IsDisposed) AplicarTema(this, false);
            }));
        }

        private bool HayAncestroAzul(Control? control)
        {
            while (control != null)
            {
                if (superficiesAzules.Contains(control) || EsAzulDecorativo(control.BackColor))
                {
                    superficiesAzules.Add(control);
                    return true;
                }
                control = control.Parent;
            }
            return false;
        }

        private void AplicarTema(Control control, bool fondoAzulHeredado)
        {
            if (observados.Add(control)) control.ControlAdded += ControlAgregado;

            var colorOriginal = control.BackColor;
            var esBoton = control is Button;
            var esSuperficieAzul = !esBoton
                && (superficiesAzules.Contains(control) || EsAzulDecorativo(colorOriginal));

            if (esSuperficieAzul) superficiesAzules.Add(control);

            if (control is Form)
            {
                control.BackColor = FondoFormulario;
                if (control.ForeColor == Color.White) control.ForeColor = ColorTexto;
            }
            else if (esSuperficieAzul)
            {
                control.BackColor = FondoSuperficie;
                if (control.ForeColor == Color.White) control.ForeColor = ColorTexto;
            }

            var fondoAzul = fondoAzulHeredado || esSuperficieAzul;
            var botonConFondoSemantico = esBoton && !EsFondoSinRellenoPropio(colorOriginal);
            if (!botonConFondoSemantico && fondoAzul && EsTextoClaro(control.ForeColor)
                && EsFondoNeutro(colorOriginal))
            {
                control.ForeColor = ColorTexto;
            }

            if (control is DataGridView grid)
            {
                grid.BorderStyle = BorderStyle.FixedSingle;
                grid.EnableHeadersVisualStyles = false;
                grid.ColumnHeadersDefaultCellStyle.BackColor = FondoEncabezadoTabla;
                grid.ColumnHeadersDefaultCellStyle.ForeColor = ColorTexto;
                if (EsAzulDecorativo(grid.RowHeadersDefaultCellStyle.BackColor))
                {
                    grid.RowHeadersDefaultCellStyle.BackColor = FondoEncabezadoTabla;
                    grid.RowHeadersDefaultCellStyle.ForeColor = ColorTexto;
                }
            }

            if (control is TextBox textBox)
            {
                textBox.BorderStyle = BorderStyle.FixedSingle;
            }

            if (control is ToolStrip strip && esSuperficieAzul)
            {
                strip.BackColor = FondoSuperficie;
                strip.ForeColor = ColorTexto;
            }

            foreach (Control child in control.Controls)
            {
                AplicarTema(child, fondoAzul);
            }
        }

        private static bool EsFondoNeutro(Color color) =>
            EsFondoSinRellenoPropio(color) || EsAzulDecorativo(color);

        private static bool EsFondoSinRellenoPropio(Color color) =>
            color == Color.Empty || color == Color.Transparent || color == SystemColors.Control
            || color == FondoFormulario || color == FondoSuperficie;

        private static bool EsTextoClaro(Color color) => color.GetBrightness() >= 0.65f;

        private static bool EsAzulDecorativo(Color color) =>
            color.A > 0 && color.B >= 55 && color.B - color.R >= 35
            && color.G - color.R >= 12 && color.B >= color.G * 1.15;
    }
}
